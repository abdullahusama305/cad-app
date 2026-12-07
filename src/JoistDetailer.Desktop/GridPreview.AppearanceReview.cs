using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public sealed partial class GridPreview
{
    // Executed by the Windows UI harness; measures the same font/layout paths used on screen.
    internal string ReviewAnnotationMetrics()
    {
        var values=new List<double>{BubbleRadius,MakeText("A",Brushes.White,BubbleRadius*.77).Height,
            MakeText("24K8",Brushes.White,12).Height,MakeText("W24x55",Brushes.White,12).Height};
        foreach(var height in new[]{new Length(.125m),new Length(6),new Length(12),new Length(120)})
        {
            values.Add(MakeText("12'-0\"",Brushes.White,FixedDrawingStyle.AnnotationHeight(height,settings.DrawingScaleDenominator)).Height);
            var style=new DrawingTextStyle{Height=height};
            var label=new DraftLabel(default,"NOTES\nJOIST BEARING"){Style=style};
            values.Add(StyledText(label,Brushes.White,FixedDrawingStyle.AnnotationHeight(height,settings.DrawingScaleDenominator)/(double)height.Inches).Text.Height);
        }
        return string.Join("|",values.Select(v=>v.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
    }
}
