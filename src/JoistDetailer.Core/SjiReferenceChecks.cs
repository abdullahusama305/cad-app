using System.Collections.Immutable;
using System.Globalization;

namespace JoistDetailer.Core;

/// <summary>Explicit mapping to SJI published span. The adjustment follows reference-length edits.</summary>
public sealed record JoistTableInputs(Length SpanAdjustment,bool TotalIncludesSelfWeight,decimal LiveDeflectionRatio,string SpanNote)
{
    public void Validate(Length reference)
    {
        if (reference.Inches + SpanAdjustment.Inches <= 4) throw new ArgumentException("Published SJI span must exceed four inches.");
        if (LiveDeflectionRatio < 1 || LiveDeflectionRatio > 10000) throw new ArgumentException("Enter a deflection denominator from 1 to 10000 (e.g. 360 for L/360).");
        ArgumentException.ThrowIfNullOrWhiteSpace(SpanNote);
    }
}

public sealed record SjiTableEvaluation(DesignationCheck Check,Length? TableSpan = null,CatalogLoadRow? Capacity = null,
    decimal? CheckedTotalPlf = null,decimal? AllowedLivePlf = null,bool Interpolated = false,
    SjiKcsScreen? Kcs = null,bool ShortSpanCalculated = false)
{
    public decimal? TotalUtilization => Capacity is null || CheckedTotalPlf is null ? null : CheckedTotalPlf / Capacity.TotalCapacityPlf;
}

public sealed record SjiKcsScreen(decimal MomentDemandKipInches,decimal MomentCapacityKipInches,
    decimal ShearDemandPounds,decimal ShearCapacityPounds,decimal GrossInertiaIn4,decimal LiveDeflectionInches,
    decimal AllowedLiveDeflectionInches,decimal ShearDeflectionFactor,string SpanAssumption);

