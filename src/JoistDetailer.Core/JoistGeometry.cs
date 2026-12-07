using System.Collections.Immutable;
using System.Globalization;

namespace JoistDetailer.Core;

/// <summary>Signed end minus start rise at the reference bearings; seat sizes are entered, not designed.</summary>
public sealed record JoistSlopeGeometry(Length Rise, Length? LeftSeatRun = null, Length? RightSeatRun = null,
    Length? LeftSeatWidth = null, Length? RightSeatWidth = null)
{
    public void Validate()
    {
        foreach (var size in new[] { LeftSeatRun, RightSeatRun, LeftSeatWidth, RightSeatWidth })
            if (size is { Inches: <= 0 }) throw new ArgumentException("Entered seat runs and widths must be positive; leave unknown sizes blank.");
    }
    public JoistSlopeGeometry Reversed() => new(Rise * -1, RightSeatRun, LeftSeatRun, RightSeatWidth, LeftSeatWidth);
}

/// <summary>Signed axial offset per transverse inch of the bearing line. Null denotes an unoriented point support.</summary>
public sealed record JoistEndSkew(decimal? LeftRatio, decimal? RightRatio);

public sealed record JoistGeometryResult(Length PlanReference, Length PlanOverall, Length? Rise,
    Length? SlopedReference, Length? SlopedOverall, decimal? SlopePerFoot,
    Length? StartTipElevation, Length? EndTipElevation, Length? LeftSeatFall, Length? RightSeatFall,
    decimal? LeftSkewRatio, decimal? RightSkewRatio, Length? LeftSkewOffset, Length? RightSkewOffset);

