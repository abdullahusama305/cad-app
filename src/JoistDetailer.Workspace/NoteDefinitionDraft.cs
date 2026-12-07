using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed class NoteDefinitionDraft
{
    public string Code { get; set; } = "";
    public string Description { get; set; } = "";
    public ProjectNoteType Type { get; set; } = ProjectNoteType.JoistOnly;
    public string Revision { get; set; } = "r1";

    public static NoteDefinitionDraft From(NoteDefinition note) => new()
    {
        Code = note.Code,
        Description = note.Description,
        Type = note.Type,
        Revision = note.Revision
    };

    public NoteDefinition ToDefinition(Guid id, bool isCurrent = true) =>
        new(id, Code.Trim(), Description.Trim(), Type, Revision.Trim(), isCurrent);
}
