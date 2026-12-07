using System.Collections.Immutable;

namespace JoistDetailer.Core;

/// <summary>
/// A project-owned, revisioned set of recorded end values. This is deliberately
/// not a structural calculation or an automatic section-selection rule.
/// </summary>
public sealed record EndDetailTemplate(
    Guid Id,
    string Name,
    string Description,
    string Revision,
    bool IsCurrent,
    EndDetail Detail)
{
    public SmartSectionProfile? SmartSection {get;init;}
    public string ConditionCode { get; init; } = "";
    public ImmutableArray<SupportKind> ApplicableSupports { get; init; } = [];
    internal void Validate(HashSet<Guid> ids)
    {
        if (Id == Guid.Empty || !ids.Add(Id))
            throw new ArgumentException("Every end-detail template must have a unique nonempty ID.");
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(Description);
        ArgumentException.ThrowIfNullOrWhiteSpace(Revision);
        ArgumentNullException.ThrowIfNull(Detail); Detail.Validate();
        ArgumentNullException.ThrowIfNull(ConditionCode);
        if (ApplicableSupports.IsDefault || ApplicableSupports.Distinct().Count() != ApplicableSupports.Length || ApplicableSupports.Any(k => !Enum.IsDefined(k))) throw new ArgumentException("Invalid template support types.");
        SmartSection?.Validate(this);
    }
}

public sealed record EndDetailTemplateReference(string Name, string Revision)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Length? FaceDistance {get;init;}
}

public enum EndDetailAssignmentStatus { None, Resolved, Unresolved, Mismatched }

public static class EndDetailLibraryOperations
{
    public static EndDetailAssignmentStatus Status(
        EndDetail detail,
        EndDetailTemplateReference? reference,
        IEnumerable<EndDetailTemplate> library,string? designation=null)
    {
        if (reference is null) return EndDetailAssignmentStatus.None;
        var definition = library.FirstOrDefault(item =>
            string.Equals(item.Name, reference.Name, StringComparison.OrdinalIgnoreCase)
            && string.Equals(item.Revision, reference.Revision, StringComparison.Ordinal));
        if (definition is null) return EndDetailAssignmentStatus.Unresolved;
        if(definition.SmartSection is null && reference.FaceDistance is not null)return EndDetailAssignmentStatus.Mismatched;
        var expected=definition.SmartSection is null?definition.Detail:designation is not null?SmartSections.Resolve(definition,designation,reference.FaceDistance):null;
        return expected == detail || designation is null && definition.SmartSection is not null &&
            new[]{"24K10","24LH09"}.Any(d=>SmartSections.Resolve(definition,d,reference.FaceDistance)==detail)
            ? EndDetailAssignmentStatus.Resolved
            : EndDetailAssignmentStatus.Mismatched;
    }
}
