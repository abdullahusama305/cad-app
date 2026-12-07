using System.Collections.Immutable;
using System.Globalization;

namespace JoistDetailer.Core;

/// <summary>SJI 2020 ASD KCS envelope; pounds, kip-inches, inches and gross inches^4 are deliberately distinct.</summary>
public sealed record CatalogKcsRow(string Designation,Length NominalDepth,decimal MomentCapacityKipInches,
    decimal ShearCapacityPounds,decimal ApproximateWeightPlf,decimal GrossInertiaIn4,
    Length? ErectionBridgeAfter,int BridgingSection,string SourcePage);

/// <summary>Published DLH MAX LOAD / SAFE LOAD columns and the anchor for the page-156 short-span deflection rule.</summary>
public sealed record CatalogDlhRule(string Designation,Length SafeLoadStartsAt,decimal MaximumLoadPlf,
    decimal SafeLoadPounds,Length FirstTableSpan,decimal FirstTableLivePlf,string SourcePage);

public static class SjiExtendedReferenceData
{
    private static readonly Lazy<EngineeringCatalog> Data=new(Read);
    public static EngineeringCatalog Catalog => Data.Value;
    private static IEnumerable<string[]> Csv(string name)
    {
        using var stream=typeof(SjiExtendedReferenceData).Assembly.GetManifestResourceStream("JoistDetailer.Core.ReferenceData."+name)
            ?? throw new InvalidOperationException("Bundled SJI extended reference data is missing.");
        using var reader=new StreamReader(stream);reader.ReadLine();
        while(reader.ReadLine() is { } line) yield return line.Split(',');
    }
    private static decimal D(string v)=>decimal.Parse(v,CultureInfo.InvariantCulture);
    private static EngineeringCatalog Read()
    {
        var original=BuiltInReferenceCatalog.Sji2020Asd;var rows=original.Rows.ToBuilder();
        foreach(var c in Csv("sji-2020-dlh-asd.csv"))
            rows.Add(new(c[0],"DLH",new(D(c[2])),ReferenceLengthBasis.Unspecified,D(c[3]),D(c[4]),"SJI 2020 ASD p."+c[6],rows.Count)
            {ApproximateWeightPlf=D(c[5]),NominalDepth=new(D(c[0][..c[0].IndexOf("DLH",StringComparison.Ordinal)])),NextPublishedSpan=c[7].Length==0?null:new Length(D(c[7]))});
        var kcs=Csv("sji-2020-kcs-asd.csv").Select(c=>new CatalogKcsRow(c[0],new(D(c[1])),D(c[2]),D(c[3]),D(c[4]),D(c[5]),
            c[6].Length==0?null:new Length(D(c[6])),int.Parse(c[7],CultureInfo.InvariantCulture),"SJI 2020 ASD p."+c[8])).ToImmutableArray();
        var dlh=Csv("sji-2020-dlh-short-spans.csv").Select(c=>new CatalogDlhRule(c[0],new(D(c[1])),D(c[2]),D(c[3]),new(D(c[4])),D(c[5]),"SJI 2020 ASD p."+c[6]+"; short-span rules p.156")).ToImmutableArray();
        var result=original with {SchemaVersion=3,Id="SJI-2020-ASD-K-KCS-LH-DLH",ReviewedOn=new(2026,11,2),Rows=rows.ToImmutable(),KcsRows=kcs,DlhRules=dlh,
            RulesReference="SJI 2020 ASD pp.70/82-83/134/156-158; SJI 100-2020 Figure 5.2-1, Tables 5.4-1/2/3; SJI 45th Edition errata (2022-02-07) p.12. Horizontal uniform service loads only. KCS: published moment/shear/gross inertia, 550 lb/ft cap, 15% shear-deflection increase, conservative full table span. DLH: adjacent published-span interpolation and stated short-span rules. No extrapolation above the final table span. Source conflicts excluded; see docs/50-sji-series-reference-checks.md."};
        result.Validate();return result;
    }
}
