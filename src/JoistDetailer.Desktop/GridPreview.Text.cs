using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private DrawingPasteSession? pasteSession;
    private DrawingAnnotation? pastePreview;
    private readonly Dictionary<Guid,List<Geometry>> styledTextBounds=[];
    public void BeginDrawingPaste(DrawingAnnotation item)
    {
        if(annotationProject is null || modelPlan is null)throw new ArgumentException("Choose a drawing plan first.");
        var session=new DrawingPasteSession(annotationProject,modelPlan,item);
        CancelTransientInteraction();ClearSelection();LabelEditingEnabled=false;InteractionMode=GridViewportMode.DrawingPaste;
        pasteSession=session;Report("Click to place text or drawing item. Esc cancels; Ctrl+V places another copy.");Focus();InvalidateVisual();
    }
    private void CancelDrawingPaste(){pasteSession?.Cancel();pasteSession=null;pastePreview=null;}
    private bool MoveDrawingPaste(Point at)
    {
        if(panning || pasteSession is not {} session)return false;
        try{pastePreview=session.Preview(PickDrawingPoint(at));}
        catch(Exception ex)when(MainWindow.IsUserError(ex)){pastePreview=null;Report(ex.Message);}
        InvalidateOverlay();return true;
    }
    private void PickDrawingPaste(Point at)
    {
        if(pasteSession is not {} session)return;
        try
        {
            var item=session.Pick(PickDrawingPoint(at));pasteSession=null;pastePreview=null;InteractionMode=GridViewportMode.Select;
            DetailChanged?.Invoke(this,new(session.Source,item,null));
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}
        InvalidateVisual();
    }
    private void DrawDrawingPaste(DrawingContext dc)
    {if(pastePreview is {} preview)DrawAnnotation(dc,preview,preview.Geometry(annotationProject!),SelectionBrush,false);}
    private (FormattedText Text,Point Offset) StyledText(DraftLabel label,Brush brush,double scale)
    {
        var style=label.Style!;
        var typeface=new Typeface(new FontFamily(style.Font),style.Italic?FontStyles.Italic:FontStyles.Normal,style.Bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
        var size=Math.Max(.01,(double)style.Height.Inches*scale/Math.Max(.1,typeface.CapsHeight));
        var text=new FormattedText(label.Text.Replace("\r\n","\n").Replace('\r','\n').Replace("\t","    "),System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,typeface,size,brush,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        if(style.Underline)text.SetTextDecorations(TextDecorations.Underline);
        var align=(int)style.Justification;
        text.TextAlignment=(align%3) switch {1=>TextAlignment.Center,2=>TextAlignment.Right,_=>TextAlignment.Left};
        // Keep MTEXT insertion-point attachment and multiline alignment consistent.
        text.MaxTextWidth=Math.Max(.01,text.WidthIncludingTrailingWhitespace);
        return(text,new(-text.MaxTextWidth*(align%3)/2,-text.Height*(align/3)/2));
    }
    private void DrawStyledText(DrawingContext dc,DrawingAnnotation item,DraftLabel label,Brush brush,bool track)
    {
        var (text,offset)=StyledText(label,brush,FixedDrawingStyle.AnnotationHeight(label.Style!.Height,settings.DrawingScaleDenominator)/(double)label.Style.Height.Inches);var at=Map(World(label.At));
        var rotation=new RotateTransform(-(double)label.RotationDegrees,at.X,at.Y);
        dc.PushTransform(rotation);dc.DrawText(text,new(at.X+offset.X,at.Y+offset.Y));dc.Pop();
        if(track)
        {
            if(!styledTextBounds.TryGetValue(item.Id,out var shapes))styledTextBounds[item.Id]=shapes=[];
            shapes.Add(new RectangleGeometry(new Rect(at.X+offset.X-3,at.Y+offset.Y-3,text.MaxTextWidth+6,text.Height+6)){Transform=rotation});
        }
    }
    private IEnumerable<WorldPoint> StyledTextExtents(DraftLabel label)
    {
        var (text,offset)=StyledText(label,Brushes.Black,1);var angle=(double)label.RotationDegrees*Math.PI/180;
        foreach(var p in new[]{offset,new Point(offset.X+text.MaxTextWidth,offset.Y),new Point(offset.X,offset.Y+text.Height),new Point(offset.X+text.MaxTextWidth,offset.Y+text.Height)})
            yield return new((double)label.At.X.Inches+p.X*Math.Cos(angle)+p.Y*Math.Sin(angle),(double)label.At.Y.Inches+p.X*Math.Sin(angle)-p.Y*Math.Cos(angle));
    }
    internal Guid? ReviewTextHit(PlanPoint point)=>HitDetail(Map(World(point)));
    internal void ReviewPastePointer(PlanPoint point,bool pick)
    {EnsureView();var at=Map(World(point));if(pick)PickDrawingPaste(at);else MoveDrawingPaste(at);}
}
