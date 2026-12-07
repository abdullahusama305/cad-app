using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace JoistDetailer.Core;

public enum SeatDepthRule { SpecialReaction2020, KSlopedStandard2020 }
public sealed record SeatDepthRequest(SeatDepthRule Rule,Length? ReactionPosition,bool ConfirmStandardNoExtension);
public sealed record SeatDepthReference(SeatDepthRule Rule,Length? ReactionPosition,bool ConfirmStandardNoExtension,
    Length Depth,string Source,string Fingerprint);
public static class SeatDepthReferences
{
    public const string SpecialSource="SJI 45th Edition / SJI 100-2020 Table 5.4-3, printed p.48, PDF p.54; https://cscsteelusa.com/wp-content/uploads/2022/11/SJI-45-Edition-120221-akbmaj.pdf; SHA256 c5afdfb9b83b0f43941be6f3d97eaaa98efe37643e729c0b4bca9a5d72c78029; verified 2026-10-26";
    public const string SlopeSource="SJI 45th Edition / SJI COSP-2020 Table 2.2-2 note 2, printed p.181, PDF p.187; https://cscsteelusa.com/wp-content/uploads/2022/11/SJI-45-Edition-120221-akbmaj.pdf; SHA256 c5afdfb9b83b0f43941be6f3d97eaaa98efe37643e729c0b4bca9a5d72c78029; verified 2026-10-26";
    public static SeatDepthReference Evaluate(JoistDefinition d,bool left,SeatDepthRequest request,EngineeringCatalog? catalog)
    {
        if(!Enum.IsDefined(request.Rule)) throw new ArgumentException("Choose a known seat-depth reference rule.");
        if(catalog is not {Calculation:CatalogCalculation.Sji2020Asd,DemonstrationOnly:false} || !catalog.Index.ByDesignation.Contains(d.Designation.Trim()))
            throw new ArgumentException("Install the published SJI 2020 catalog and select a supported K/LH designation.");
        if(d.SlopeGeometry is not {} geometry) throw new ArgumentException("Enter numeric bearing rise first (0 inches for a confirmed level member).");
        if(!string.IsNullOrWhiteSpace(d.Slope) && d.Slope.Trim()!="0") throw new ArgumentException("Resolve the descriptive slope note before using a numeric seat-depth reference.");
        if(d.EndSkew?.LeftRatio is not (null or 0) || d.EndSkew?.RightRatio is not (null or 0)) throw new ArgumentException("Skewed seat conditions need a supplied detail; this reference does not combine skew with reaction or slope rules.");
        var row=catalog.Index.ByDesignation[d.Designation.Trim()].First();
        var section=int.Parse(row.Designation[(row.Designation.IndexOf(row.Series,StringComparison.Ordinal)+row.Series.Length)..],CultureInfo.InvariantCulture);
        var baseline=row.Series=="K"?2.5m:section<=17?5m:7.5m;
        var rise=geometry.Rise.Inches; var high=left?rise<0:rise>0; decimal depth; string source;
        if(request.Rule==SeatDepthRule.SpecialReaction2020)
        {
            if(request.ReactionPosition is not {Inches:>=0} rp) throw new ArgumentException("Enter nonnegative RP measured from the support face/leading edge to the specified reaction location.");
            if(high) throw new ArgumentException("The special-reaction equation excludes the high end of a sloped joist. Obtain a combined manufacturer detail.");
            depth=row.Series=="K"?.6m*(rp.Inches+2.5m):.6m*(rp.Inches+4m)+(section<=17?0:2.5m);
            // Keep the standard minimum when the special-reaction expression is smaller.
            depth=Math.Max(baseline,depth); source=SpecialSource;
        }
        else
        {
            if(row.Series!="K" || !request.ConfirmStandardNoExtension || d.Left.TopExtension!=Length.Zero || d.Right.TopExtension!=Length.Zero)
                throw new ArgumentException("This preview covers K-Series standard four-inch, nonextended end conditions only. Confirm the condition and use zero recorded extensions.");
            var rate=decimal.Abs(rise)/d.ReferenceLength.Inches;
            if(rate<.375m/12 || rate>6m/12) throw new ArgumentException("The implemented K sloped-seat reference covers 3/8 through 6 inches per foot.");
            depth=high?decimal.Ceiling((.5m+2.5m*JoistGeometry.Sqrt(1+rate*rate)+4m*rate)*2)/2:2.5m;
            source=SlopeSource;
            if(request.ReactionPosition is not null) throw new ArgumentException("A reaction offset cannot be combined with the standard K sloped-seat rule.");
        }
        return new(request.Rule,request.ReactionPosition,request.ConfirmStandardNoExtension,new(JoistGeometry.Round(depth)),source,Fingerprint(d,left,request));
    }
    private static string Fingerprint(JoistDefinition d,bool left,SeatDepthRequest r)
    {
        string? L(Length? n)=>n?.Inches.ToString("G29",CultureInfo.InvariantCulture);
        var text=JsonSerializer.Serialize(new {d.Designation,Reference=L(d.ReferenceLength),Rise=L(d.SlopeGeometry?.Rise),d.Slope,
            SkewLeft=d.EndSkew?.LeftRatio?.ToString("G29",CultureInfo.InvariantCulture),SkewRight=d.EndSkew?.RightRatio?.ToString("G29",CultureInfo.InvariantCulture),
            LeftExtension=L(d.Left.TopExtension),RightExtension=L(d.Right.TopExtension),left,r.Rule,RP=L(r.ReactionPosition),r.ConfirmStandardNoExtension});
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
    public static bool IsCurrent(JoistDefinition d,bool left)
    {
        var end=left?d.Left:d.Right;
        return end.DepthReference is {} r && r.Source==(r.Rule==SeatDepthRule.SpecialReaction2020?SpecialSource:SlopeSource) && end.BearingDepth==r.Depth && r.Fingerprint==Fingerprint(d,left,new(r.Rule,r.ReactionPosition,r.ConfirmStandardNoExtension));
    }
    public static string Status(JoistDefinition d,bool left) => (left?d.Left:d.Right).DepthReference is null?"Entered / unspecified depth":
        IsCurrent(d,left)?"Published reference depth — current inputs":"STALE depth reference — review changed inputs";
    public static string Summary(JoistDefinition d)=>"Start: "+Status(d,true)+"\nEnd: "+Status(d,false);
    public static void Validate(SeatDepthReference? r)
    {
        if(r is null) return;
        if(!Enum.IsDefined(r.Rule) || r.Depth.Inches<=0 || r.ReactionPosition is {Inches:<0} || string.IsNullOrWhiteSpace(r.Source)
            || r.Fingerprint is null || r.Fingerprint.Length!=64 || !r.Fingerprint.All(Uri.IsHexDigit)) throw new ArgumentException("Invalid seat-depth reference provenance.");
    }
}
