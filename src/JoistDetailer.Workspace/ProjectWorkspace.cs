using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

/// <summary>The same transaction boundary is used by the desktop and regression checks.</summary>
public sealed partial class ProjectWorkspace
{
    private readonly ProjectSession session;
    private ProjectSnapshot? saved;
    public ProjectSnapshot Project => session.Current;
    public string? FilePath { get; private set; }
    public bool IsDirty => !ReferenceEquals(saved, Project);
    public bool CanUndo => session.CanUndo;
    public bool CanRedo => session.CanRedo;
    private ProjectSnapshot? bomSource;
    private ImmutableArray<BomRow> bomCache;
    public ImmutableArray<BomRow> Bom
    {
        get
        {
            if(!ReferenceEquals(bomSource,Project)){var next=BomProjection.BuildDraft(Project);bomCache=next;bomSource=Project;}
            return bomCache;
        }
    }
    public ImmutableArray<ReferenceSystem> ReferenceSystems => Project.ReferenceSystems;
    public ImmutableArray<GridDimension> GridDimensions => Project.GridDimensions;
    public ImmutableArray<SupportElement> Supports => Project.Supports;
    public ProjectSettings Settings => Project.Settings;
    public ImmutableArray<NoteDefinition> NoteLibrary => Project.NoteLibrary;
    public ImmutableArray<EndDetailTemplate> EndDetailLibrary => Project.EndDetailLibrary;

    private ProjectWorkspace(ProjectSnapshot project, string? path, bool isSaved)
    {
        _ = BomProjection.BuildDraft(project);
        session = new ProjectSession(project);
        FilePath = path;
        saved = isSaved ? project : null;
    }

    public static ProjectWorkspace New(string name, ProjectSettings? settings = null,string? applicationVersion=null,DateOnly? startingDate=null) => new(
        new ProjectSnapshot(ProjectSnapshot.CurrentSchemaVersion, name, [])
            { Settings = settings ?? ProjectSettings.ProposedDefaults,DocumentHistory=ProjectDocumentHistory.Created(applicationVersion),Information=new(){StartingDate=startingDate} }, null, true);
    public static ProjectWorkspace Open(string path) => new(ProjectStorage.Load(path), Path.GetFullPath(path), true);
    public static ProjectWorkspace NewDrawing(string name, ProjectSettings settings, bool phaseOneDefaults=false,string? applicationVersion=null,DateOnly? startingDate=null) => new(
        new ProjectSnapshot(ProjectSnapshot.CurrentSchemaVersion, name, [])
        {
            Settings = settings,
            DocumentHistory=ProjectDocumentHistory.Created(applicationVersion),
            Information=new(){StartingDate=startingDate},
            AutomaticMarking=phaseOneDefaults?new():null,
            Catalog=phaseOneDefaults?BuiltInReferenceCatalog.Sji2020ExtendedAsd:null,
            ReferenceSystems = [new ReferenceSystem(Guid.NewGuid(), "Global", Length.Zero, Length.Zero,
            [
                new GridAxis(Guid.NewGuid(), "A1", GridAxisFamily.X, Length.Zero, Length.Parse("-10'"), Length.Parse("50'"), GridBubblePlacement.Both, GridAxisDisplayState.Visible),
                new GridAxis(Guid.NewGuid(), "1", GridAxisFamily.Y, Length.Zero, Length.Parse("-10'"), Length.Parse("50'"), GridBubblePlacement.Both, GridAxisDisplayState.Visible)
            ])]
        }, null, true);
    public static ProjectWorkspace FromSample(ProjectSnapshot project) => new(project, null, false);
    public static ProjectWorkspace Recover(ProjectRecovery recovery) =>
        new(recovery.Project, recovery.OriginalProjectPath, false);

    public void Add(JoistInstance joist)
    {
        joist=TieJoists.Apply(Project,joist);
        joist=JoistGeometry.UpdateSkew(joist,Supports);
        _ = BomProjection.BuildDraft(EndDetailUpdates.Apply(Project with { Joists = Project.Joists.Add(joist) }));
        session.Add(joist);
    }

    public void Replace(JoistInstance replacement)
    {
        replacement=JoistGeometry.UpdateSkew(replacement,Supports);
        var index = -1;
        for (var i = 0; i < Project.Joists.Length; i++)
            if (Project.Joists[i].Id == replacement.Id) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The joist no longer exists.");
        // Fail before creating an undo record or mutating the current project.
        _ = BomProjection.BuildDraft(EndDetailUpdates.Apply(Project with { Joists = Project.Joists.SetItem(index, replacement) }));
        session.Replace(replacement);
    }

