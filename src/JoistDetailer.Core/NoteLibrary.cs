namespace JoistDetailer.Core;

public enum ProjectNoteType
{
    JoistAndGirder,
    JoistOnly,
    GirderOnly,
    TypicalJoist,
    TypicalGirder,
    DeckOnly
}

public sealed record NoteDefinition(
    Guid Id,
    string Code,
    string Description,
    ProjectNoteType Type,
    string Revision,
    bool IsCurrent)
{
    internal void Validate(HashSet<Guid> ids)
    {
        if (Id == Guid.Empty || !ids.Add(Id)) throw new ArgumentException("Every note definition must have a unique nonempty ID.");
        ArgumentException.ThrowIfNullOrWhiteSpace(Code);
        ArgumentException.ThrowIfNullOrWhiteSpace(Description);
        ArgumentException.ThrowIfNullOrWhiteSpace(Revision);
        if (!Enum.IsDefined(Type)) throw new ArgumentException("Unknown project note type.");
    }

    public bool CanAssignToJoist => Type is ProjectNoteType.JoistAndGirder or ProjectNoteType.JoistOnly;
}

public enum NoteAssignmentStatus { Resolved, Unresolved, Incompatible }

public static class NoteLibraryOperations
{
    public static NoteAssignmentStatus Status(PieceNote assignment, IEnumerable<NoteDefinition> library)
    {
        var definition = library.FirstOrDefault(note =>
            string.Equals(note.Code, assignment.Code, StringComparison.OrdinalIgnoreCase)
            && string.Equals(note.Revision, assignment.ContentRevision, StringComparison.Ordinal));
        if (definition is null) return NoteAssignmentStatus.Unresolved;
        return definition.CanAssignToJoist ? NoteAssignmentStatus.Resolved : NoteAssignmentStatus.Incompatible;
    }
}
