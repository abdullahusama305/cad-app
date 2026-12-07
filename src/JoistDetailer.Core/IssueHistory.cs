using System.Collections.Immutable;
using System.Text.Json;

namespace JoistDetailer.Core;

public sealed record IssuedPiece(Guid Id,string Plan,string Sequence,string Mark,string Signature,JoistDefinition Definition,bool IsTieJoist)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? BridgingFingerprint {get;init;}
}
public sealed record DrawingIssue(Guid Id,string Revision,string Reviewer,string Purpose,DateTimeOffset RecordedAt,ImmutableArray<IssuedPiece> Pieces)
{
    public string SnapshotJson { get; init; } = "";
}
public sealed record IssueDifference(Guid Id,string Change,string BeforeMark,string AfterMark,string Plan)
{ public string ObjectType { get; init; } = "Joist"; }
public static class IssueHistory
{
    public static DrawingIssue Record(ProjectSnapshot project,string revision,string reviewer,string purpose)
    {
        foreach (var v in new[] { revision,reviewer,purpose }) ArgumentException.ThrowIfNullOrWhiteSpace(v);
        if (project.Issues.Any(i => string.Equals(i.Revision,revision.Trim(),StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("Revision label already exists.");
        _ = BomProjection.Build(project);
        GirderDetailing.EnsureReady(project);
        if (project.Joists.IsEmpty && !project.Supports.Any(s=>s.GirderDetail is not null)) throw new InvalidOperationException("An issue requires at least one joist or detailed girder.");
        return new(Guid.NewGuid(),revision.Trim(),reviewer.Trim(),purpose.Trim(),DateTimeOffset.UtcNow,
            project.Joists.Select(j => new IssuedPiece(j.Id,j.PlanId,j.SequenceId,j.PieceMark,PieceIdentity.Signature(j,project),j.Definition,j.IsTieJoist) {BridgingFingerprint=BridgingPieceIdentity.Fingerprint(project,j.Id)}).ToImmutableArray())
            { SnapshotJson = ProjectStorage.Serialize(project with { Issues = [] }) };
    }
    public static ImmutableArray<IssueDifference> Compare(ProjectSnapshot project,DrawingIssue issue)
    {
        var source = ReadSnapshot(issue);
        var old = issue.Pieces.ToDictionary(p => p.Id); var result = ImmutableArray.CreateBuilder<IssueDifference>();
        foreach (var j in project.Joists)
        {
            if (!old.Remove(j.Id,out var p)) result.Add(new(j.Id,"Added","",j.PieceMark,j.PlanId));
            else if (p.Signature != PieceIdentity.Signature(j,project) || p.Mark != j.PieceMark || p.Plan != j.PlanId || p.Sequence != j.SequenceId || Moved(j,project,source))
                result.Add(new(j.Id,"Changed",p.Mark,j.PieceMark,j.PlanId));
        }
        foreach (var p in old.Values) result.Add(new(p.Id,"Removed",p.Mark,"",p.Plan));
        void Other<T>(string kind,IEnumerable<T> before,IEnumerable<T> after,Func<T,Guid> id,Func<T,string> name,Func<T,string> plan)
        {
            var previous = before.ToDictionary(id);
            foreach (var value in after)
            {
                if (!previous.Remove(id(value),out var prior)) result.Add(new(id(value),"Added","",name(value),plan(value)) { ObjectType = kind });
                else if (JsonSerializer.Serialize(prior) != JsonSerializer.Serialize(value)) result.Add(new(id(value),"Changed",name(prior),name(value),plan(value)) { ObjectType = kind });
            }
            foreach (var value in previous.Values) result.Add(new(id(value),"Removed",name(value),"",plan(value)) { ObjectType = kind });
        }
        Other("Plan",source.Plans,project.Plans,p=>p.Id,p=>p.Name,p=>p.Name);
        Other("Support",source.Supports,project.Supports,s => s.Id,s => s.Name,s => s.PlanId);
        Other("Annotation",source.Annotations,project.Annotations,a => a.Id,a => a.Text,a => a.Plan);
        Other("Reference system",source.ReferenceSystems,project.ReferenceSystems,s => s.Id,s => s.Name,_ => "");
        Other("Construction line",source.ConstructionLines,project.ConstructionLines,l=>l.Id,l=>l.Name,l=>l.PlanId);
        Metadata("Drawing layer visibility",source.HiddenDrawingLayers,project.HiddenDrawingLayers);
        Other("Grid dimension",source.GridDimensions,project.GridDimensions,d => d.Id,d => d.Id.ToString(),_ => "");
        Other("Note revision",source.NoteLibrary,project.NoteLibrary,n => n.Id,n => n.Code+" / "+n.Revision,_ => "");
        Other("End template",source.EndDetailLibrary,project.EndDetailLibrary,t => t.Id,t => t.Name+" / "+t.Revision,_ => "");
        void Metadata(string name,object? before,object? after)
        { if (JsonSerializer.Serialize(before) != JsonSerializer.Serialize(after)) result.Add(new(Guid.Empty,"Changed",name,name,"") { ObjectType = name }); }
        Metadata("Project information",new { source.ProjectName,source.Information },new { project.ProjectName,project.Information });
        Metadata("CAD settings",source.Settings,project.Settings);
        Metadata("Reference catalog",source.Catalog,project.Catalog);
        return result.ToImmutable();
    }
    private static bool Moved(JoistInstance current,ProjectSnapshot project,ProjectSnapshot old)
    {
        var previous = old.Joists.Single(j => j.Id == current.Id);
        if (previous.DesignMark!=current.DesignMark || previous.BeamSlopeLink!=current.BeamSlopeLink || previous.Label != current.Label || previous.FollowLeftTemplate != current.FollowLeftTemplate || previous.FollowRightTemplate != current.FollowRightTemplate || previous.LabelOffset != current.LabelOffset || previous.NonStandardAcceptance != current.NonStandardAcceptance || previous.ReferenceSelection != current.ReferenceSelection) return true;
        if ((previous.Placement is null) != (current.Placement is null)) return true;
        return previous.Placement is not null && PlacementOperations.Resolve(previous.Placement,old.Supports,previous.PlanId)
            != PlacementOperations.Resolve(current.Placement!,project.Supports,current.PlanId);
    }
    public static ProjectSnapshot ReadSnapshot(DrawingIssue issue)
    {
        var source = JsonSerializer.Deserialize<ProjectSnapshot>(issue.SnapshotJson) ?? throw new ArgumentException("Missing archived drawing.");
        if (!source.Issues.IsEmpty) throw new ArgumentException("Archived drawings cannot contain nested issue history.");
        source.Validate(); return source;
    }
    public static bool Conflicts(ProjectSnapshot project,string mark,string signature) => project.Issues.SelectMany(i => i.Pieces)
        .Any(p => string.Equals(p.Mark,mark,StringComparison.OrdinalIgnoreCase) && p.Signature != signature);
    internal static void Validate(ImmutableArray<DrawingIssue> issues)
    {
        if (issues.IsDefault) throw new ArgumentException("Issue history must be initialized.");
        var ids = new HashSet<Guid>(); var revisions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var issuedMarks = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach (var i in issues)
        {
            ArgumentNullException.ThrowIfNull(i);
            foreach (var value in new[] { i.Revision,i.Reviewer,i.Purpose }) ArgumentException.ThrowIfNullOrWhiteSpace(value);
            if (i.Id == Guid.Empty || !ids.Add(i.Id) || !revisions.Add(i.Revision.Trim()) || i.Pieces.IsDefault || i.RecordedAt == default)
                throw new ArgumentException("Invalid issue history.");
            var archived = ReadSnapshot(i);
            if(i.Pieces.IsEmpty && !archived.Supports.Any(s=>s.GirderDetail is not null)) throw new ArgumentException("An issue must contain joists or detailed girders.");
            foreach(var girder in archived.Supports.Where(s=>s.GirderDetail is not null))
            {
                if(girder.GirderMark is not {} mark || mark.Signature!=GirderDetailing.Signature(girder)) throw new ArgumentException("Archived girder mark is missing or stale.");
                if(issuedMarks.TryGetValue(mark.PieceMark,out var prior) && prior!=mark.Signature) throw new ArgumentException("An issued girder mark cannot describe different properties across issues.");
                issuedMarks[mark.PieceMark]=mark.Signature;
            }
            if (archived.Joists.Length != i.Pieces.Length) throw new ArgumentException("Archived issue quantity differs from its member list.");
            var archivedById = archived.Joists.ToDictionary(j => j.Id);
            var members = new HashSet<Guid>();
            foreach (var p in i.Pieces)
            {
                ArgumentNullException.ThrowIfNull(p); ArgumentException.ThrowIfNullOrWhiteSpace(p.Mark);
                ArgumentException.ThrowIfNullOrWhiteSpace(p.Plan); ArgumentException.ThrowIfNullOrWhiteSpace(p.Sequence);
                if (p.Id == Guid.Empty || !members.Add(p.Id)) throw new ArgumentException("Invalid issued member ID.");
                ArgumentNullException.ThrowIfNull(p.Definition); p.Definition.Validate();
                if (issuedMarks.TryGetValue(p.Mark,out var signature) && signature != p.Signature)
                    throw new ArgumentException("An issued mark cannot describe different fabrication properties across issues.");
                issuedMarks[p.Mark] = p.Signature;
                if (!archivedById.TryGetValue(p.Id,out var original) || original.PieceMark != p.Mark || original.PlanId != p.Plan || original.SequenceId != p.Sequence || PieceIdentity.Signature(original,archived) != p.Signature || p.BridgingFingerprint!=BridgingPieceIdentity.Fingerprint(archived,p.Id))
                    throw new ArgumentException("Archived issue properties disagree with its member list.");
                if (p.Signature != BridgingPieceIdentity.Combine(PieceIdentity.Signature(new(p.Id,p.Plan,p.Sequence,p.Mark,p.Definition) { IsTieJoist = p.IsTieJoist }),p.BridgingFingerprint))
                    throw new ArgumentException("Issued member fingerprint does not match the archived properties.");
            }
        }
    }
}
