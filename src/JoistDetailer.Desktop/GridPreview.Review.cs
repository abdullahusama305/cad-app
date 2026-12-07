using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private bool LayerVisible(string name) => annotationProject is null || DrawingLayers.Visible(annotationProject,name);
    private IEnumerable<ConstructionLine> VisibleConstructionLines() => annotationProject?.ConstructionLines.Where(l=>l.PlanId==modelPlan && l.Visible && ElementVisible(l.Id) && LayerVisible("CONSTRUCTION")) ?? [];
    private bool ReferenceVisible(Guid id) => VisibleAxes().Any(a=>a.Id==id) || VisibleConstructionLines().Any(l=>l.Id==id);
    private void DrawConstructionLines(DrawingContext dc)
    {
        var pen=new Pen(LayerBrush("CONSTRUCTION"),FixedDrawingStyle.ScreenStroke("CONSTRUCTION")) {DashStyle=DashStyles.Dash};
        foreach(var line in VisibleConstructionLines())
        {
            var stroke=(drawingGroup.Contains(line.Id)||line.Id==SelectedConstructionId)?new Pen(SelectionBrush,1.5):pen;if(line.Curve is {} curve)DrawCircularArc(dc,curve,stroke);else dc.DrawLine(stroke,Map(World(line.Start)),Map(World(line.End)));
            DrawText(dc,line.Name,Map(World(line.Start)),LayerBrush("TEXT"),11);
        }
    }
    private void DrawScreenLeader(DrawingContext dc,DrawingAnnotation item,AnnotationGeometry geometry,Brush brush,bool track)
    {
        var center=Map(World(item.Start));var tip=Map(World(item.DetailAnchors[0].Resolve(annotationProject!,item.Plan)));var pen=new Pen(brush,FixedDrawingStyle.ScreenStroke("LEADERS"));
        void Line(Point a,Point b){dc.DrawLine(pen,a,b);TrackDetailLine(item,a,b,track);}
        void Text(string value,Point at){var text=MakeText(value,brush,12);dc.DrawText(text,at);if(track)detailLabelBounds[item.Id].Add(new Rect(at.X-3,at.Y-3,text.Width+6,text.Height+6));}
        var end=center;Point elbow;
        if(item.Kind==AnnotationKind.DetailCallout)
        {
            var top=MakeText(item.DetailNumber,brush,12);var bottom=MakeText(item.SheetReference,brush,12);
            var radius=Math.Max(19,Math.Max(top.Width,bottom.Width)/2+5);
            dc.DrawEllipse(BackgroundBrush,new Pen(brush,FixedDrawingStyle.ScreenStroke("SECTION_MARKS")),center,radius,radius);Line(new(center.X-radius,center.Y),new(center.X+radius,center.Y));
            Text(item.DetailNumber,new(center.X-top.Width/2,center.Y-top.Height-1));Text(item.SheetReference,new(center.X-bottom.Width/2,center.Y+1));
            if(Math.Abs(tip.Y-center.Y)<radius){end=new(center.X+Math.Sign(tip.X-center.X)*radius,center.Y);elbow=new(tip.X,end.Y);}
            else{end=new(center.X,center.Y+Math.Sign(tip.Y-center.Y)*radius);elbow=new(end.X,tip.Y);}
        }
        else
        {
            for(var i=0;i<geometry.Labels.Length;i++)Text(geometry.Labels[i].Text,new(center.X+8,center.Y-12+i*18));
            elbow=new(end.X,tip.Y);
        }
        Line(tip,elbow);Line(elbow,end);
        var next=tip==elbow?end:elbow;var vector=next-tip;
        if(vector.Length>.01){vector.Normalize();var side=new Vector(-vector.Y,vector.X);Line(tip,tip+vector*7+side*3);Line(tip,tip+vector*7-side*3);}
    }
    private void DrawDimensionChainPreview(DrawingContext dc)
    {
        if(InteractionMode!=GridViewportMode.DimensionChain || firstDimensionAxisId is not {} first || chainHover is not {} at || ReferenceSystem is not {} system || HitAxis(at) is not {} last || last.Id==first)return;
        var axis=system.Axes.Single(a=>a.Id==first);var world=Unmap(at);var local=axis.Transform.Inverse(new(new((decimal)world.X),new((decimal)world.Y)));
        try{foreach(var d in GridDimensionOperations.CreateChain(system,first,last.Id,axis.Family==GridAxisFamily.X?local.Y:local.X))DrawDimension(dc,d);}catch(ArgumentException){ }
    }
}