public static class SjiReferenceChecks
{
    public const string Scope = "Uniform gravity-load screening only; end reactions, connections, extensions, uplift, concentrated loads, bridging and erection stability remain separate checks.";
    public static SjiTableEvaluation Evaluate(JoistDefinition joist,EngineeringCatalog catalog)
    {
        var version = catalog.Id+" / "+catalog.Edition;
        SjiTableEvaluation Stop(DesignationStatus status,string reason) => new(new(status,reason,version));
        if (catalog.DemonstrationOnly || catalog.Calculation != CatalogCalculation.Sji2020Asd)
            return Stop(DesignationStatus.Unsupported,"Select the SJI 2020 ASD reference profile.");
        if (joist.Loads is null || joist.TableInputs is not { } input)
            return Stop(DesignationStatus.IncompleteInputs,"Enter service TL/LL and SJI table-span, self-weight and deflection inputs in Engineering reference catalog.");
        input.Validate(joist.ReferenceLength); joist.Loads.Validate();
        if (JoistGeometry.IsSpecial(joist))
            return Stop(DesignationStatus.Unsupported,"This profile screens horizontal joists only. Slope, pitch and skew require separate review.");
        var span = joist.ReferenceLength + input.SpanAdjustment;
        if(catalog.Index.ByKcsDesignation.TryGetValue(joist.Designation.Trim(),out var kcs)) return EvaluateKcs(joist,catalog,span,kcs);
        var rows = catalog.Index.ByDesignation[joist.Designation.Trim()].OrderBy(r=>r.Span.Inches).ToArray();
        if (rows.Length == 0) return Stop(DesignationStatus.Unsupported,"Designation is absent from the installed ASD reference data. Install the extended catalog for KCS/DLH screening.");
        var row = rows.SingleOrDefault(r=>r.Span==span); var interpolated = false;var shortSpanCalculated=false;
        if(row is null && span.Inches<rows[0].Span.Inches && rows[0].Series=="DLH" && catalog.Index.ByDlhDesignation.TryGetValue(joist.Designation.Trim(),out var shortRule))
        {
            // The ten-foot lower bound is a conservative software scope limit, not a tabulated DLH capacity boundary.
            if(span.Inches<120) return new(new(DesignationStatus.OutsideLimits,"DLH short-span screening is limited to spans of at least 10 ft; shorter geometry requires separate review.",version),span);
            if(rows[0].Span!=shortRule.FirstTableSpan || rows[0].LiveCapacityPlf!=shortRule.FirstTableLivePlf)
                return new(new(DesignationStatus.Unsupported,"The DLH short-span anchor is missing or inconsistent.",version),span);
            var feet=span.Inches/12m;var totalLimit=span.Inches<shortRule.SafeLoadStartsAt.Inches?shortRule.MaximumLoadPlf:shortRule.SafeLoadPounds/feet;
            var factor=(shortRule.FirstTableSpan.Inches/12m-.33m)/(feet-.33m);
            var live=Math.Min(totalLimit,shortRule.FirstTableLivePlf*factor*factor);
            row=rows[0] with {Span=span,TotalCapacityPlf=totalLimit,LiveCapacityPlf=live,NextPublishedSpan=null,
                SourcePage=$"{shortRule.SourcePage}; calculated from {(span.Inches<shortRule.SafeLoadStartsAt.Inches ? "MAX LOAD (lb/ft)" : "SAFE LOAD (lb) / actual span (ft)")} and shortest-column deflection rule"};
            shortSpanCalculated=true;
        }
        if (row is null)
        {
            if (span.Inches < rows[0].Span.Inches || span.Inches > rows[^1].Span.Inches)
                return new(new(DesignationStatus.OutsideLimits,"Span is outside the installed reference range; shorter-span extensions and extrapolation are not implemented.",version),span);
            var lo = rows.Last(r=>r.Span.Inches < span.Inches); var hi = rows.First(r=>r.Span.Inches > span.Inches);
            if ((lo.Series=="DLH" ? lo.NextPublishedSpan!=hi.Span : hi.Span.Inches-lo.Span.Inches != 12) || lo.ApproximateWeightPlf != hi.ApproximateWeightPlf || lo.NominalDepth != hi.NominalDepth)
                return new(new(DesignationStatus.Unsupported,"Missing or inconsistent adjacent reference rows; interpolation across a gap is prohibited.",version),span);
            var t = (span.Inches-lo.Span.Inches)/(hi.Span.Inches-lo.Span.Inches);
            row = lo with { Span = span,TotalCapacityPlf = lo.TotalCapacityPlf+(hi.TotalCapacityPlf-lo.TotalCapacityPlf)*t,
                LiveCapacityPlf = lo.LiveCapacityPlf+(hi.LiveCapacityPlf-lo.LiveCapacityPlf)*t,
                SourcePage = $"{lo.SourcePage}; interpolated {lo.Span.ToArchitecturalExact()} to {hi.Span.ToArchitecturalExact()}" };
            interpolated = true;
        }
        var total = joist.Loads.TotalPlf+(input.TotalIncludesSelfWeight ? 0 : row.ApproximateWeightPlf!.Value);
        var liveLimit = Math.Min(row.TotalCapacityPlf,row.LiveCapacityPlf*360m/input.LiveDeflectionRatio);
        var pass = total <= row.TotalCapacityPlf && joist.Loads.LivePlf <= liveLimit;
        static string N(decimal d) => d.ToString("0.####",CultureInfo.InvariantCulture);
        var reason = $"{(pass ? "Passes table screening only" : "Exceeds table screening limit")}: span {span.ToArchitecturalExact()}, TL {N(total)}/{N(row.TotalCapacityPlf)}, LL {N(joist.Loads.LivePlf)}/{N(liveLimit)} lb/ft at L/{N(input.LiveDeflectionRatio)}. "
            +(input.TotalIncludesSelfWeight ? "Entered TL includes joist self-weight. " : $"Added approximate joist self-weight {N(row.ApproximateWeightPlf!.Value)} lb/ft; accessories must be included in entered TL. ")
            +row.SourcePage+". "+Scope;
        return new(new(pass ? DesignationStatus.Valid : DesignationStatus.OutsideLimits,reason,version),span,row,total,liveLimit,interpolated,ShortSpanCalculated:shortSpanCalculated);
    }
    private static SjiTableEvaluation EvaluateKcs(JoistDefinition joist,EngineeringCatalog catalog,Length span,CatalogKcsRow r)
    {
        var version=catalog.Id+" / "+catalog.Edition;
        var maxSpan=Math.Min(720m,r.NominalDepth.Inches*24m);
        if(span.Inches<120 || span.Inches>maxSpan)
            return new(new(DesignationStatus.OutsideLimits,$"KCS screening requires span from 10 ft through {new Length(maxSpan).ToArchitecturalExact()} (60 ft and span/depth 24 limits).",version),span);
        var input=joist.TableInputs!;var loads=joist.Loads!;var inches=span.Inches;
        var total=loads.TotalPlf+(input.TotalIncludesSelfWeight?0:r.ApproximateWeightPlf);
        const decimal ePsi=29000000m,shearFactor=1.15m;
        // Full entered table span is conservative relative to SJI's (span - .33 ft) design-length example.
        // This deliberately avoids silently inferring a support/reaction location from drawing geometry.
        var totalLimit=Math.Min(550m,Math.Min(r.MomentCapacityKipInches*96000m/(inches*inches),r.ShearCapacityPounds*24m/inches));
        var liveAt360=384m*ePsi*r.GrossInertiaIn4*12m/(shearFactor*5m*inches*inches*inches*360m);
        var liveLimit=Math.Min(totalLimit,liveAt360*360m/input.LiveDeflectionRatio);
        var moment=total*inches*inches/96000m;var shear=total*inches/24m;
        var deflection=shearFactor*5m*(loads.LivePlf/12m)*inches*inches*inches*inches/(384m*ePsi*r.GrossInertiaIn4);
        var pass=total<=totalLimit && loads.LivePlf<=liveLimit;
        static string N(decimal n)=>n.ToString("0.####",CultureInfo.InvariantCulture);
        const string assumption="Full entered SJI table span used conservatively for simple-span moment, shear and deflection; no four-inch design-length reduction.";
        var source=r.SourcePage+"; gross-inertia deflection with SJI 45th Edition errata p.12 (2022-02-07) 1.15 shear factor; conservative full-span uniform-load calculation";
        var capacity=new CatalogLoadRow(r.Designation,"KCS",span,ReferenceLengthBasis.Unspecified,totalLimit,Math.Min(totalLimit,liveAt360),source,0)
            {NominalDepth=r.NominalDepth,ApproximateWeightPlf=r.ApproximateWeightPlf};
        var reason=$"{(pass?"Passes KCS uniform-load screening only":"Exceeds KCS uniform-load screening limit")}: TL {N(total)}/{N(totalLimit)} lb/ft (550 lb/ft maximum), moment {N(moment)}/{N(r.MomentCapacityKipInches)} kip-in, shear {N(shear)}/{N(r.ShearCapacityPounds)} lb, LL {N(loads.LivePlf)}/{N(liveLimit)} lb/ft; approximate live deflection {N(deflection)}/{N(inches/input.LiveDeflectionRatio)} in at L/{N(input.LiveDeflectionRatio)}. "
            +(input.TotalIncludesSelfWeight?"Entered TL includes joist self-weight. ":$"Added {N(r.ApproximateWeightPlf)} lb/ft joist self-weight; entered TL must include accessories. ")
            +assumption+" "+source+". "+Scope;
        return new(new(pass?DesignationStatus.Valid:DesignationStatus.OutsideLimits,reason,version),span,capacity,total,liveLimit,
            Kcs:new(moment,r.MomentCapacityKipInches,shear,r.ShearCapacityPounds,r.GrossInertiaIn4,deflection,inches/input.LiveDeflectionRatio,shearFactor,assumption));
    }
    public static ImmutableArray<CatalogLoadRow> Candidates(JoistDefinition joist,EngineeringCatalog catalog,string series,Length? minimumDepth = null,Length? maximumDepth = null)
    {
        if (minimumDepth is { Inches: < 0 } || maximumDepth is { Inches: <= 0 } || minimumDepth?.Inches > maximumDepth?.Inches)
            throw new ArgumentException("Enter a valid nominal-depth range.");
        var request=SjiCandidateRequest.Parse(series);
        if(request.NominalDepth is {} depth)
        {
            if(minimumDepth is {} min && depth.Inches<min.Inches || maximumDepth is {} max && depth.Inches>max.Inches)return [];
            minimumDepth=maximumDepth=depth;
        }
        return catalog.Index.ByDesignation.Where(g=>g.First().Series==request.Series).Select(g=>g.Key)
            .Concat(request.Series=="KCS"?catalog.Index.ByKcsDesignation.Keys:[])
            .Select(name=>Evaluate(joist with {Designation=name},catalog)).Where(e=>e.Check.Status==DesignationStatus.Valid)
            .Select(e=>e.Capacity!).Where(r=>(minimumDepth is null || r.NominalDepth!.Value.Inches>=minimumDepth.Value.Inches)
                && (maximumDepth is null || r.NominalDepth!.Value.Inches<=maximumDepth.Value.Inches))
            .OrderBy(r=>r.ApproximateWeightPlf).ThenBy(r=>r.NominalDepth!.Value.Inches).ThenBy(r=>r.Designation,StringComparer.Ordinal).ToImmutableArray();
    }
}