/// <summary>V20 drafting convention, not a manufacturer cut-length or connection-design rule.</summary>
public static class JoistGeometry
{
    public const string Convention = "Plan projection; signed bearing rise; derived inches 0.000001 nearest/away; skew ratio 12 decimals";
    public static decimal Round(decimal value) => decimal.Round(value, 6, MidpointRounding.AwayFromZero);
    // Decimal Newton iteration. Scaling avoids squaring long dimensions. No binary floating point in model calculations.
    public static decimal Sqrt(decimal value)
    {
        if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        if (value == 0) return 0;
        var x = value >= 1 ? value : 1m; var previous=0m;
        for (var i = 0; i < 200; i++)
        {
            var next = (x + value / x) / 2m;
            if (next == previous || next == x || decimal.Abs(next - x) < 0.000000000000000000000000001m) return next;
            previous=x; x = next;
        }
        throw new ArithmeticException("Geometry square root did not converge.");
    }
    public static Length Hypot(Length dx, Length dy)
    {
        var a = decimal.Abs(dx.Inches); var b = decimal.Abs(dy.Inches);
        if (a == 0) return new(b);
        if (b == 0) return new(a);
        var largest = Math.Max(a,b); var ratio = Math.Min(a,b) / largest;
        return new(Round(largest * Sqrt(1 + ratio * ratio)));
    }
    public static Length Distance(PlanPoint a, PlanPoint b) => Hypot(b.X-a.X,b.Y-a.Y);
    public static PlanPoint AtStation(PlanPoint a, PlanPoint b, Length station)
    {
        var length = Distance(a,b);
        if (length.Inches <= 0 || station.Inches < 0 || station.Inches > length.Inches)
            throw new ArgumentException("Station must be inside a nonzero segment.");
        if (station == Length.Zero) return a;
        if (station == length) return b;
        if (a.X == b.X) return new(a.X,a.Y+station*Math.Sign((b.Y-a.Y).Inches));
        if (a.Y == b.Y) return new(a.X+station*Math.Sign((b.X-a.X).Inches),a.Y);
        var t = station.Inches / length.Inches;
        // Round the delta, keeping translation and orthogonal transformations invariant.
        return new(a.X+new Length(Round((b.X-a.X).Inches*t)),a.Y+new Length(Round((b.Y-a.Y).Inches*t)));
    }
    public static decimal? Skew(PlanPoint a, PlanPoint b, SupportElement support,SupportAttachment? attachment=null)
    {
        if (support.Kind == SupportKind.Column) return null;
        var x = (b.X-a.X).Inches; var y = (b.Y-a.Y).Inches;
        var sx = (support.End.X-support.Start.X).Inches; var sy = (support.End.Y-support.Start.Y).Inches;
        if(support.Curve is not null)(sx,sy)=CurvedSupports.Tangent(support,attachment is null?CurvedSupports.NearestFraction(support,a):CurvedSupports.Fraction(support,attachment));
        var cross = x*sy-y*sx;
        if (cross == 0) throw new ArgumentException("A joist must cross its bearing support; parallel bearing lines do not define an end skew.");
        return decimal.Round((x*sx+y*sy)/cross,12,MidpointRounding.AwayFromZero);
    }
    public static JoistEndSkew? DeriveSkew(JoistPlacement placement, ImmutableArray<SupportElement> supports, string plan, bool includeSquare = false)
    {
        var (a,b) = PlacementOperations.Resolve(placement,supports,plan);
        var left = Skew(a,b,supports.Single(s=>s.Id==placement.Start.SupportId),placement.Start);
        var right = Skew(a,b,supports.Single(s=>s.Id==placement.End.SupportId),placement.End);
        return !includeSquare && left.GetValueOrDefault()==0 && right.GetValueOrDefault()==0 ? null : new(left,right);
    }
    public static JoistInstance Recalculate(JoistInstance j, ImmutableArray<SupportElement> supports) => j.Placement is not {} placement ? j : j with
    {
        Definition = j.Definition with { ReferenceLength = PlacementOperations.DeriveReferenceLength(placement,supports,j.PlanId), EndSkew = DeriveSkew(placement,supports,j.PlanId,j.Definition.SlopeGeometry is not null) }
    };
    public static ProjectSnapshot Recalculate(ProjectSnapshot p) { p=BeamSlopeLinks.Update(p);return p with { Joists=p.Joists.Select(j=>Recalculate(j,p.Supports)).ToImmutableArray() }; }
    public static JoistInstance UpdateSkew(JoistInstance j, ImmutableArray<SupportElement> supports) => j.Placement is not {} a ? j : j with
    { Definition=j.Definition with {EndSkew=DeriveSkew(a,supports,j.PlanId,j.Definition.SlopeGeometry is not null)} };
    public static ProjectSnapshot UpdateSkew(ProjectSnapshot p) {p=BeamSlopeLinks.Update(p);return p with {Joists=p.Joists.Select(j=>UpdateSkew(j,p.Supports)).ToImmutableArray()};}
    public static bool IsSpecial(JoistDefinition d) => d.SlopeGeometry is { Rise.Inches: not 0 } || d.EndSkew?.LeftRatio is not (null or 0) || d.EndSkew?.RightRatio is not (null or 0)
        || !string.IsNullOrWhiteSpace(d.Slope) && d.Slope.Trim()!="0";
    public static JoistGeometryResult Calculate(JoistDefinition d)
    {
        if (d.ReferenceLength.Inches<=0 || d.HorizontalOverallLength.Inches<=0) throw new ArgumentException("Reference and overall lengths must be positive.");
        d.SlopeGeometry?.Validate();
        var g=d.SlopeGeometry; var run=d.ReferenceLength.Inches; var rise=g?.Rise.Inches;
        var ratio=rise/run;
        var factor=ratio is {} r?Sqrt(1+r*r):(decimal?)null;
        Length? Value(decimal? value)=>value is {} v?new(Round(v)):null;
        return new(d.ReferenceLength,d.HorizontalOverallLength,g?.Rise,Value(run*factor),Value(d.HorizontalOverallLength.Inches*factor),rise is {} signedRise?decimal.Round(signedRise*12/run,12,MidpointRounding.AwayFromZero):null,
            Value(-d.Left.TopExtension.Inches*ratio),Value(rise+d.Right.TopExtension.Inches*ratio),
            Value(g?.LeftSeatRun?.Inches*ratio),Value(g?.RightSeatRun?.Inches*ratio),d.EndSkew?.LeftRatio,d.EndSkew?.RightRatio,
            Value(g?.LeftSeatWidth?.Inches*d.EndSkew?.LeftRatio),Value(g?.RightSeatWidth?.Inches*d.EndSkew?.RightRatio));
    }
    public static string Summary(JoistDefinition d)
    {
        var g=Calculate(d);
        string L(Length? l)=>l?.ToArchitecturalExact() ?? "unknown";
        string R(decimal? r)=>r?.ToString("0.######",CultureInfo.InvariantCulture) ?? "unknown";
        string A(decimal? r)=>r is {} n?(Math.Atan((double)n)*180/Math.PI).ToString("0.###",CultureInfo.InvariantCulture)+" deg":"unknown";
        return $"Plan REF {L(g.PlanReference)} / OAL {L(g.PlanOverall)} | Rise {L(g.Rise)} | Slope {R(g.SlopePerFoot)} in/ft\n"
            +$"Sloped REF {L(g.SlopedReference)} / OAL {L(g.SlopedOverall)} | Tip elevations from start {L(g.StartTipElevation)} / {L(g.EndTipElevation)}\n"
            +$"Seat fall along member (start/end) {L(g.LeftSeatFall)} / {L(g.RightSeatFall)} | End skew ratios {R(g.LeftSkewRatio)} / {R(g.RightSkewRatio)} ({A(g.LeftSkewRatio)} / {A(g.RightSkewRatio)})\n"
            +$"Skew offsets across entered widths {L(g.LeftSkewOffset)} / {L(g.RightSkewOffset)}";
    }
}
