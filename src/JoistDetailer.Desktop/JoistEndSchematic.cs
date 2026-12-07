using System.Globalization;
using System.Windows;
using System.Windows.Media;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

/// <summary>Original schematic of the recorded reference and extension values; not a fabrication detail.</summary>
public sealed class JoistEndSchematic : FrameworkElement
{
    public JoistDraft? Draft { get; set; }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var ink = new Pen(Brushes.DimGray,.8);
        var width = ActualWidth; if (width < 120) return;
        var left = 50d; var right = width-50;
        void Line(double x1,double y1,double x2,double y2) => dc.DrawLine(ink,new(x1,y1),new(x2,y2));
        void Text(string label,double x,double y)
        {
            var text = new FormattedText(label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface(JoistDetailer.Core.FixedDrawingStyle.FontFamily),11,Brushes.Black,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text,new Point(x-text.Width/2,y));
        }
        if(Draft is not null && !string.IsNullOrWhiteSpace(Draft.BearingRise))
        {
            try
            {
                var d=Draft.ToInstance(Guid.NewGuid()).Definition;
                var g=JoistDetailer.Core.JoistGeometry.Calculate(d);
                var run=(double)d.HorizontalOverallLength.Inches;
                var rise=(double)(g.EndTipElevation!.Value-g.StartTipElevation!.Value).Inches;
                var scale=Math.Min((width-40)/run,90/Math.Max(1,Math.Abs(rise)));
                var x=width/2-run*scale/2;
                var y=100+rise*scale/2;
                Line(x,y,x+run*scale,y-rise*scale);
                var bx=x+(double)d.Left.TopExtension.Inches*scale;
                var by=y+(double)g.StartTipElevation.Value.Inches*scale;
                Line(bx,by-8,bx,by+8);
                var ex=bx+(double)d.ReferenceLength.Inches*scale;
                var ey=by-(double)d.SlopeGeometry!.Rise.Inches*scale;
                Line(ex,ey-8,ex,ey+8);
                Text("Rise: "+d.SlopeGeometry.Rise.ToArchitecturalExact(),width/2,15);
                Text("Sloped REF: "+g.SlopedReference!.Value.ToArchitecturalExact(),width/2,145);
                Text("Straight reference-line geometry",width/2,175);
                return;
            }
            catch(Exception ex) when(MainWindow.IsUserError(ex)) { }
        }
        Line(left,32,left,146); Line(right,32,right,146);
        dc.DrawEllipse(null,ink,new(left,32),4,4); dc.DrawEllipse(null,ink,new(right,32),4,4);
        Line(20,58,width-20,58); Line(left,83,right,83);
        foreach (var x in new[] {20,left,right,width-20}) Line(x-3,61,x+3,55);
        dc.DrawRectangle(Brushes.Silver,ink,new Rect(20,110,width/2-34,5));
        dc.DrawRectangle(Brushes.Silver,ink,new Rect(width/2+14,110,width/2-34,5));
        dc.DrawRectangle(Brushes.Silver,ink,new Rect(60,158,width/2-74,5));
        dc.DrawRectangle(Brushes.Silver,ink,new Rect(width/2+14,158,width/2-74,5));
        Line(60,116,width/2-25,156); Line(width-60,116,width/2+25,156);
        Text("EXT",(20+left)/2,87); Text("EXT",(right+width-20)/2,87);
        var reference = "Reference: —"; var overall = "Horizontal OAL: —";
        if (Draft is not null)
        {
            try
            {
                var length = JoistDetailer.Core.Length.Parse(Draft.Reference);
                reference = "Reference: " + length.ToArchitecturalExact();
                overall = "Horizontal OAL: " + (length + Draft.Left.ToDetail().TopExtension
                    + Draft.Right.ToDetail().TopExtension).ToArchitecturalExact();
            }
            catch (Exception ex) when (MainWindow.IsUserError(ex)) { }
        }
        Text(overall,width/2,38); Text(reference,width/2,65);
        Text("Schematic · not to scale",width/2,175);
    }
}