public sealed record SjiStandardSeat(Length Depth,Length ClearBearingLength,Length MinimumBearingOnSteel,Length MinimumPlateWidth,string Source);
public static class SjiStandardEnds
{
    public static SjiStandardSeat For(JoistDefinition joist,EngineeringCatalog? catalog)
    {
        if (catalog is not { Calculation: CatalogCalculation.Sji2020Asd,DemonstrationOnly: false }) throw new ArgumentException("Standard seats require the SJI 2020 reference profile.");
        if (JoistGeometry.IsSpecial(joist)) throw new ArgumentException("Sloped or skewed joists need separate end-seat detailing.");
        var row=catalog.Index.ByDesignation[joist.Designation.Trim()].FirstOrDefault();
        var isKcs=catalog.Index.ByKcsDesignation.ContainsKey(joist.Designation.Trim());
        if(row is null && !isKcs) throw new ArgumentException("Standard seats require a designation present in the installed SJI reference data.");
        var series=isKcs?"K":row!.Series;
        var section=isKcs?1:int.Parse(row!.Designation[(row.Designation.IndexOf(row.Series,StringComparison.Ordinal)+row.Series.Length)..],CultureInfo.InvariantCulture);
        return new(new(series=="K" ? 2.5m : section<=17 ? 5m : 7.5m),new(series=="K" ? 4 : 6),
            new(series=="K" || section<=6 ? 2.5m : section<=17 ? 4 : 6),new(series=="K" || section<=6 ? 7 : section<=17 ? 9 : 14),
            "SJI 100-2020 Tables 5.4-1/2/3, pp.47-48; standard non-sloping ends only. Special reaction locations require separate seat design.");
    }
}
