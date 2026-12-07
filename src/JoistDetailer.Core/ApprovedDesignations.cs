using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace JoistDetailer.Core;

public enum ReferenceVerificationStatus { Verified, Unverified, NotFound, SourceUnavailable, EngineeringReviewRequired }
public sealed record PublishedMemberRecord(string Id,string Designation,string Category,string Series,decimal? NominalDepthInches,
    string Source,string Edition,string SourceRecord,string SourceSha256,DateOnly CheckedOn)
{
    public ImmutableArray<PublishedProperty> Properties {get;init;}=[];
}
public sealed record PublishedProperty(string Name,decimal Value,string Unit,string Origin,string SourceRecord);
public sealed record DesignationEvidence(string Designation,string Category,ReferenceVerificationStatus Status,string? RecordId,
    string Source,string Edition,string SourceRecord,string SourceSha256,DateTimeOffset CheckedAt,bool RetainedUnverified,string Reason);
public sealed record DesignationLookup(ReferenceVerificationStatus Status,string Message,PublishedMemberRecord? Record);
public static class ApprovedDesignations
{
    public const string NoMatch="NO VERIFIED DESIGNATION FOUND. The requested member could not be matched to the approved reference library. Please verify the member category, designation, span, loading, and applicable reference.";
    public const string Suitability="ENGINEERING REVIEW REQUIRED — catalog existence does not establish suitability for the project span, loads, support or connection conditions.";
    private static readonly Lazy<ImmutableArray<PublishedMemberRecord>> Library=new(()=>
    {
        using var stream=typeof(ApprovedDesignations).Assembly.GetManifestResourceStream("JoistDetailer.Core.ReferenceData.approved-designations.json") ?? throw new InvalidOperationException("Approved reference library is unavailable.");
        return JsonSerializer.Deserialize<ImmutableArray<PublishedMemberRecord>>(stream);
    });
    public static ImmutableArray<PublishedMemberRecord> Records=>Library.Value;
    private static readonly Lazy<ImmutableDictionary<string,PublishedMemberRecord>> ById=new(()=>Records.ToImmutableDictionary(r=>r.Id));
    private static readonly Lazy<ILookup<string,PublishedMemberRecord>> ByName=new(()=>Records.ToLookup(r=>r.Designation,StringComparer.OrdinalIgnoreCase));
    public static string JoistCategory(string value)
    {
        var m=Regex.Match(value.Trim(),@"^\d+(KCS|DLH|LH|K)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);return m.Success?m.Groups[1].Value.ToUpperInvariant():"JOIST";
    }
    public static bool SameName(string? first,string? second)=>string.Equals(first?.Trim(),second?.Trim(),StringComparison.OrdinalIgnoreCase);
    /// <summary>Input comparison is case-insensitive; display keeps exact published spelling when available.
    /// No suffix, thickness, load, fraction or numeric value is added or discarded.</summary>
    public static string Normalize(string designation,string? category=null)
    {
        var value=designation.Trim();
        var record=ByName.Value[value].FirstOrDefault(r=>category is null||CategoryMatches(r,category));
        if(record is not null)return record.Designation;
        if(Regex.IsMatch(value,@"^\d+(?:\.\d+)?(?:KCS|DLH|LH|K|G)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))return value.ToUpperInvariant();
        var steel=Regex.Match(value,@"^(HSS|PIPE|MC|HP|WT|MT|ST|W|S|C|L)(?=\d)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        if(steel.Success)value=steel.Value.ToUpperInvariant()+value[steel.Length..];
        return steel.Success?Regex.Replace(value,@"(?<=\d)[xX](?=\d)","x"):value;
    }
    public static string SupportCategory(SupportElement s)=>s.Kind==SupportKind.JoistGirder?"GIRDER":"STEEL";
    private static bool CategoryMatches(PublishedMemberRecord r,string category)=>category=="STEEL" ? r.Source.Contains("aisc.org",StringComparison.Ordinal):r.Category==category;
    public static DesignationLookup Lookup(string designation,string category)
    {
        if(string.IsNullOrWhiteSpace(designation))return new(ReferenceVerificationStatus.Unverified,"Designation is unassigned.",null);
        ImmutableArray<PublishedMemberRecord> records;
        try {records=Records;}catch(Exception e)when(e is InvalidOperationException or JsonException){return new(ReferenceVerificationStatus.SourceUnavailable,NoMatch+" The bundled source could not be read.",null);}
        var record=records.FirstOrDefault(r=>CategoryMatches(r,category) && SameName(r.Designation,designation));
        if(record is not null)return new(ReferenceVerificationStatus.Verified,"VERIFIED — exact designation exists in the cited reference. "+Suitability,record);
        if(category=="GIRDER" || Regex.IsMatch(designation.Trim(),@"^\d+(K|LH|DLH)(SP|\d+(?:\.\d+)?/\d+(?:\.\d+)?)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
            return new(ReferenceVerificationStatus.EngineeringReviewRequired,NoMatch+" This may be a project-specific load designation; syntax alone is not verification. Obtain the specified manufacturer design.",null);
        return new(records.Any(r=>CategoryMatches(r,category))?ReferenceVerificationStatus.NotFound:ReferenceVerificationStatus.SourceUnavailable,
            NoMatch+" Search scope: the bundled snapshots of the two approved references only; absence does not establish universal nonexistence.",null);
    }
    public static DesignationEvidence Verify(string designation,string category)
    {
        var found=Lookup(designation,category);var r=found.Record ?? throw new ArgumentException(found.Message);
        return Verify(r,category);
    }
    public static DesignationEvidence Verify(PublishedMemberRecord record,string category)
    {
        if(!Records.Contains(record) || !CategoryMatches(record,category))throw new ArgumentException("Choose a current source record in the member's category.");
        return new(record.Designation,category,ReferenceVerificationStatus.Verified,record.Id,record.Source,record.Edition,record.SourceRecord,record.SourceSha256,DateTimeOffset.UtcNow,false,"");
    }
    public static PublishedMemberRecord? CurrentRecord(SupportElement support)=>
        support.DesignationEvidence?.Status==ReferenceVerificationStatus.Verified && Current(support.DesignationEvidence,support.Section??"",SupportCategory(support)) && support.DesignationEvidence?.RecordId is {} id
            ? ById.Value.GetValueOrDefault(id) : null;
    public static Length? PublishedSectionWidth(SupportElement support)
    {
        var properties=CurrentRecord(support)?.Properties ?? [];
        foreach(var name in new[]{"Flange width (detailing)","Outside width","Outside diameter","Leg width (detailing)"})
            if(properties.FirstOrDefault(p=>p.Name==name && p.Unit=="in") is { Value: > 0 } p)return new Length(p.Value);
        return null;
    }
    public static DesignationEvidence Retain(string designation,string category,string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return new(Normalize(designation,category),category,ReferenceVerificationStatus.Unverified,null,"","","","",DateTimeOffset.UtcNow,true,reason.Trim());
    }
    public static bool Current(DesignationEvidence? evidence,string designation,string category)=>evidence is not null && SameName(evidence.Designation,designation) && evidence.Category==category && evidence.CheckedAt!=default &&
        (evidence.Status==ReferenceVerificationStatus.Verified && evidence.RecordId is {} id && ById.Value.TryGetValue(id,out var r) && SameName(r.Designation,designation) && CategoryMatches(r,category) && r.Source==evidence.Source && r.Edition==evidence.Edition && r.SourceRecord==evidence.SourceRecord && r.SourceSha256==evidence.SourceSha256
         || evidence.Status==ReferenceVerificationStatus.Unverified && evidence.RetainedUnverified && !string.IsNullOrWhiteSpace(evidence.Reason));
    public static string Status(DesignationEvidence? evidence,string designation,string category)=>Current(evidence,designation,category) && evidence!.Status==ReferenceVerificationStatus.Verified ? "VERIFIED" : "UNVERIFIED";
    public static string JoistStatus(JoistDefinition d)=>Status(d.DesignationEvidence,d.Designation,JoistCategory(d.Designation));
    public static string SupportStatus(SupportElement s)=>Status(s.DesignationEvidence,s.Section??"",SupportCategory(s));
    public static DesignationEvidence CheckAssignment(string name,string category,DesignationEvidence? evidence)
    {
        if(Current(evidence,name,category))return evidence! with {Designation=Normalize(name,category)};
        if(evidence?.RecordId is {} id && ById.Value.TryGetValue(id,out var selected) && SameName(selected.Designation,name) && CategoryMatches(selected,category))return Verify(selected,category);
        var found=Lookup(name,category);
        return found.Status==ReferenceVerificationStatus.Verified?Verify(name,category):throw new ArgumentException(found.Message+" Explicitly retain as unverified in the member editor, or choose a verified designation.");
    }
    public static ProjectSnapshot CheckChanges(ProjectSnapshot before,ProjectSnapshot next)
    {
        var joists=next.Joists.Select(j=>
        {
            var old=before.Joists.FirstOrDefault(o=>o.Id==j.Id);
            if(old?.Definition.Designation==j.Definition.Designation)return j;
            // Legacy snapshots may use different case in their signed piece identity. Preserve that
            // spelling for an equivalent edit; labels normalize separately, so case alone never re-marks.
            var d=j.Definition;var name=SameName(old?.Definition.Designation,d.Designation)?old!.Definition.Designation:Normalize(d.Designation,JoistCategory(d.Designation));
            var evidence=d.DesignationEvidence??(SameName(old?.Definition.Designation,d.Designation)?old?.Definition.DesignationEvidence:null);
            return j with {Definition=d with {Designation=name,DesignationEvidence=CheckAssignment(name,JoistCategory(name),evidence)}};
        }).ToImmutableArray();
        var supports=next.Supports.Select(s=>
        {
            if(string.IsNullOrWhiteSpace(s.Section) || s.Kind==SupportKind.ConcreteWall)return s;
            var old=before.Supports.FirstOrDefault(o=>o.Id==s.Id);
            if(old?.Section==s.Section && old.Kind==s.Kind)return s;
            var name=SameName(old?.Section,s.Section)?old!.Section!:Normalize(s.Section,SupportCategory(s));var evidence=s.DesignationEvidence??(SameName(old?.Section,s.Section)?old?.DesignationEvidence:null);
            return s with {Section=name,DesignationEvidence=CheckAssignment(name,SupportCategory(s),evidence)};
        }).ToImmutableArray();
        return next with {Joists=joists,Supports=supports};
    }
    public static IEnumerable<string> Warnings(ProjectSnapshot p,string? plan=null)
    {
        foreach(var j in p.Joists.Where(j=>plan is null || j.PlanId==plan))if(JoistStatus(j.Definition)!="VERIFIED")yield return j.PieceMark+": UNVERIFIED designation "+j.Definition.Designation;
        foreach(var s in p.Supports.Where(s=>(plan is null || s.PlanId==plan) && s.Kind!=SupportKind.ConcreteWall))if(SupportStatus(s)!="VERIFIED")yield return s.Name+": UNVERIFIED designation "+(s.Section??"(unassigned)");
    }
}
