using System.Windows;
using System.Windows.Media;

namespace JoistDetailer.Desktop;

/// <summary>Original vector command icons, drawn at native toolbar size.</summary>
public sealed class CadIcon : FrameworkElement
{
    public string Kind { get; set; } = "Select";
    public CadIcon() { Width = 17; Height = 17; IsHitTestVisible = false; }
    protected override void OnRender(DrawingContext dc)
    {
        var ink = new Pen(Brushes.DarkSlateGray, 1);
        void Line(double x1, double y1, double x2, double y2) => dc.DrawLine(ink, new(x1,y1), new(x2,y2));
        switch (Kind)
        {
            case "Copy": dc.DrawRectangle(Brushes.WhiteSmoke,ink,new Rect(2,2,9,10));dc.DrawRectangle(Brushes.White,ink,new Rect(6,6,9,10));break;
            case "Move": dc.DrawGeometry(null,ink,Geometry.Parse("M1,8 L16,8 M8,1 L8,16 M1,8 L4,5 M1,8 L4,11 M16,8 L13,5 M16,8 L13,11 M8,1 L5,4 M8,1 L11,4 M8,16 L5,13 M8,16 L11,13"));break;
            case "Edit": dc.DrawGeometry(Brushes.Khaki,ink,Geometry.Parse("M2,11 L11,2 15,6 6,15 1,16 Z M2,11 L6,15 M10,3 L14,7"));break;
            case "Delete": dc.DrawRectangle(null,ink,new Rect(4,5,9,11));Line(2,4,15,4);Line(6,2,11,2);Line(7,7,7,14);Line(10,7,10,14);break;
            case "Search": dc.DrawEllipse(null,new Pen(Brushes.DarkSlateGray,1.5),new Point(7,7),5,5);Line(11,11,16,16);break;
            case "Bridging": ink=new Pen(Brushes.ForestGreen,1);Line(2,2,2,15);Line(15,2,15,15);Line(2,4,15,13);Line(2,13,15,4);break;
            case "Text": dc.DrawGeometry(null,new Pen(Brushes.Black,1.4),Geometry.Parse("M2,15 L8,2 14,15 M5,10 L11,10 M1,15 L5,15 M11,15 L15,15"));break;
            case "Designation": Line(2,2,2,15);Line(15,2,15,15);Line(2,10,15,10);dc.DrawGeometry(Brushes.DarkBlue,null,Geometry.Parse("M2,10 L6,8 6,12 Z M15,10 L11,8 11,12 Z"));break;
            case "Line": Line(2,14,14,2); break;
            case "Rectangle": dc.DrawRectangle(null,ink,new Rect(2,3,13,11)); break;
            case "Ellipse": dc.DrawEllipse(null,ink,new Point(8.5,8.5),7,5); break;
            case "Dot": dc.DrawEllipse(Brushes.Goldenrod,ink,new Point(8,8),3,3); break;
            case "AlignLeft": case "AlignRight": case "AlignTop": case "AlignBottom":
                if(Kind=="AlignRight")dc.PushTransform(new ScaleTransform(-1,1,8,8));
                if(Kind=="AlignTop")dc.PushTransform(new RotateTransform(90,8,8));
                if(Kind=="AlignBottom")dc.PushTransform(new RotateTransform(-90,8,8));
                Line(2,1,2,16);Line(2,4,14,4);Line(2,8,10,8);Line(2,12,13,12);
                if(Kind!="AlignLeft")dc.Pop();break;
            case "New":
                dc.DrawRectangle(Brushes.White, ink, new Rect(3,1,10,14)); Line(5,5,11,5); Line(5,8,11,8); break;
            case "Open":
                dc.DrawGeometry(Brushes.Khaki, ink, Geometry.Parse("M1,5 L6,5 8,3 15,3 15,14 1,14 Z M1,8 L16,8 13,14 1,14")); break;
            case "Save":
                dc.DrawRectangle(Brushes.SteelBlue, ink, new Rect(2,1,13,14));
                dc.DrawRectangle(Brushes.White, ink, new Rect(5,2,7,4)); dc.DrawRectangle(Brushes.WhiteSmoke, ink, new Rect(5,9,7,5)); break;
            case "Undo": case "Redo":
                if (Kind == "Redo") dc.PushTransform(new ScaleTransform(-1,1,8,8));
                dc.DrawGeometry(null, ink, Geometry.Parse("M3,6 C14,0 17,12 9,14 M3,6 L3,1 M3,6 L8,6"));
                if (Kind == "Redo") dc.Pop(); break;
            case "Select": dc.DrawGeometry(Brushes.Black, null, Geometry.Parse("M3,1 L3,15 7,11 10,16 12,15 9,10 15,9 Z")); break;
            case "Column": case "Beam":
                dc.DrawRectangle(Brushes.Goldenrod, ink, new Rect(2,2,13,3));
                dc.DrawRectangle(Brushes.Goldenrod, ink, new Rect(7,5,3,7));
                dc.DrawRectangle(Brushes.Goldenrod, ink, new Rect(2,12,13,3)); break;
            case "Wall":
                dc.DrawRectangle(Brushes.LightGray, ink, new Rect(2,2,13,13));
                Line(2,6,15,6); Line(2,11,15,11); Line(6,2,6,6); Line(10,6,10,11); Line(6,11,6,15); break;
            case "Joist":
                ink = new Pen(Brushes.DarkMagenta,1); Line(1,3,16,3); Line(1,14,16,14);
                dc.DrawGeometry(null,ink,Geometry.Parse("M1,3 L5,14 9,3 13,14 16,3")); break;
            case "Offset": Line(3,1,3,16); Line(13,1,13,16); Line(5,8,11,8); Line(8,5,11,8); Line(8,11,11,8); break;
            case "Dimension": Line(2,2,2,15); Line(15,2,15,15); Line(2,8,15,8); Line(1,10,5,6); Line(12,10,16,6); break;
            case "Grid": for(var n=3;n<=15;n+=6){ Line(n,1,n,16); Line(1,n,16,n); } break;
            case "List": dc.DrawRectangle(Brushes.White,ink,new Rect(1,2,15,13)); for(var n=6;n<=12;n+=3)Line(1,n,16,n); Line(5,2,5,15); break;
            case "Extents": dc.DrawGeometry(null,ink,Geometry.Parse("M1,6 L1,1 6,1 M11,1 L16,1 16,6 M16,11 L16,16 11,16 M6,16 L1,16 1,11")); break;
            case "Pan": dc.DrawGeometry(Brushes.Wheat,ink,Geometry.Parse("M4,9 L4,4 6,4 6,1 8,1 8,4 10,2 12,3 12,5 14,4 15,6 14,13 11,16 6,16 1,10 2,8 Z")); break;
            case "Refresh": ink = new Pen(Brushes.ForestGreen,1.5); dc.DrawGeometry(null,ink,Geometry.Parse("M14,6 C9,-2 0,3 3,11 M3,11 L1,8 M3,11 L6,9 M3,12 C8,20 18,13 14,7 M14,7 L11,8 M14,7 L16,10")); break;
        }
    }
}