    public void Remove(Guid id) => session.Remove(id);

    public void AddReferenceSystem(ReferenceSystem system) => session.Add(system);

    public SupportElement AddColumnAtPoint(string planId,PlanPoint point,Guid? systemId=null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(planId);
        planId = planId.Trim();
        if (Supports.Any(s => s.PlanId == planId && s.Kind == SupportKind.Column && s.Start == point))
            throw new ArgumentException("A column already exists at this point. Select it to edit its properties.");
        var number = 1;
        while (Supports.Any(s => s.PlanId == planId && string.Equals(s.Name,"C"+number,StringComparison.OrdinalIgnoreCase))) number++;
        var column = new SupportElement(Guid.NewGuid(),planId,"C"+number,SupportKind.Column,point,point,"1",null,null,0) { Intersection=DraftingReferences.At(Project,planId,point,systemId) };
        AddSupport(column);
        return column;
    }

    public void ReplaceReferenceSystem(ReferenceSystem system) => session.Replace(system);

    public void RemoveReferenceSystem(Guid id)
    {
        var index = -1;
        for (var i = 0; i < Project.ReferenceSystems.Length; i++)
            if (Project.ReferenceSystems[i].Id == id) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("Reference system does not exist.");
        session.ApplyEdit(Project with
        {
            ReferenceSystems = Project.ReferenceSystems.RemoveAt(index),
            GridDimensions = Project.GridDimensions.Where(d => d.ReferenceSystemId != id).ToImmutableArray()
        });
    }

    public void AddAxis(Guid referenceSystemId, GridAxis axis)
    {
        var system = FindReferenceSystem(referenceSystemId);
        session.Replace(system with { Axes = system.Axes.Add(axis) });
    }

    public void ReplaceAxis(Guid referenceSystemId, GridAxis axis)
    {
        var system = FindReferenceSystem(referenceSystemId);
        var index = -1;
        for (var i = 0; i < system.Axes.Length; i++)
            if (system.Axes[i].Id == axis.Id) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The grid axis no longer exists.");
        session.Replace(system with { Axes = system.Axes.SetItem(index, axis) });
    }

    public void RemoveAxis(Guid referenceSystemId, Guid axisId)
    {
        var system = FindReferenceSystem(referenceSystemId);
        var axis = system.Axes.SingleOrDefault(a => a.Id == axisId)
            ?? throw new KeyNotFoundException("The grid axis no longer exists.");
        var systemIndex = -1;
        for (var i = 0; i < Project.ReferenceSystems.Length; i++)
            if (Project.ReferenceSystems[i].Id == referenceSystemId) { systemIndex = i; break; }
        session.ApplyEdit(Project with
        {
            ReferenceSystems = Project.ReferenceSystems.SetItem(systemIndex,
                system with { Axes = system.Axes.Remove(axis) }),
            GridDimensions = Project.GridDimensions
                .Where(d => d.FirstAxisId != axisId && d.SecondAxisId != axisId).ToImmutableArray()
        });
    }

    public ImmutableArray<GridAxis> AddOffsetAxes(Guid referenceSystemId, GridOffsetRequest request)
    {
        var system = FindReferenceSystem(referenceSystemId);
        var updated = GridOperations.AddOffsets(system, request);
        var created = updated.Axes.Skip(system.Axes.Length).ToImmutableArray();
        session.Replace(updated);
        return created;
    }

    public void AddGridDimension(GridDimension dimension) => session.Add(dimension);

    public ImmutableArray<GridDimension> AddGridDimensionChain(Guid systemId,Guid firstId,Guid lastId,Length coordinate)
    {
        var additions = GridDimensionOperations.CreateChain(FindReferenceSystem(systemId),firstId,lastId,coordinate);
        session.ApplyEdit(Project with { GridDimensions = Project.GridDimensions.AddRange(additions) });
        return additions;
    }

    public void ReplaceGridDimension(GridDimension dimension) => session.Replace(dimension);

    public void RemoveGridDimension(Guid id) => session.RemoveGridDimension(id);

    public void ReplaceSettings(ProjectSettings settings) =>
        session.ApplyEdit(Project with { Settings = settings });

