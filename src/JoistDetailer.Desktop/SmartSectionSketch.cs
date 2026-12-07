using System.Globalization;
using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed class SmartSectionSketch : FrameworkElement
{
    private SmartSectionCondition? condition;
    public SmartSectionCondition? Condition {get=>condition;set{condition=value;InvalidateVisual();}}
    private static Brush BrushFor(SectionInk ink)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(SectionIllustrations.Color(ink)));
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(new SolidColorBrush((Color)ColorConverter.ConvertFromString(SectionIllustrations.Background)),new Pen(Brushes.Silver,1),new Rect(0,0,ActualWidth,ActualHeight));
        if(condition is null||ActualWidth<=0||ActualHeight<=0)return;
        var picture=SectionIllustrations.For(condition.Code);var scale=Math.Min(ActualWidth/(double)SectionIllustrations.Width,ActualHeight/(double)SectionIllustrations.Height);
        dc.PushClip(new RectangleGeometry(new Rect(0,0,ActualWidth,ActualHeight)));
        dc.PushTransform(new TranslateTransform((ActualWidth-(double)SectionIllustrations.Width*scale)/2,(ActualHeight-(double)SectionIllustrations.Height*scale)/2));
        dc.PushTransform(new ScaleTransform(scale,scale));
        foreach(var stroke in picture.Strokes)
        {
            var pen=new Pen(BrushFor(stroke.Ink),stroke.Ink==SectionInk.Dimension?.65:.8){StartLineCap=PenLineCap.Square,EndLineCap=PenLineCap.Square};
            if(stroke.Dashed)pen.DashStyle=new DashStyle([7,3,1,3],0);
            for(var i=1;i<stroke.Points.Length;i++){var a=stroke.Points[i-1];var b=stroke.Points[i];dc.DrawLine(pen,new((double)a.X,(double)a.Y),new((double)b.X,(double)b.Y));}
        }
        foreach(var label in picture.Captions)
        {
            var text=new FormattedText(label.Text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Arial"),(double)label.Size,BrushFor(label.Ink),VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text,new((double)label.X-(label.Centered?text.Width/2:0),(double)label.Y));
        }
        dc.Pop();dc.Pop();dc.Pop();
    }
}
