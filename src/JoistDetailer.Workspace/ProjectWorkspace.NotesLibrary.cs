using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public sealed class NoteLibraryRow
{
    public Guid? OriginalId {get;init;}
    public string Code {get;set;}="";
    public string Description {get;set;}="";
    public ProjectNoteType Type {get;set;}=ProjectNoteType.JoistOnly;
    public static NoteLibraryRow From(NoteDefinition n)=>new(){OriginalId=n.Id,Code=n.Type is ProjectNoteType.TypicalJoist or ProjectNoteType.TypicalGirder?"":n.Code,Description=n.Description,Type=n.Type};
}

public sealed partial class ProjectWorkspace
{
    /// <summary>One source-style library edit; old revisions remain for archived issues, current assignments follow edited text.</summary>
    public void UpdateNotesLibrary(IEnumerable<NoteLibraryRow> editedRows)
    {
        var rows=editedRows.Where(r=>r.OriginalId is not null||!string.IsNullOrWhiteSpace(r.Code)||!string.IsNullOrWhiteSpace(r.Description)).ToArray();
        if(rows.Any(r=>r.Description is null||r.Code is null||!Enum.IsDefined(r.Type)))throw new ArgumentException("Enter a valid note description and type.");
        if(rows.GroupBy(r=>r.Description.Trim(),StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))throw new ArgumentException("This note already exists: descriptions must be unique.");
        if(rows.Where(r=>r.OriginalId is not null).GroupBy(r=>r.OriginalId).Any(g=>g.Count()>1))throw new ArgumentException("A note appears more than once.");
        var library=Project.NoteLibrary.ToBuilder();var replacements=new List<(NoteDefinition Before,NoteDefinition After)>();var ids=rows.Where(r=>r.OriginalId is not null).Select(r=>r.OriginalId!.Value).ToHashSet();
        bool Matches(PieceNote n,NoteDefinition d)=>string.Equals(n.Code,d.Code,StringComparison.OrdinalIgnoreCase)&&n.ContentRevision==d.Revision;
        bool Assigned(NoteDefinition n)=>Project.Joists.Any(j=>j.Definition.Notes.Any(a=>Matches(a,n)))||Project.Supports.Any(s=>s.GirderDetail?.Notes.Any(a=>Matches(a,n))==true);
        foreach(var n in Project.NoteLibrary.Where(n=>n.IsCurrent&&!ids.Contains(n.Id)))
        {if(Assigned(n))throw new InvalidOperationException($"Note {n.Code} is assigned. Remove its assignments before deleting the note.");library[library.IndexOf(n)]=n with {IsCurrent=false};}
        foreach(var row in rows)
        {
            var original=row.OriginalId is {} id?Project.NoteLibrary.SingleOrDefault(n=>n.Id==id&&n.IsCurrent)??throw new ArgumentException("The note library changed. Reopen it before editing."):null;
            var code=row.Code.Trim();var description=row.Description.Trim();ArgumentException.ThrowIfNullOrWhiteSpace(description);
            if(row.Type is ProjectNoteType.TypicalJoist or ProjectNoteType.TypicalGirder)
            {
                code=original?.Code??"";
                if(code.Length==0){var i=1;do{code="TYP"+i++;}while(library.Any(n=>string.Equals(n.Code,code,StringComparison.OrdinalIgnoreCase))||rows.Any(r=>string.Equals(r.Code.Trim(),code,StringComparison.OrdinalIgnoreCase)));}
            }
            ArgumentException.ThrowIfNullOrWhiteSpace(code);
            if(original is not null&&original.Code==code&&original.Description==description&&original.Type==row.Type)continue;
            var revision="r1";for(var i=2;library.Any(n=>string.Equals(n.Code,code,StringComparison.OrdinalIgnoreCase)&&n.Revision==revision);i++)revision="r"+i;
            var next=new NoteDefinition(Guid.NewGuid(),code,description,row.Type,revision,true);
            if(original is not null){var index=library.IndexOf(original);library[index]=original with {IsCurrent=false};replacements.Add((original,next));}
            library.Add(next);
        }
        if(library.Where(n=>n.IsCurrent).GroupBy(n=>n.Code,StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))throw new ArgumentException("This note already exists: note names must be unique.");
        ImmutableArray<PieceNote> Replace(ImmutableArray<PieceNote> notes,bool girder)=>notes.Select(n=>
        {
            var pair=replacements.FirstOrDefault(r=>Matches(n,r.Before));if(pair.After is null)return n;
            if(girder?pair.After.Type is not(ProjectNoteType.JoistAndGirder or ProjectNoteType.GirderOnly):!pair.After.CanAssignToJoist)throw new InvalidOperationException($"Note {pair.Before.Code} is assigned. Its new type is incompatible with that member.");
            return new PieceNote(pair.After.Code,pair.After.Revision);
        }).ToImmutableArray();
        var nextProject=Project with {NoteLibrary=library.ToImmutable(),Joists=Project.Joists.Select(j=>j with {Definition=j.Definition with {Notes=Replace(j.Definition.Notes,false)}}).ToImmutableArray(),Supports=Project.Supports.Select(s=>s.GirderDetail is {} d?s with {GirderDetail=d with {Notes=Replace(d.Notes,true)}}:s).ToImmutableArray()};
        if(Project.NoteLibrary.SequenceEqual(nextProject.NoteLibrary))return;
        session.ApplyEdit(nextProject);
    }
}
