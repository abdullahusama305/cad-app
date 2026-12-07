using System.Globalization;
using System.Text.RegularExpressions;

namespace JoistDetailer.Core;

/// <summary>A selection query, never a persisted or invented catalog designation.</summary>
public sealed record SjiCandidateRequest(string Series,Length? NominalDepth)
{
    public static bool TryParse(string? text,out SjiCandidateRequest? request)
    {
        request=null;
        var m=Regex.Match(text?.Trim()??"","^(?<depth>[0-9]+(?:\\.[0-9]+)?)?(?<series>KCS|DLH|LH|K)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        if(!m.Success)return false;
        Length? depth=null;
        if(m.Groups["depth"].Success)
        {
            if(!decimal.TryParse(m.Groups["depth"].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var value) || value<=0)return false;
            depth=new(value);
        }
        request=new(m.Groups["series"].Value.ToUpperInvariant(),depth);return true;
    }
    public static SjiCandidateRequest Parse(string text)=>TryParse(text,out var result)?result!:
        throw new ArgumentException("Enter a joist family (K, KCS, LH, DLH) or nominal depth plus family, such as 24K, 24LH or 52DLH. A request is not a complete designation.");
    public string NoCandidateReason(JoistDefinition joist,EngineeringCatalog catalog)
    {
        if(joist.Loads is null || joist.TableInputs is null)return "Enter uniform service TL/LL and confirm the SJI span, self-weight and deflection inputs before finding candidates.";
        if(JoistGeometry.IsSpecial(joist))return "The installed candidate profile screens horizontal uniform-load members only; special geometry requires separate review.";
        var depths=catalog.Rows.Where(r=>r.Series==Series).Select(r=>r.NominalDepth?.Inches)
            .Concat(Series=="KCS"?(catalog.KcsRows??[]).Select(r=>(decimal?)r.NominalDepth.Inches):[]).Where(d=>d is not null).Distinct().Order().ToArray();
        if(depths.Length==0)return $"No {Series} capacity records are installed. Select the extended SJI catalog when applicable.";
        if(NominalDepth is {} d && !depths.Contains(d.Inches))
            return $"No published {Series} designation at nominal depth {d.Inches.ToString("G29",CultureInfo.InvariantCulture)} in exists in the installed catalog. Available depths: {string.Join(", ",depths.Select(x=>x!.Value.ToString("G29",CultureInfo.InvariantCulture)))} in. No designation has been substituted.";
        return "No published candidate passes the current span, service loads, deflection criterion and depth limits. No designation has been substituted.";
    }
}