    public void ReplaceInformation(string name, ProjectInformation information) =>
        session.ApplyEdit(Project with { ProjectName = name.Trim(), Information = information });

    public void AddNoteDefinition(NoteDefinition definition)
    {
        CheckNewNoteDescription(definition,null);
        session.ApplyEdit(Project with { NoteLibrary = Project.NoteLibrary.Add(definition) });
    }
    private void CheckNewNoteDescription(NoteDefinition definition,Guid? replacedId)
    {
        ArgumentNullException.ThrowIfNull(definition.Description);
        if(definition.IsCurrent && Project.NoteLibrary.Any(n=>n.IsCurrent && n.Id!=replacedId && string.Equals(n.Description.Trim(),definition.Description.Trim(),StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("A current note already has this description. Assign that note or enter a distinct description.");
    }

    public void ReviseNoteDefinition(Guid currentId, NoteDefinition revision)
    {
        var index = -1;
        for (var i = 0; i < Project.NoteLibrary.Length; i++)
            if (Project.NoteLibrary[i].Id == currentId) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The note definition no longer exists.");
        var current = Project.NoteLibrary[index];
        if (!current.IsCurrent) throw new InvalidOperationException("Only the current note revision can be revised.");
        if (!string.Equals(current.Code, revision.Code, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("A revision must retain the existing note code.");
        if (!revision.IsCurrent) throw new ArgumentException("The new note revision must be current.");
        CheckNewNoteDescription(revision,currentId);
        var library = Project.NoteLibrary.SetItem(index, current with { IsCurrent = false }).Add(revision);
        session.ApplyEdit(Project with { NoteLibrary = library });
    }

    public void RemoveNoteDefinition(Guid id)
    {
        var note = Project.NoteLibrary.SingleOrDefault(item => item.Id == id)
            ?? throw new KeyNotFoundException("The note definition no longer exists.");
        var assigned = Project.Joists.Count(joist => joist.Definition.Notes.Any(assignment =>
            string.Equals(assignment.Code, note.Code, StringComparison.OrdinalIgnoreCase)
            && assignment.ContentRevision == note.Revision));
        assigned += Project.Supports.Count(s=>s.GirderDetail is {} d && d.Notes.Any(n=>string.Equals(n.Code,note.Code,StringComparison.OrdinalIgnoreCase) && n.ContentRevision==note.Revision));
        if (assigned > 0)
            throw new InvalidOperationException($"Note {note.Code} revision {note.Revision} is assigned to {assigned} members and cannot be deleted.");
        session.ApplyEdit(Project with { NoteLibrary = Project.NoteLibrary.Remove(note) });
    }

    public void AssignNote(Guid joistId, Guid noteDefinitionId)
    {
        var note = Project.NoteLibrary.SingleOrDefault(item => item.Id == noteDefinitionId)
            ?? throw new KeyNotFoundException("The note definition no longer exists.");
        if (!note.IsCurrent) throw new InvalidOperationException("Assign the current note revision.");
        if (!note.CanAssignToJoist) throw new InvalidOperationException($"Note type {note.Type} cannot be assigned to a joist.");
        var index = -1;
        for (var i = 0; i < Project.Joists.Length; i++)
            if (Project.Joists[i].Id == joistId) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The joist no longer exists.");
        var joist = Project.Joists[index];
        if (joist.Definition.Notes.Any(assignment => string.Equals(assignment.Code, note.Code, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Joist {joist.PieceMark} already has note {note.Code}.");
        var replacement = joist with { Definition = joist.Definition with
            { Notes = joist.Definition.Notes.Add(new PieceNote(note.Code, note.Revision)) } };
        Replace(replacement);
    }

    public void UnassignNote(Guid joistId, string code, string revision)
    {
        var index = -1;
        for (var i = 0; i < Project.Joists.Length; i++)
            if (Project.Joists[i].Id == joistId) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The joist no longer exists.");
        var joist = Project.Joists[index];
        var assignment = joist.Definition.Notes.FirstOrDefault(note =>
            string.Equals(note.Code, code, StringComparison.OrdinalIgnoreCase)
            && note.ContentRevision == revision)
            ?? throw new KeyNotFoundException("The note assignment no longer exists.");
        Replace(joist with { Definition = joist.Definition with
            { Notes = joist.Definition.Notes.Remove(assignment) } });
    }

    public void AddEndDetailTemplate(EndDetailTemplate template) =>
        session.ApplyEdit(Project with { EndDetailLibrary = Project.EndDetailLibrary.Add(template) });

    public void ReviseEndDetailTemplate(Guid currentId, EndDetailTemplate revision)
    {
        var index = -1;
        for (var i = 0; i < Project.EndDetailLibrary.Length; i++)
            if (Project.EndDetailLibrary[i].Id == currentId) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The end-detail template no longer exists.");
        var current = Project.EndDetailLibrary[index];
        if (!current.IsCurrent) throw new InvalidOperationException("Only the current end-detail revision can be revised.");
        if (!string.Equals(current.Name, revision.Name, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("A revision must retain the existing end-detail name.");
        if (!revision.IsCurrent) throw new ArgumentException("The new end-detail revision must be current.");
        var library = Project.EndDetailLibrary.SetItem(index, current with { IsCurrent = false }).Add(revision);
        session.ApplyEdit(Project with { EndDetailLibrary = library });
    }

    public void RemoveEndDetailTemplate(Guid id)
    {
        var template = Project.EndDetailLibrary.SingleOrDefault(item => item.Id == id)
            ?? throw new KeyNotFoundException("The end-detail template no longer exists.");
        var assigned = Project.Joists.Count(joist => References(joist.Definition.LeftTemplate, template)
            || References(joist.Definition.RightTemplate, template)) + Project.Supports.Count(s=>References(s.GirderDetail?.LeftSection?.Reference,template) || References(s.GirderDetail?.RightSection?.Reference,template));
        if (assigned > 0)
            throw new InvalidOperationException(
                $"End-detail {template.Name} revision {template.Revision} is assigned to {assigned} members and cannot be deleted.");
        session.ApplyEdit(Project with { EndDetailLibrary = Project.EndDetailLibrary.Remove(template) });
    }

    public void AssignEndDetail(Guid joistId, Guid templateId, bool left,Length? faceDistance=null)
    {
        var template = Project.EndDetailLibrary.SingleOrDefault(item => item.Id == templateId)
            ?? throw new KeyNotFoundException("The end-detail template no longer exists.");
        if (!template.IsCurrent) throw new InvalidOperationException("Assign the current end-detail revision.");
        var joist = Project.Joists.SingleOrDefault(item => item.Id == joistId)
            ?? throw new KeyNotFoundException("The joist no longer exists.");
        if (!EndDetailUpdates.Applicable(Project,joist,template,left)) throw new ArgumentException("Template support type does not match the selected end; place the joist first for restricted conditions.");
        var reference = new EndDetailTemplateReference(template.Name, template.Revision) {FaceDistance=faceDistance};
        var definition = left
            ? joist.Definition with { Left = SmartSections.Resolve(template,joist.Definition.Designation,faceDistance), LeftTemplate = reference }
            : joist.Definition with { Right = SmartSections.Resolve(template,joist.Definition.Designation,faceDistance), RightTemplate = reference };
        Replace(joist with { Definition = definition });
    }

    public void ClearEndDetailAssignment(Guid joistId, bool left)
    {
        var joist = Project.Joists.SingleOrDefault(item => item.Id == joistId)
            ?? throw new KeyNotFoundException("The joist no longer exists.");
        var definition = left
            ? joist.Definition with { LeftTemplate = null }
            : joist.Definition with { RightTemplate = null };
        Replace(joist with { Definition = definition,FollowLeftTemplate = left ? false : joist.FollowLeftTemplate,FollowRightTemplate = left ? joist.FollowRightTemplate : false });
    }

    private static bool References(EndDetailTemplateReference? reference, EndDetailTemplate template) =>
        reference is not null
        && string.Equals(reference.Name, template.Name, StringComparison.OrdinalIgnoreCase)
        && string.Equals(reference.Revision, template.Revision, StringComparison.Ordinal);

    public void AddSupport(SupportElement support)
    {
        if(support.Kind==SupportKind.Column && support.StartGrid is null && support.Intersection is null) support=support with { Intersection=DraftingReferences.At(Project,support.PlanId,support.Start) };
        session.ApplyEdit(Project with { Supports = Project.Supports.Add(support) });
    }

    public void ReplaceSupport(SupportElement replacement)
    {
        var index = -1;
        for (var i = 0; i < Project.Supports.Length; i++)
            if (Project.Supports[i].Id == replacement.Id) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The support no longer exists.");
        var old=Project.Supports[index];
        if(replacement.Kind==SupportKind.Column && (old.Kind!=SupportKind.Column || replacement.Start!=old.Start || replacement.PlanId!=old.PlanId))
            replacement=replacement with {Intersection=DraftingReferences.At(Project,replacement.PlanId,replacement.Start),StartGrid=null,EndGrid=null};
        else if(replacement.Kind==SupportKind.Column) replacement=replacement with {Intersection=old.Intersection};
        else replacement=replacement with {Intersection=null};
        var supports = Project.Supports.SetItem(index, replacement);
        var joists = Project.Joists;
        if (replacement.StartGrid is { } sg && sg.Resolve(Project) != replacement.Start || replacement.EndGrid is { } eg && eg.Resolve(Project) != replacement.End
            || replacement.StartColumn is { } sc && sc.Resolve(supports,replacement.PlanId) != replacement.Start || replacement.EndColumn is { } ec && ec.Resolve(supports,replacement.PlanId) != replacement.End)
            throw new ArgumentException("Detach the endpoint before editing its coordinates manually.");
        var candidate = NormalizeGeometry(BeamContinuations.ReconcileEdits(Project,DrawingVisibility.Prune(Project with { Supports = supports, Joists = joists })));
        _ = BomProjection.BuildDraft(candidate);
        session.ApplyEdit(candidate);
    }

    public void RemoveSupport(Guid id)
    {
        var support = Project.Supports.SingleOrDefault(s => s.Id == id)
            ?? throw new KeyNotFoundException("The support no longer exists.");
        if(BeamContinuations.Related(Project,id).Any())throw new ArgumentException("Detach the beam continuation or delete its complete connected group first.");
        var attached = Project.Joists.Count(j => j.Placement?.Start.SupportId == id
            || j.Placement?.End.SupportId == id);
        if (attached > 0)
            throw new InvalidOperationException(
                $"Support {support.Name} has {attached} attached joists. Clear or move their placements before deleting it.");
        session.ApplyEdit(Project with { Supports = Project.Supports.Remove(support) });
    }

    public void PlaceJoist(Guid joistId, JoistPlacement placement)
    {
        var index = -1;
        for (var i = 0; i < Project.Joists.Length; i++)
            if (Project.Joists[i].Id == joistId) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The joist no longer exists.");
        var original = Project.Joists[index];
        var length = PlacementOperations.DeriveReferenceLength(placement, Project.Supports, original.PlanId);
        var replacement = original with
        {
            Placement = placement,
            Definition = original.Definition with { ReferenceLength = length }
        };
        if(original.Placement is null)replacement=TieJoists.Apply(Project,replacement);
        var candidate = JoistGeometry.Recalculate(Project with { Joists = Project.Joists.SetItem(index, replacement) });
        _ = BomProjection.BuildDraft(candidate);
        session.ApplyEdit(candidate);
    }

    public void ClearJoistPlacement(Guid joistId)
    {
        var index = -1;
        for (var i = 0; i < Project.Joists.Length; i++)
            if (Project.Joists[i].Id == joistId) { index = i; break; }
        if (index < 0) throw new KeyNotFoundException("The joist no longer exists.");
        session.ApplyEdit(Project with
            { Joists = Project.Joists.SetItem(index, Project.Joists[index] with { BeamSlopeLink=null,Placement = null,Definition=Project.Joists[index].Definition with {EndSkew=null} }) });
    }

    private ReferenceSystem FindReferenceSystem(Guid id) =>
        Project.ReferenceSystems.SingleOrDefault(s => s.Id == id)
        ?? throw new KeyNotFoundException("Reference system does not exist.");

    private static JoistInstance RecalculatePlacedJoist(
        JoistInstance joist, ImmutableArray<SupportElement> supports)
    {
        if (joist.Placement is null) return joist;
        var length = PlacementOperations.DeriveReferenceLength(joist.Placement, supports, joist.PlanId);
        return JoistGeometry.Recalculate(joist,supports);
    }

    public bool Undo() => session.Undo();
    public bool Redo() => session.Redo();

    public void Save(string path,string? applicationVersion=null)
    {
        var operation=BeginSave(path,applicationVersion);
        try{operation.Write();CompleteSave(operation);}catch{AbandonSave(operation);throw;}
    }
}
