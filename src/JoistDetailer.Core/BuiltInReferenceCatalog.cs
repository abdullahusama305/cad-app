using System.Collections.Immutable;
using System.Globalization;

namespace JoistDetailer.Core;
public static class BuiltInReferenceCatalog
{
    private static readonly Lazy<EngineeringCatalog> Sji = new(Read);
    public static EngineeringCatalog Sji2020Asd => Sji.Value;
    public static EngineeringCatalog Sji2020ExtendedAsd => SjiExtendedReferenceData.Catalog;
    private static EngineeringCatalog Read()
    {
        using var stream = typeof(BuiltInReferenceCatalog).Assembly.GetManifestResourceStream("JoistDetailer.Core.ReferenceData.sji-2020-asd.csv")
            ?? throw new InvalidOperationException("Bundled SJI reference data is missing.");
        using var reader = new StreamReader(stream); reader.ReadLine(); var rows = ImmutableArray.CreateBuilder<CatalogLoadRow>();
        while (reader.ReadLine() is { } line)
        {
            var c=line.Split(','); decimal D(int i)=>decimal.Parse(c[i],CultureInfo.InvariantCulture);
            rows.Add(new(c[0],c[1],new(D(2)),ReferenceLengthBasis.Unspecified,D(3),D(4),"SJI 2020 ASD p."+c[6],rows.Count)
            { ApproximateWeightPlf = D(5),NominalDepth = new(decimal.Parse(c[0][..c[0].IndexOf(c[1],StringComparison.Ordinal)],CultureInfo.InvariantCulture)) });
        }
        var result = new EngineeringCatalog(2,"SJI-2020-ASD-K-LH","45th Edition / SJI 100-2020 ASD",
            "Steel Joist Institute: https://cscsteelusa.com/wp-content/uploads/2022/11/SJI-45-Edition-120221-akbmaj.pdf",
            "Software extraction checked against companion tables; not engineer approval",new(2026,10,26),rows.ToImmutable(),[])
        { Calculation = CatalogCalculation.Sji2020Asd,SourceSha256 = "c5afdfb9b83b0f43941be6f3d97eaaa98efe37643e729c0b4bca9a5d72c78029",
            RulesReference = "SJI 2020 ASD pp.70/134: uniform loads including self-weight, red L/360 values, adjacent-span interpolation; specification Figure 5.2-1 and Tables 5.4-1/2/3. Horizontal K/LH screening only; no extrapolation. Source discrepancies are excluded." };
        result.Validate(); return result;
    }
}
