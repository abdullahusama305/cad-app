using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace JoistDetailer.Core;

public enum ConnectionHoleShape { Round, LongitudinalSlot, TransverseSlot }
public enum InstallationLocation { Shop, Field }
public enum FilletWeldSides { Near, Far, Both }

/// <summary>Rectangular hole pattern. X runs into the member from the outer seat end; Y runs across its width.</summary>
public sealed record SeatBoltPattern(int Rows,int Columns,Length FirstX,Length FirstY,Length Pitch,Length Gauge,
    Length BoltDiameter,Length HoleWidth,Length HoleLength,ConnectionHoleShape Shape,string BoltGrade,InstallationLocation Installation)
{
    public ImmutableArray<PlanPoint> Centers() => Enumerable.Range(0,Rows).SelectMany(r=>Enumerable.Range(0,Columns)
        .Select(c=>new PlanPoint(FirstX+Pitch*r,FirstY+Gauge*c))).ToImmutableArray();
    public Length ExtentX => Shape==ConnectionHoleShape.LongitudinalSlot?HoleLength:HoleWidth;
    public Length ExtentY => Shape==ConnectionHoleShape.TransverseSlot?HoleLength:HoleWidth;
    public void Validate(Length seatLength,Length seatWidth)
    {
        if(Rows is <1 or >20 || Columns is <1 or >20 || Rows*Columns>100) throw new ArgumentException("Use 1–20 rows/columns and at most 100 bolts per end.");
        if(!Enum.IsDefined(Shape) || !Enum.IsDefined(Installation)) throw new ArgumentException("Choose a known hole shape and installation location.");
        ArgumentException.ThrowIfNullOrWhiteSpace(BoltGrade);
        if(BoltDiameter.Inches<=0 || HoleWidth.Inches<=0 || HoleWidth.Inches<BoltDiameter.Inches || HoleLength.Inches<HoleWidth.Inches)
            throw new ArgumentException("Hole width must fit the positive bolt diameter; slot length must be at least hole width. This checks fit only, not code clearances.");
        if(Shape==ConnectionHoleShape.Round && HoleLength!=HoleWidth) throw new ArgumentException("A round hole has equal width and length.");
        if(Pitch.Inches<0 || Gauge.Inches<0 || Rows==1 && Pitch.Inches!=0 || Columns==1 && Gauge.Inches!=0)
            throw new ArgumentException("Use zero pitch/gauge for a single row/column and nonnegative spacing.");
        if(Rows>1 && Pitch.Inches<=ExtentX.Inches || Columns>1 && Gauge.Inches<=ExtentY.Inches)
            throw new ArgumentException("Holes may not overlap or touch each other.");
        if(FirstX.Inches-ExtentX.Inches/2<=0 || FirstY.Inches-ExtentY.Inches/2<=0
            || FirstX.Inches+Pitch.Inches*(Rows-1)+ExtentX.Inches/2>=seatLength.Inches
            || FirstY.Inches+Gauge.Inches*(Columns-1)+ExtentY.Inches/2>=seatWidth.Inches)
            throw new ArgumentException("Every hole/slot must lie strictly inside the seat outline. Code minimum edge distance is a separate check.");
    }
}
public sealed record SeatFilletWeld(Length Leg,Length LengthPerSide,FilletWeldSides Sides,string Electrode,InstallationLocation Installation)
{
    public int LineCount => Sides==FilletWeldSides.Both?2:1;
    public Length TotalLength => LengthPerSide*LineCount;
    public void Validate(Length seatLength)
    {
        if(!Enum.IsDefined(Sides) || !Enum.IsDefined(Installation)) throw new ArgumentException("Choose weld sides and installation location.");
        ArgumentException.ThrowIfNullOrWhiteSpace(Electrode);
        if(Leg.Inches<=0 || LengthPerSide.Inches<=0 || LengthPerSide.Inches>seatLength.Inches)
            throw new ArgumentException("Enter a positive fillet leg and longitudinal weld length no greater than the seat length.");
    }
}
public sealed record SeatConnection(Length Length,Length Width,Length? Thickness,Length? BearingLength,
    SeatBoltPattern? Bolts,SeatFilletWeld? Weld,string DetailReference,string Notes)
{
    public void Validate()
    {
        if(Length.Inches<=0 || Width.Inches<=0 || Thickness is {Inches:<=0} || BearingLength is {Inches:<=0} || BearingLength?.Inches>Length.Inches)
            throw new ArgumentException("Seat dimensions must be positive; bearing length cannot exceed seat length. Unknown thickness/bearing remain blank.");
        ArgumentNullException.ThrowIfNull(DetailReference); ArgumentNullException.ThrowIfNull(Notes);
        if(DetailReference.Length>120 || DetailReference.Any(char.IsControl) || Notes.Length>2000 || Notes.Count(c=>c=='\n')>19) throw new ArgumentException("Limit the detail reference to 120 characters and notes to 20 lines / 2000 characters.");
        Bolts?.Validate(Length,Width); Weld?.Validate(Length);
    }
}

