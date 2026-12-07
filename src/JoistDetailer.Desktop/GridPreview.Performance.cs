using System.Globalization;
using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private DrawingGroup? retainedScene;
    private bool sceneDirty=true;
    private Size sceneSize;
    private double sceneDpi;
    private double sceneCenterX,sceneCenterY,sceneScale;
    private readonly Dictionary<(string Text,string Color,double Size,double Dpi,string Emphasis),FormattedText> textCache=[];
    private readonly Dictionary<string,Brush> colorCache=[];
    private readonly Dictionary<Guid,(DrawingAnnotation Item,AnnotationGeometry Geometry)> annotationGeometryCache=[];
    private readonly Dictionary<Guid,(PlanPoint Start,PlanPoint End)> joistPlacementCache=[];
    private readonly Dictionary<Guid,DraftSegment[]> supportSegmentCache=[];
    private string? annotationPlan;
    private long sceneBuildCount,overlayFrameCount;
    private string? lastStatus;

    // All existing change handlers invalidate the model scene. Pointer-only overlays bypass it.
    public new void InvalidateVisual(){sceneDirty=true;base.InvalidateVisual();}
    private void InvalidateOverlay()=>base.InvalidateVisual();
    private Brush CachedColor(string hex)
    {if(!colorCache.TryGetValue(hex,out var brush))colorCache[hex]=brush=BrushFrom(hex);return brush;}
    private FormattedText CachedText(string text,Brush brush,double size,int boldPrefix=0,IEnumerable<DraftTextRange>? boldRanges=null)
    {
        var dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var color=brush is SolidColorBrush solid?solid.Color.ToString():brush.ToString();
        var ranges=boldRanges?.ToArray()??(boldPrefix>0?[new DraftTextRange(0,boldPrefix)]:[]);
        var emphasis=string.Join(";",ranges.Select(r=>$"{r.Start}:{r.Length}"));
        var key=(text,color,size,dpi,emphasis);
        if(textCache.TryGetValue(key,out var cached))return cached;
        if(textCache.Count>=8192)textCache.Clear();
        var result=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface(FixedDrawingStyle.FontFamily),size,brush,dpi);
        foreach(var range in ranges)if(range.Start>=0&&range.Length>0&&range.Start+range.Length<=text.Length)result.SetFontWeight(FontWeights.Bold,range.Start,range.Length);
        return textCache[key]=result;
    }
    private (PlanPoint Start,PlanPoint End) JoistPoints(JoistInstance item)
    {
        if(joistPlacementCache.TryGetValue(item.Id,out var points))return points;
        var resolved=PlacementOperations.Resolve(item.Placement!,modelSupports,item.PlanId);
        return joistPlacementCache[item.Id]=(resolved.Start,resolved.End);
    }
    private DraftSegment[] SupportSegments(SupportElement item)
    {
        if(supportSegmentCache.TryGetValue(item.Id,out var segments))return segments;
        return supportSegmentCache[item.Id]=CurvedSupports.Segments(item,true).ToArray();
    }
    private AnnotationGeometry CachedAnnotationGeometry(DrawingAnnotation item,ProjectSnapshot project)
    {
        if(annotationGeometryCache.TryGetValue(item.Id,out var cached)&&ReferenceEquals(cached.Item,item))return cached.Geometry;
        var result=item.Geometry(project);
        // A drag preview is transient; retain the stored object's geometry for cancel/repaint.
        if(detailDragOriginal?.Id!=item.Id)annotationGeometryCache[item.Id]=(item,result);
        return result;
    }
    private void DrawRetainedScene(DrawingContext drawing)
    {
        EnsureView();
        var size=new Size(ActualWidth,ActualHeight);var dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if(panning&&retainedScene is not null&&!sceneDirty&&sceneSize==size&&sceneDpi==dpi&&sceneScale==pixelsPerInch)
        {
            // Pan reuses the retained world drawing at a translation, including content outside
            // the viewport clip. Rebuild the screen hit map once when the gesture ends.
            drawing.PushTransform(new TranslateTransform((sceneCenterX-centerX)*pixelsPerInch,(centerY-sceneCenterY)*pixelsPerInch));
            drawing.DrawDrawing(retainedScene);drawing.Pop();overlayFrameCount++;return;
        }
        if(retainedScene is null||sceneDirty||sceneSize!=size||sceneDpi!=dpi||sceneCenterX!=centerX||sceneCenterY!=centerY||sceneScale!=pixelsPerInch)
        {
            var scene=new DrawingGroup();
            using(var content=scene.Open())
            {
                labelRects.Clear();dimensionLines.Clear();
                if(ReferenceSystem is not null)DrawOrigin(content);
                DrawConstructionLines(content);DrawModel(content);DrawAnnotations(content);
                foreach(var dimension in Dimensions.Where(d=>LayerVisible("DIMENSIONS")&&d.ReferenceSystemId==ReferenceSystem?.Id))DrawDimension(content,dimension);
                foreach(var axis in VisibleAxes().OrderBy(a=>a.Family).ThenBy(a=>a.Coordinate.Inches))DrawAxis(content,axis);
            }
            if(scene.CanFreeze)scene.Freeze();
            retainedScene=scene;sceneDirty=false;sceneSize=size;sceneDpi=dpi;sceneCenterX=centerX;sceneCenterY=centerY;sceneScale=pixelsPerInch;sceneBuildCount++;
            RebuildMemberHitIndex();
        }
        drawing.DrawDrawing(retainedScene);overlayFrameCount++;
    }
}
