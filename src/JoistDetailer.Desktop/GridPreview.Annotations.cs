using System.Collections.Immutable;
using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private ProjectSnapshot? annotationProject;
    public void SetAnnotations(ProjectSnapshot project)
    {
        if(ReferenceEquals(annotationProject,project)&&annotationPlan==modelPlan)return;
        annotationProject=project;annotationPlan=modelPlan;annotationGeometryCache.Clear();InvalidateSnapCandidates();
        var visibleMemberIds=ModelSupports().Select(s=>s.Id).Concat(ModelJoists().Select(j=>j.Id)).ToHashSet();
        selectedObjects.IntersectWith(visibleMemberIds);if(selectedObjectId is {} selected&&!visibleMemberIds.Contains(selected)){selectedObjectId=null;selectedObjectKind=CanvasObjectKind.None;}
        drawingGroup.IntersectWith(DrawingSelection.Find(project,new(){IncludeHidden=true}).Select(x=>x.Id));
        if(!project.ConstructionLines.Any(l=>l.Id==SelectedConstructionId && l.PlanId==modelPlan))SelectedConstructionId=null;
        GridSelection.Retain(GridSelection.Kind==JoistDetailer.Workspace.GridSelectionKind.Axis?(ReferenceSystem?.Axes.Select(a=>a.Id)??[]):Dimensions.Select(d=>d.Id));
        detailSnaps=modelPlan is null?[]:JoistDetailer.Workspace.CanvasDetailing.Snaps(project,modelPlan).ToArray();
        if(!project.Annotations.Any(a=>a.Id==SelectedAnnotationId && a.Plan==modelPlan)) SelectedAnnotationId=null;
        var marks = BomProjection.BuildDraft(project).Where(r => r.NeedsRemark).Select(r => r.PieceMark).ToHashSet(StringComparer.OrdinalIgnoreCase);
        pendingMarks = project.Joists.Where(j => marks.Contains(j.PieceMark)).Select(j => j.Id).ToHashSet();
        InvalidateVisual();
    }
    private IEnumerable<(DrawingAnnotation Item,AnnotationGeometry Geometry)> AnnotationGeometry() => annotationProject is { } p
        ? p.Annotations.Where(a => a.Plan == modelPlan && LayerVisible(DrawingLayers.For(a))).Select(a => {var item=PresentedDetail(a);return LabelEditingEnabled && item.DeckLabel is {Visible:false} d?item with {DeckLabel=d with {Visible=true}}:item;}).Select(a => (a,CachedAnnotationGeometry(a,p))) : [];
    private IEnumerable<WorldPoint> AnnotationExtents() => AnnotationGeometry().SelectMany(pair =>
        pair.Geometry.Lines.SelectMany(l => new[] { World(l.Start),World(l.End) })
        .Concat(pair.Geometry.Arcs.SelectMany(a => new[] { World(new(a.Center.X-a.Radius,a.Center.Y-a.Radius)),World(new(a.Center.X+a.Radius,a.Center.Y+a.Radius)) }))
        .Concat(pair.Geometry.Ellipses.SelectMany(e=>new[]{World(new(e.Center.X-e.RadiusX,e.Center.Y-e.RadiusY)),World(new(e.Center.X+e.RadiusX,e.Center.Y+e.RadiusY))}))
        .Concat(pair.Geometry.Dots.SelectMany(d=>new[]{World(new(d.Center.X-d.Radius,d.Center.Y-d.Radius)),World(new(d.Center.X+d.Radius,d.Center.Y+d.Radius))}))
        .Concat(pair.Geometry.Triangles.SelectMany(t=>new[]{World(t.A),World(t.B),World(t.C)}))
        .Concat(pair.Geometry.Labels.SelectMany(t => t.Style is null ? new[]{World(t.At)} : StyledTextExtents(t)))
        .Concat(pair.Geometry.Dimensions.SelectMany(d => new[] { World(d.Start),World(d.End),World(d.FirstOrigin ?? d.Start),World(d.SecondOrigin ?? d.End) })));
    private void DrawAnnotations(DrawingContext dc)
    {
        detailLabelBounds.Clear(); styledTextBounds.Clear(); detailSegments.Clear();
        foreach (var (item,geometry) in AnnotationGeometry())
            DrawAnnotation(dc,item,geometry,(drawingGroup.Contains(item.Id)||item.Id==SelectedAnnotationId)?SelectionBrush:LayerBrush(FixedDrawingStyle.AnnotationLines(item)),true);
    }
    private void DrawAnnotation(DrawingContext dc,DrawingAnnotation item,AnnotationGeometry geometry,Brush brush,bool track)
    {
            if(track && IsCanvasAnnotation(item)) {detailLabelBounds[item.Id]=[]; detailSegments[item.Id]=[];}
            if(!item.IsLeaderPath && (item.Kind is AnnotationKind.DetailCallout or AnnotationKind.LeaderNote)){DrawScreenLeader(dc,item,geometry,brush,track);return;}
            if(item.IsSchedule && annotationProject is {} project)
            {
                // Paper annotation layout: row geometry and text share a fixed DIP scale.
                var height=new Length(decimal.Round(8.4m/(decimal)pixelsPerInch,6));
                geometry=DrawingSchedules.Geometry(project,item with {ScheduleTextHeight=height,ScheduleWidth=new(decimal.Round(item.ScheduleWidth.Inches/item.ScheduleTextHeight.Inches*height.Inches,6))});
            }
            var pen = new Pen(brush,FixedDrawingStyle.ScreenStroke(FixedDrawingStyle.AnnotationLines(item)));
            var labelBrush=brush==SelectionBrush?brush:LayerBrush("TEXT");
            if (item.IsBridging) pen.DashStyle = item.BridgingStyle is null?DashStyles.Dash:new DashStyle(CadLinePatterns.ScreenDashes(BridgingDrawing.LineType(item),settings.DrawingScaleDenominator,pixelsPerInch,pen.Thickness),0);
            foreach (var line in geometry.Lines)
            {var a=Map(World(line.Start)); var b=Map(World(line.End)); dc.DrawLine(line.StyleLayer is {} role?new Pen(brush==SelectionBrush?brush:LayerBrush(role),FixedDrawingStyle.ScreenStroke(role)):pen,a,b); TrackDetailLine(item,a,b,track);}
            foreach(var triangle in geometry.Triangles)
            {
                var a=Map(World(triangle.A));var b=Map(World(triangle.B));var c=Map(World(triangle.C));var shape=new StreamGeometry();
                using(var context=shape.Open()){context.BeginFigure(a,true,true);context.LineTo(b,true,false);context.LineTo(c,true,false);}
                dc.DrawGeometry(brush,null,shape);TrackDetailLine(item,a,b,track);TrackDetailLine(item,b,c,track);TrackDetailLine(item,c,a,track);
            }
            foreach (var arc in geometry.Arcs)
            {
                var shape = new StreamGeometry();
                using (var context = shape.Open())
                {
                    Point previous=default;
                    for (var n=0;n<=24;n++)
                    {
                        var angle = (double)(arc.StartDegrees+(arc.EndDegrees-arc.StartDegrees)*n/24)*Math.PI/180;
                        var point = Map(new WorldPoint((double)arc.Center.X.Inches+(double)arc.Radius.Inches*Math.Cos(angle),(double)arc.Center.Y.Inches+(double)arc.Radius.Inches*Math.Sin(angle)));
                        if (n == 0) context.BeginFigure(point,false,false); else {context.LineTo(point,true,false); TrackDetailLine(item,previous,point,track);} previous=point;
                    }
                }
                dc.DrawGeometry(null,pen,shape);
            }
            foreach(var ellipse in geometry.Ellipses)
            {
                var center=Map(World(ellipse.Center));
                dc.DrawEllipse(null,pen,center,(double)ellipse.RadiusX.Inches*pixelsPerInch,(double)ellipse.RadiusY.Inches*pixelsPerInch);
                var previous=Map(new WorldPoint((double)(ellipse.Center.X+ellipse.RadiusX).Inches,(double)ellipse.Center.Y.Inches));
                for(var n=1;n<=96;n++){var angle=n*Math.PI/48;var next=Map(new WorldPoint((double)ellipse.Center.X.Inches+(double)ellipse.RadiusX.Inches*Math.Cos(angle),(double)ellipse.Center.Y.Inches+(double)ellipse.RadiusY.Inches*Math.Sin(angle)));TrackDetailLine(item,previous,next,track);previous=next;}
            }
            foreach(var dot in geometry.Dots)
            {
                var at=Map(World(dot.Center));var radius=Math.Max(2,(double)dot.Radius.Inches*pixelsPerInch);
                dc.DrawEllipse(brush,null,at,radius,radius);
                if(track)detailLabelBounds[item.Id].Add(new Rect(at.X-radius-4,at.Y-radius-4,2*radius+8,2*radius+8));
            }
            foreach (var label in geometry.Labels)
            {
                if(label.Style is not null){DrawStyledText(dc,item,label,labelBrush,track);continue;}
                var p = Map(World(label.At)); dc.PushTransform(new RotateTransform(-(double)label.RotationDegrees,p.X,p.Y));
                if(label.TextHeight is {} height)
                {
                    var size=item.IsSchedule?(double)height.Inches*pixelsPerInch:FixedDrawingStyle.AnnotationHeight(height,settings.DrawingScaleDenominator);
                    if(size>.1)
                    {
                        var text=CachedText(label.Text,labelBrush,size,boldRanges:label.BoldRanges);
                        dc.DrawText(text,new Point(p.X,p.Y-text.Baseline));
                        if(track && IsCanvasAnnotation(item)) detailLabelBounds[item.Id].Add(new Rect(p.X-3,p.Y-text.Baseline-3,text.Width+6,text.Height+6));
                    }
                }
                else {var text=CachedText(label.Text,labelBrush,11,boldRanges:label.BoldRanges);dc.DrawText(text,new Point(p.X+5,p.Y-16));if(track && IsCanvasAnnotation(item))detailLabelBounds[item.Id].Add(new Rect(p.X+2,p.Y-19,text.Width+6,text.Height+6));}
                dc.Pop();
            }
            foreach (var dimension in geometry.Dimensions)
            {
                var dimensionPen=new Pen(labelBrush,FixedDrawingStyle.ScreenStroke("DIMENSIONS"));
                var a = Map(World(dimension.Start)); var b = Map(World(dimension.End));
                if(dimension.FirstOrigin is {} first) {var origin=Map(World(first)); dc.DrawLine(dimensionPen,origin,a); TrackDetailLine(item,origin,a,track);}
                if(dimension.SecondOrigin is {} second) {var origin=Map(World(second)); dc.DrawLine(dimensionPen,origin,b); TrackDetailLine(item,origin,b,track);}
                dc.DrawLine(dimensionPen,a,b); TrackDetailLine(item,a,b,track); DrawDimensionTick(dc,a,labelBrush); DrawDimensionTick(dc,b,labelBrush);
                if(track && IsCanvasAnnotation(item))
                {var text=MakeText(dimension.DisplayText,labelBrush,11); detailLabelBounds[item.Id].Add(new Rect((a.X+b.X)/2+1,(a.Y+b.Y)/2-19,text.Width+6,text.Height+6));}
                DrawText(dc,dimension.DisplayText,new Point((a.X+b.X)/2+4,(a.Y+b.Y)/2-16),labelBrush,11);
            }
    }
}