public static class SeatConnections
{
    public static SeatConnection? Mirrored(SeatConnection? c) => c is null?null:c with {
        Bolts=c.Bolts is {} b?b with {FirstY=c.Width-b.FirstY-b.Gauge*(b.Columns-1)}:null,
        Weld=c.Weld is {} w?w with {Sides=w.Sides switch {FilletWeldSides.Near=>FilletWeldSides.Far,FilletWeldSides.Far=>FilletWeldSides.Near,_=>w.Sides}}:null};
    public static IEnumerable<(string Plan,string Mark,string Member,Guid Id,bool Left,EndDetail End)> Ends(ProjectSnapshot p)
    {
        foreach(var j in p.Joists) {yield return (j.PlanId,j.PieceMark,"Joist",j.Id,true,j.Definition.Left); yield return (j.PlanId,j.PieceMark,"Joist",j.Id,false,j.Definition.Right);}
        foreach(var s in p.Supports.Where(s=>s.GirderDetail is not null))
        {yield return(s.PlanId,GirderDetailing.Label(s),"Girder",s.Id,true,s.GirderDetail!.Left); yield return(s.PlanId,GirderDetailing.Label(s),"Girder",s.Id,false,s.GirderDetail!.Right);}
    }
    public static string Signature(SeatConnection c)
    {
        string? L(Length? n)=>n?.Inches.ToString("G29",CultureInfo.InvariantCulture);
        var b=c.Bolts; var w=c.Weld;
        return JsonSerializer.Serialize(new {Length=L(c.Length),Width=L(c.Width),Thickness=L(c.Thickness),Bearing=L(c.BearingLength),c.DetailReference,c.Notes,
            Bolts=b is null?null:new {b.Rows,b.Columns,X=L(b.FirstX),Y=L(b.FirstY),Pitch=L(b.Pitch),Gauge=L(b.Gauge),Diameter=L(b.BoltDiameter),Width=L(b.HoleWidth),Length=L(b.HoleLength),b.Shape,b.BoltGrade,b.Installation},
            Weld=w is null?null:new {Leg=L(w.Leg),Length=L(w.LengthPerSide),w.Sides,w.Electrode,w.Installation}});
    }
    public static string Summary(SeatConnection c)
    {
        string L(Length? n)=>n?.ToArchitecturalExact() ?? "unknown";
        var b=c.Bolts; var w=c.Weld;
        return $"Seat {L(c.Length)} x {L(c.Width)} x {L(c.Thickness)} | bearing {L(c.BearingLength)} | detail {c.DetailReference}\n"
            +(b is null?"Bolts: unspecified":$"{b.Rows*b.Columns} x {L(b.BoltDiameter)} {b.BoltGrade} ({b.Installation}); {b.Shape} {L(b.HoleWidth)} x {L(b.HoleLength)}; pitch {L(b.Pitch)}, gauge {L(b.Gauge)}")+"\n"
            +(w is null?"Weld: unspecified":$"Fillet {L(w.Leg)} x {L(w.LengthPerSide)} each; {w.Sides} longitudinal side(s); {w.Electrode} ({w.Installation}); total {L(w.TotalLength)}");
    }
    public static AnnotationGeometry Diagram(SeatConnection c,PlanPoint origin,Length textHeight,string title,string endStatus="")
    {
        c.Validate(); var lines=ImmutableArray.CreateBuilder<DraftSegment>(); var arcs=ImmutableArray.CreateBuilder<DraftArc>(); var labels=ImmutableArray.CreateBuilder<DraftLabel>();
        var dims=ImmutableArray.CreateBuilder<DraftDimension>();
        // A separate enlarged view: model geometry remains true-sized, viewport zoom controls inspection.
        PlanPoint P(Length x,Length y)=>new(origin.X+x,origin.Y+y);
        void Line(Length x1,Length y1,Length x2,Length y2)=>lines.Add(new(P(x1,y1),P(x2,y2)));
        void Arc(Length x,Length y,Length r,decimal start,decimal end)=>arcs.Add(new(P(x,y),r,start,end));
        var z=Length.Zero; var l=c.Length; var w=c.Width;
        Line(z,z,l,z); Line(l,z,l,w); Line(l,w,z,w); Line(z,w,z,z);
        if(c.Bolts is {} b) foreach(var center in b.Centers())
        {
            var r=b.HoleWidth*.5m; var half=(b.HoleLength-b.HoleWidth)*.5m; var x=center.X; var y=center.Y;
            if(b.Shape==ConnectionHoleShape.Round || half==Length.Zero) {Arc(x,y,r,0,180);Arc(x,y,r,180,360);}
            else if(b.Shape==ConnectionHoleShape.LongitudinalSlot)
            {Line(x-half,y-r,x+half,y-r);Line(x-half,y+r,x+half,y+r);Arc(x+half,y,r,270,450);Arc(x-half,y,r,90,270);}
            else {Line(x-r,y-half,x-r,y+half);Line(x+r,y-half,x+r,y+half);Arc(x,y+half,r,0,180);Arc(x,y-half,r,180,360);}
            var tick=b.HoleWidth*.25m; Line(x-tick,y,x+tick,y);Line(x,y-tick,x,y+tick);
        }
        if(c.Weld is {} weld)
        {
            var x=(l-weld.LengthPerSide)*.5m;
            foreach(var y in new[] {z,w}.Where((_,i)=>weld.Sides==FilletWeldSides.Both || (i==0)==(weld.Sides==FilletWeldSides.Near)))
            {Line(x,y,x+weld.LengthPerSide,y); var d=weld.Leg; Line(x,y,x+d,y+d);Line(x+d,y+d,x+d,y);}
        }
        dims.Add(new(P(z,textHeight*-3),P(l,textHeight*-3),l) {FirstOrigin=P(z,z),SecondOrigin=P(l,z)});
        dims.Add(new(P(l+textHeight*3,z),P(l+textHeight*3,w),w) {FirstOrigin=P(l,z),SecondOrigin=P(l,w)});
        var captions=new[] {title+" — LOCAL SEAT PLAN", "X from outer end into member; Y from near side; rectangular outline",endStatus,Summary(c)}
            .SelectMany(s=>s.Split('\n')).Where(t=>t.Length>0).Concat(c.Notes.Replace("\r","").Split('\n').Where(t=>t.Length>0)).Append("Recorded geometry only; bolt/weld strength, code edge distance and support fit require design.").ToArray();
        for(var i=0;i<captions.Length;i++) labels.Add(new(P(z,w+textHeight*(4+(captions.Length-1-i)*2)),captions[i]) {TextHeight=textHeight});
        return new(lines.ToImmutable(),labels.ToImmutable(),dims.ToImmutable()) {Arcs=arcs.ToImmutable()};
    }
}
