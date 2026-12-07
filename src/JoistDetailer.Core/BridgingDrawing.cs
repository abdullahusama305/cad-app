using System.Collections.Immutable;

namespace JoistDetailer.Core;

public enum BridgingSymbolPattern { Standard, H }
public enum BridgingVerticalOrientation { Regular, TopFalling, TopRising, BottomRising, BottomFalling }
public sealed record BridgingDrawingStyle
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public BridgingSymbolPattern SymbolPattern {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public BridgingVerticalOrientation VerticalOrientation {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool AffectsPieceMarks {get;init;}
    public string TypeCode {get;init;}="";
    public bool ShowLabel {get;init;}=true;
    public Length TextHeight {get;init;}=new(12);
    public Length SymbolHalfHeight {get;init;}=new(8);
    public PlanPoint LabelOffset {get;init;}
    public void Validate(DrawingAnnotation row)
    {
        if(!row.IsBridging)throw new ArgumentException("Bridging drawing style requires a bridging row.");
        if(!Enum.IsDefined(SymbolPattern) || !Enum.IsDefined(VerticalOrientation))throw new ArgumentException("Choose a known bridging symbol and orientation.");
        if(SymbolPattern==BridgingSymbolPattern.H && (row.Kind!=AnnotationKind.HorizontalBridging || row.BridgingPlane!=BridgingPlane.Both || VerticalOrientation!=BridgingVerticalOrientation.Regular))
            throw new ArgumentException("The H drafting symbol uses horizontal bridging on both chords, with regular orientation.");
        if(VerticalOrientation!=BridgingVerticalOrientation.Regular && (row.Kind!=AnnotationKind.CrossBridging || SymbolPattern!=BridgingSymbolPattern.Standard))
            throw new ArgumentException("V corner orientations apply to the X category only. Choose Regular for horizontal, uplift or H symbols.");
        if(AffectsPieceMarks && !row.IsLinkedBridging)throw new ArgumentException("Link this row to joists before including its attachments in piece marking.");
        ArgumentNullException.ThrowIfNull(TypeCode);
        if(row.Kind==AnnotationKind.CrossBridging ? !BridgingTypes.All.Any(t=>t.Code==TypeCode) : TypeCode.Length!=0)
            throw new ArgumentException("Select an X bridging type; other categories do not use a type code.");
        if(TextHeight.Inches is <.125m or >120 || SymbolHalfHeight.Inches is <=0 or >120)
            throw new ArgumentException("Use text height from 1/8 to 120 inches and symbol half-height above zero through 120 inches.");
        DrawingTextStyle.ValidateText(row.Text);
        ArgumentException.ThrowIfNullOrWhiteSpace(row.Material);ArgumentNullException.ThrowIfNull(row.Division);
        if(row.Material.Length>250 || row.Division.Length>50)throw new ArgumentException("Material supports 250 characters and division 50 characters.");
    }
}
public sealed record BridgingType(string Code,string Description,string Model,string Attachment);
public static class BridgingTypes
{
    // Visible descriptive catalog only: S2V18-sample2@1:01. No capacity or connection solver.
    public static ImmutableArray<BridgingType> All {get;}=[
        new("001","X-Welded/Welded-Joist/Joist","X","Welded on chord / Welded on chord"),
        new("002","X-Welded/Welded-Joist/Beam","X","Welded on chord / Welded on chord"),
        new("003","X-Welded/Welded-Joist/Wall","X","Welded on chord / Welded on angle"),
        new("004","X-Bolted/Bolted-Joist/Joist","X","Bolted on angle / Bolted on angle"),
        new("005","X-Bolted/Welded-Joist/Beam","X","Bolted on angle / Welded on chord"),
        new("006","X-Bolted/Welded-Joist/Wall","X","Bolted on angle / Welded on angle"),
        new("007","X-Bolted/Welded-Joist/Joist","X","Bolted on angle / Welded on chord"),
        new("008","X-Bolted/Bolted-Joist/Beam","X","Bolted on angle / Bolted on angle"),
        new("009","X-Bolted/Bolted-Joist/Wall","X","Bolted on angle / Bolted on angle")];
    public static string[] Materials => ["L 1 1/4 x 0.109 (25')","L 1 1/2 x 0.109 (25')","L 1 3/4 x 0.143 (25')","L 2 1/2 x 0.188 (25')","L 2 x 0.125 (25')"];
}
public static class BridgingDrawing
{
    public static string PatternCode(DrawingAnnotation row)=>row.BridgingStyle is not {} s?"":s.SymbolPattern==BridgingSymbolPattern.H?"H":s.VerticalOrientation==BridgingVerticalOrientation.Regular?"":"V:"+s.VerticalOrientation;
    public static string CategoryName(DrawingAnnotation row)=>row.BridgingStyle?.SymbolPattern==BridgingSymbolPattern.H?"H":row.Kind.ToString();
    public static BridgingDrawingStyle TransformStyle(BridgingDrawingStyle style,OrthogonalTransform transform)=>style with
    {
        LabelOffset=transform.Vector(style.LabelOffset),
        VerticalOrientation=transform.Operation is not (AssemblyTransform.MirrorHorizontal or AssemblyTransform.MirrorVertical)?style.VerticalOrientation:style.VerticalOrientation switch
        {BridgingVerticalOrientation.TopFalling=>BridgingVerticalOrientation.BottomRising,BridgingVerticalOrientation.TopRising=>BridgingVerticalOrientation.BottomFalling,
            BridgingVerticalOrientation.BottomRising=>BridgingVerticalOrientation.TopFalling,BridgingVerticalOrientation.BottomFalling=>BridgingVerticalOrientation.TopRising,_=>BridgingVerticalOrientation.Regular}
    };
    public static string LineType(DrawingAnnotation row)=>row.BridgingStyle is null?"DASHED":row.BridgingStyle.SymbolPattern==BridgingSymbolPattern.H?"Continuous":row.Kind switch
        {AnnotationKind.HorizontalBridging=>"JD_BRIDGE_HORIZONTAL",AnnotationKind.UpliftBridging=>"JD_BRIDGE_UPLIFT",_=>"Continuous"};
    public static ImmutableArray<PlanPoint> Points(ProjectSnapshot p,DrawingAnnotation row)=>row.IsLinkedBridging?LinkedBridging.Points(p,row):[row.Start,row.End];
    public static PlanPoint Center(ProjectSnapshot p,DrawingAnnotation row)
    {var points=Points(p,row);return new((points[0].X+points[^1].X)*.5m,(points[0].Y+points[^1].Y)*.5m);}
    public static PlanPoint LabelPoint(ProjectSnapshot p,DrawingAnnotation row)
    {var points=Points(p,row);var (x,y)=DimensionGeometry.Unit(points[0],points[^1]);var c=Center(p,row);var style=row.BridgingStyle!;var gap=style.TextHeight.Inches*.3m;return GridGeometry.Round(new(new(c.X.Inches-y*gap+style.LabelOffset.X.Inches),new(c.Y.Inches+x*gap+style.LabelOffset.Y.Inches)));}
    public static ImmutableArray<PlanPoint> DirectedPoints(ProjectSnapshot p,DrawingAnnotation row)
    {
        var points=Points(p,row);
        if(row.BridgingStyle?.VerticalOrientation is {} orientation && orientation!=BridgingVerticalOrientation.Regular && row.IsLinkedBridging)
        {
            // A directed run follows member-list order through rotation and copy. Geometric sorting alone
            // would silently swap the meaning of the four corners when an assembly turns 180 degrees.
            PlanPoint Anchor(int i){var j=p.Joists.Single(j=>j.Id==row.Members[i]);var e=PlacementOperations.Resolve(j.Placement!,p.Supports,j.PlanId);return JoistGeometry.AtStation(e.Start,e.End,row.BridgingStations[i]);}
            var first=Anchor(0);var last=Anchor(row.Members.Length-1);
            if(first.X.Inches>last.X.Inches || first.X==last.X && first.Y.Inches>last.Y.Inches)points=points.Reverse().ToImmutableArray();
        }
        return points;
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation row)
    {
        var points=DirectedPoints(p,row);var style=row.BridgingStyle!;
        var (x,y)=DimensionGeometry.Unit(points[0],points[^1]);
        var lines=ImmutableArray.CreateBuilder<DraftSegment>();
        PlanPoint Shift(PlanPoint q,decimal sign)=>GridGeometry.Round(new(new(q.X.Inches-y*style.SymbolHalfHeight.Inches*sign),new(q.Y.Inches+x*style.SymbolHalfHeight.Inches*sign)));
        if(style.SymbolPattern==BridgingSymbolPattern.H)
        {
            // H is an explicit drafting policy: end legs joined along the entered row line.
            foreach(var point in points)lines.Add(new(Shift(point,-1),Shift(point,1)));
            for(var i=1;i<points.Length;i++)lines.Add(new(points[i-1],points[i]));
        }
        else if(row.Kind==AnnotationKind.CrossBridging)
        {
            for(var i=1;i<points.Length;i++)
            {
                if(style.VerticalOrientation==BridgingVerticalOrientation.Regular){lines.Add(new(Shift(points[i-1],1),Shift(points[i],-1)));lines.Add(new(Shift(points[i-1],-1),Shift(points[i],1)));}
                else
                {
                    var top=style.VerticalOrientation is BridgingVerticalOrientation.TopFalling or BridgingVerticalOrientation.TopRising;
                    var falling=style.VerticalOrientation is BridgingVerticalOrientation.TopFalling or BridgingVerticalOrientation.BottomFalling;
                    lines.Add(new(Shift(points[i-1],top?1:-1),Shift(points[i],top?1:-1)));
                    lines.Add(new(Shift(points[i-1],falling?1:-1),Shift(points[i],falling?-1:1)));
                }
            }
        }
        else lines.Add(new(points[0],points[^1]));
        var angle=(decimal)(Math.Atan2((double)y,(double)x)*180/Math.PI);if(angle>90)angle-=180;if(angle<-90)angle+=180;
        ImmutableArray<DraftLabel> labels=style.ShowLabel?[new(LabelPoint(p,row),row.Text,angle+row.TextRotationDegrees){TextHeight=style.TextHeight,Style=new(){Height=style.TextHeight,Bold=true,Justification=TextJustification.BottomCenter}}]:[];
        if(style.ShowLabel && row.BridgingDetail?.ImposedMarks==true)
        {
            var detail=BridgingDetails.Resolve(p,row);var texts=row.BridgingPlane switch
            {BridgingPlane.Top=>new[]{detail.TopMark},BridgingPlane.Bottom=>new[]{detail.BottomMark},BridgingPlane.Both=>new[]{detail.TopMark,detail.BottomMark}.Distinct().ToArray(),_=>new[]{detail.TopMark}};
            labels=texts.Where(t=>t.Length>0).Select((t,i)=>new DraftLabel(GridGeometry.Round(new(new(LabelPoint(p,row).X.Inches-y*i*style.TextHeight.Inches*1.4m),new(LabelPoint(p,row).Y.Inches+x*i*style.TextHeight.Inches*1.4m))),t,angle+row.TextRotationDegrees){TextHeight=style.TextHeight,Style=new(){Height=style.TextHeight,Bold=true,Justification=TextJustification.BottomCenter}}).ToImmutableArray();
        }
        return new(lines.ToImmutable(),labels,[]);
    }
    public static DrawingAnnotation MoveGrip(ProjectSnapshot p,DrawingAnnotation row,int grip,PlanPoint point,PlanPoint delta)
    {
        var style=row.BridgingStyle ?? throw new ArgumentException("Choose a styled bridging row.");
        if(grip==-2)return row with {BridgingStyle=style with {LabelOffset=new(style.LabelOffset.X+delta.X,style.LabelOffset.Y+delta.Y)}};
        if(grip==-1)
        {
            if(row.IsLinkedBridging)
            {
                var stations=row.Members.Select((id,i)=>{var j=p.Joists.Single(j=>j.Id==id);var ends=PlacementOperations.Resolve(j.Placement!,p.Supports,row.Plan);var (x,y)=DimensionGeometry.Unit(ends.Start,ends.End);return row.BridgingStations[i]+new Length(delta.X.Inches*x+delta.Y.Inches*y);}).ToImmutableArray();
                return row with {BridgingStations=stations};
            }
            return row with {Start=new(row.Start.X+delta.X,row.Start.Y+delta.Y),End=new(row.End.X+delta.X,row.End.Y+delta.Y)};
        }
        if(row.IsLinkedBridging)throw new ArgumentException("Edit linked row stations to change its member anchors.");
        return grip switch {0=>row with {Start=point},1=>row with {End=point},_=>throw new ArgumentException("Choose a bridging grip.")};
    }
    public static DrawingAnnotation Link(ProjectSnapshot p,DrawingAnnotation row)
    {
        var vertical=row.Start.X==row.End.X;var horizontal=row.Start.Y==row.End.Y;
        if(!vertical && !horizontal)throw new ArgumentException("Linked rows require a horizontal or vertical transverse line. Use a free row for other directions.");
        var low=decimal.Min(vertical?row.Start.Y.Inches:row.Start.X.Inches,vertical?row.End.Y.Inches:row.End.X.Inches);
        var high=decimal.Max(vertical?row.Start.Y.Inches:row.Start.X.Inches,vertical?row.End.Y.Inches:row.End.X.Inches);
        var coordinate=vertical?row.Start.X:row.Start.Y;
        var matches=new List<(Guid Id,Length Station,decimal Position)>();
        foreach(var j in p.Joists.Where(j=>j.PlanId==row.Plan && j.Placement is not null && DrawingLayers.Visible(p,"JOISTS")))
        {
            var ends=PlacementOperations.Resolve(j.Placement!,p.Supports,row.Plan);
            if(vertical?ends.Start.Y!=ends.End.Y:ends.Start.X!=ends.End.X)continue;
            var position=vertical?ends.Start.Y.Inches:ends.Start.X.Inches;
            var from=vertical?ends.Start.X:ends.Start.Y;var to=vertical?ends.End.X:ends.End.Y;
            var station=(coordinate-from)*Math.Sign((to-from).Inches);
            if(position>=low && position<=high && station.Inches>=0 && station.Inches<=j.Definition.ReferenceLength.Inches)matches.Add((j.Id,station,position));
        }
        matches=matches.OrderBy(m=>m.Position).ToList();
        if(matches.Count<2 || matches[0].Position!=low || matches[^1].Position!=high)throw new ArgumentException("For a linked row, place both ends exactly on parallel joists. Otherwise clear Link joists to retain a free row.");
        if(row.BridgingStyle?.VerticalOrientation is {} orientation && orientation!=BridgingVerticalOrientation.Regular && (vertical?row.Start.Y.Inches>row.End.Y.Inches:row.Start.X.Inches>row.End.X.Inches))matches.Reverse();
        var result=row with {Members=matches.Select(m=>m.Id).ToImmutableArray(),BridgingStations=matches.Select(m=>m.Station).ToImmutableArray()};_=LinkedBridging.Points(p,result);return result;
    }
}
