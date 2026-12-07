using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace JoistDetailer.Core;

public sealed record JoistLoads(decimal TotalPlf, decimal LivePlf)
{
    public void Validate()
    { if (TotalPlf <= 0 || LivePlf < 0 || LivePlf > TotalPlf) throw new ArgumentException("Uniform service loads require TL > 0 and 0 ≤ LL ≤ TL, in lb/ft."); }
}
public enum CatalogCalculation { ExactRecordedRow, Sji2020Asd }
public sealed record CatalogLoadRow(string Designation,string Series,Length Span,ReferenceLengthBasis SpanBasis,
    decimal TotalCapacityPlf,decimal LiveCapacityPlf,string SourcePage,int SelectionOrder)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? ApproximateWeightPlf { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Length? NominalDepth { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Length? NextPublishedSpan { get; init; }
}
public sealed record SteelShape(string Designation,Length Depth,Length Width,string SourcePage);
public sealed record EngineeringCatalog(int SchemaVersion,string Id,string Edition,string Source,string ReviewedBy,
    DateOnly ReviewedOn,ImmutableArray<CatalogLoadRow> Rows,ImmutableArray<SteelShape> Shapes)
{
    public bool DemonstrationOnly { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public CatalogCalculation Calculation { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? SourceSha256 { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? RulesReference { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ImmutableArray<CatalogKcsRow>? KcsRows { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ImmutableArray<CatalogDlhRule>? DlhRules { get; init; }
    private static readonly ConditionalWeakTable<EngineeringCatalog, CatalogIndex> Indexes = new();
    internal CatalogIndex Index => Indexes.GetValue(this,c => new(c));
    public void Validate()
    {
        if (SchemaVersion is not (1 or 2 or 3)) throw new NotSupportedException("Unsupported reference catalog schema.");
        if (!Enum.IsDefined(Calculation) || SchemaVersion == 1 && Calculation != CatalogCalculation.ExactRecordedRow) throw new ArgumentException("Invalid catalog calculation profile.");
        if (Calculation == CatalogCalculation.Sji2020Asd && (string.IsNullOrWhiteSpace(RulesReference) || SourceSha256 is not { Length: 64 } || !SourceSha256.All(Uri.IsHexDigit)))
            throw new ArgumentException("SJI reference data requires a source hash and documented calculation rules.");
        foreach (var value in new[] { Id,Edition,Source,ReviewedBy }) ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (ReviewedOn == default) throw new ArgumentException("Reference data needs a review date.");
        if (Rows.IsDefault || Shapes.IsDefault) throw new ArgumentException("Catalog arrays must be initialized.");
        if (KcsRows is {IsDefault:true} || DlhRules is {IsDefault:true}) throw new ArgumentException("Extended reference arrays must be initialized.");
        if (Rows.Length + Shapes.Length + (KcsRows?.Length ?? 0) == 0) throw new ArgumentException("Catalog contains no reference rows.");
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in Rows)
        {
            ArgumentNullException.ThrowIfNull(row);
            foreach (var value in new[] { row.Designation,row.Series,row.SourcePage }) ArgumentException.ThrowIfNullOrWhiteSpace(value);
            if (row.Span.Inches <= 0 || row.TotalCapacityPlf <= 0 || row.LiveCapacityPlf < 0 || row.LiveCapacityPlf > row.TotalCapacityPlf
                || !Enum.IsDefined(row.SpanBasis) || Calculation == CatalogCalculation.ExactRecordedRow && row.SpanBasis == ReferenceLengthBasis.Unspecified || row.SelectionOrder < 0)
                throw new ArgumentException("Invalid load-table row or span basis.");
            if (Calculation == CatalogCalculation.Sji2020Asd && (row.Series is not ("K" or "LH" or "DLH") || row.Series == "DLH" && SchemaVersion < 3 || row.SpanBasis != ReferenceLengthBasis.Unspecified
                || row.ApproximateWeightPlf is not > 0 || row.NominalDepth is not { Inches: > 0 } || row.Span.Inches % 12 != 0))
                throw new ArgumentException("SJI ASD rows require K/LH/DLH series, published whole-foot spans, depth and approximate weight.");
            if (Calculation == CatalogCalculation.Sji2020Asd)
            {
                var designation=Regex.Match(row.Designation,"^([0-9]+)(K|LH|DLH)([0-9]+)$");
                if(!designation.Success || designation.Groups[2].Value!=row.Series
                    || decimal.Parse(designation.Groups[1].Value,CultureInfo.InvariantCulture)!=row.NominalDepth!.Value.Inches
                    || !int.TryParse(designation.Groups[3].Value,out var section) || section<(row.Series=="K"?1:2) || section>(row.Series=="K"?12:25)
                    || row.Series=="K" && (row.TotalCapacityPlf>550 || row.Span.Inches>720 || row.NominalDepth!.Value.Inches is <10 or >30)
                    || row.Series=="LH" && (row.Span.Inches>1152 || row.NominalDepth!.Value.Inches is <18 or >48)
                    || row.Series=="DLH" && (section<10 || row.Span.Inches>2880 || row.NominalDepth!.Value.Inches is <52 or >120 || row.Span.Inches>24*row.NominalDepth.Value.Inches))
                    throw new ArgumentException("Invalid standard K/LH/DLH ASD designation, depth or table range.");
            }
            if (row.NextPublishedSpan is { } next && (SchemaVersion < 3 || Calculation != CatalogCalculation.Sji2020Asd || row.Series != "DLH"
                || next.Inches <= row.Span.Inches || next.Inches-row.Span.Inches > 60 || next.Inches % 12 != 0))
                throw new ArgumentException("Invalid adjacent published DLH span metadata.");
            var key = row.Designation.Trim()+"|"+row.Span.Inches.ToString("G29",CultureInfo.InvariantCulture)+"|"+row.SpanBasis;
            if (!keys.Add(key)) throw new ArgumentException("Duplicate designation/span/basis in reference table.");
        }
        ValidateExtendedRows();
        keys.Clear();
        foreach (var shape in Shapes)
        {
            ArgumentNullException.ThrowIfNull(shape); ArgumentException.ThrowIfNullOrWhiteSpace(shape.Designation); ArgumentException.ThrowIfNullOrWhiteSpace(shape.SourcePage);
            if (shape.Depth.Inches <= 0 || shape.Width.Inches <= 0 || !keys.Add(shape.Designation.Trim())) throw new ArgumentException("Invalid or duplicated steel shape.");
        }
    }
    private void ValidateExtendedRows()
    {
        if ((KcsRows is not null || DlhRules is not null) && (SchemaVersion < 3 || Calculation != CatalogCalculation.Sji2020Asd))
            throw new ArgumentException("KCS/DLH rules require SJI catalog schema 3.");
        if (KcsRows is {IsDefault:true} || DlhRules is {IsDefault:true}) throw new ArgumentException("Extended reference arrays must be initialized.");
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var r in KcsRows ?? [])
        {
            ArgumentNullException.ThrowIfNull(r);ArgumentException.ThrowIfNullOrWhiteSpace(r.SourcePage);
            var m=Regex.Match(r.Designation,"^([0-9]+)KCS([1-5])$");
            if(!m.Success || decimal.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture)!=r.NominalDepth.Inches || r.NominalDepth.Inches is <10 or >30
                || r.NominalDepth.Inches%2!=0 || r.MomentCapacityKipInches<=0 || r.ShearCapacityPounds<=0 || r.ApproximateWeightPlf<=0 || r.GrossInertiaIn4<=0
                || r.BridgingSection is <1 or >12 || r.ErectionBridgeAfter is {Inches:<=0} || r.ErectionBridgeAfter?.Inches>720
                || !names.Add(r.Designation) || Rows.Any(x=>x.Designation.Equals(r.Designation,StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Invalid or duplicate KCS envelope row.");
        }
        names.Clear();
        foreach(var r in DlhRules ?? [])
        {
            ArgumentNullException.ThrowIfNull(r);ArgumentException.ThrowIfNullOrWhiteSpace(r.SourcePage);
            var anchor=Rows.SingleOrDefault(x=>x.Designation==r.Designation && x.Series=="DLH" && x.Span==r.FirstTableSpan);
            if(r.SafeLoadStartsAt.Inches<=120 || r.SafeLoadStartsAt.Inches>=r.FirstTableSpan.Inches || r.SafeLoadStartsAt.Inches%12!=0
                || r.MaximumLoadPlf<=0 || r.SafeLoadPounds<=0 || r.FirstTableLivePlf<=0 || anchor is null || anchor.LiveCapacityPlf!=r.FirstTableLivePlf
                || Rows.Any(x=>x.Designation==r.Designation && x.Span.Inches<r.FirstTableSpan.Inches) || !names.Add(r.Designation))
                throw new ArgumentException("Invalid or duplicate DLH short-span rule or missing anchor row.");
        }
    }
    public string Fingerprint() => Index.Fingerprint;
    public static EngineeringCatalog Load(string path)
    {
        var result = JsonSerializer.Deserialize<EngineeringCatalog>(File.ReadAllText(path)) ?? throw new FormatException("Empty catalog.");
        result.Validate(); return result;
    }
}
internal sealed class CatalogIndex
{
    internal string Fingerprint { get; }
    internal ILookup<string,CatalogLoadRow> ByDesignation { get; }
    internal IReadOnlyDictionary<string,CatalogKcsRow> ByKcsDesignation { get; }
    internal IReadOnlyDictionary<string,CatalogDlhRule> ByDlhDesignation { get; }
    internal CatalogIndex(EngineeringCatalog catalog)
    {
        Fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(catalog))));
        ByDesignation = catalog.Rows.ToLookup(r => r.Designation.Trim(),StringComparer.OrdinalIgnoreCase);
        ByKcsDesignation = (catalog.KcsRows ?? []).ToDictionary(r=>r.Designation.Trim(),StringComparer.OrdinalIgnoreCase);
        ByDlhDesignation = (catalog.DlhRules ?? []).ToDictionary(r=>r.Designation.Trim(),StringComparer.OrdinalIgnoreCase);
    }
}
public sealed record CatalogSelection(string CatalogId,string Edition,string SourcePage,DateTimeOffset RecordedAt,string Fingerprint);
public sealed record NonStandardAcceptance(string Reviewer,string Reason,DateTimeOffset RecordedAt,string Fingerprint);

/// <summary>Versioned uniform-load screening; unsupported structural conditions remain explicit.</summary>
public static class EngineeringChecks
{
    public static DesignationCheck Check(JoistDefinition joist,EngineeringCatalog? catalog)
    {
        if (catalog is null || catalog.Rows.Length == 0 && (catalog.KcsRows?.Length ?? 0) == 0) return new(DesignationStatus.ReferenceDataUnavailable,"No reviewed load-table rows are installed.",null);
        var version = catalog.Id+" / "+catalog.Edition;
        if (catalog.DemonstrationOnly) return new(DesignationStatus.Unsupported,"Demonstration data cannot validate an engineering designation.",version);
        if (catalog.Calculation == CatalogCalculation.Sji2020Asd) return SjiReferenceChecks.Evaluate(joist,catalog).Check;
        if (joist.Loads is null || joist.ReferenceBasis == ReferenceLengthBasis.Unspecified)
            return new(DesignationStatus.IncompleteInputs,"Enter TL/LL in lb/ft and the applicable span basis.",version);
        joist.Loads.Validate();
        if (JoistGeometry.IsSpecial(joist))
            return new(DesignationStatus.Unsupported,"Sloped/special conditions require an approved separate rule; no horizontal table result is assumed.",version);
        var rows = catalog.Index.ByDesignation[joist.Designation.Trim()].Where(r => r.SpanBasis == joist.ReferenceBasis).ToArray();
        if (rows.Length == 0) return new(DesignationStatus.Unsupported,"Designation/span basis is absent from the installed reference set.",version);
        var row = rows.SingleOrDefault(r => r.Span == joist.ReferenceLength);
        if (row is null)
        {
            var outside = joist.ReferenceLength.Inches < rows.Min(r => r.Span.Inches) || joist.ReferenceLength.Inches > rows.Max(r => r.Span.Inches);
            return new(outside ? DesignationStatus.OutsideLimits : DesignationStatus.Unsupported,
                outside ? "Span is outside the installed table's recorded range." : "No exact span row; interpolation is not configured.",version);
        }
        var pass = joist.Loads.TotalPlf <= row.TotalCapacityPlf && joist.Loads.LivePlf <= row.LiveCapacityPlf;
        return new(pass ? DesignationStatus.Valid : DesignationStatus.OutsideLimits,
            $"{(pass ? "Passes recorded uniform TL/LL criteria only" : "TL or LL exceeds recorded capacity")}; {row.SourcePage}. Capacity TL={row.TotalCapacityPlf} / LL={row.LiveCapacityPlf} lb/ft. Other design checks are outside this lookup.",version);
    }
    public static ImmutableArray<CatalogLoadRow> Candidates(JoistDefinition joist,EngineeringCatalog? catalog,string series)
    {
        if (catalog is null) return [];
        if (catalog.Calculation == CatalogCalculation.Sji2020Asd) return SjiReferenceChecks.Candidates(joist,catalog,series);
        return catalog.Rows.Where(r => string.Equals(r.Series,series,StringComparison.OrdinalIgnoreCase) && r.Span == joist.ReferenceLength
            && r.SpanBasis == joist.ReferenceBasis && Check(joist with { Designation = r.Designation },catalog).Status == DesignationStatus.Valid)
            .OrderBy(r => r.SelectionOrder).ThenBy(r => r.Designation,StringComparer.Ordinal).ToImmutableArray();
    }
    public static string Fingerprint(JoistInstance joist,EngineeringCatalog? catalog) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        PieceIdentity.Signature(joist)+"|"+(catalog?.Fingerprint() ?? "missing"))));
    public static bool IsCurrentSelection(JoistInstance joist,EngineeringCatalog? catalog) => joist.ReferenceSelection is { } s && s.Fingerprint == Fingerprint(joist,catalog);
    public static bool IsCurrentAcceptance(JoistInstance joist,EngineeringCatalog? catalog) => joist.NonStandardAcceptance is { } a && a.Fingerprint == Fingerprint(joist,catalog);
}
