using System.Collections.Immutable;
using System.Text.Json;

namespace JoistDetailer.Core;

/// <summary>Immutable project snapshots with undo/redo; outputs derive from Current.</summary>
public sealed class ProjectSession
{
    private readonly Stack<ProjectSnapshot> undo = new();
    private readonly Stack<ProjectSnapshot> redo = new();
    public ProjectSnapshot Current { get; private set; }
    public bool CanUndo => undo.Count > 0;
    public bool CanRedo => redo.Count > 0;

    public ProjectSession(ProjectSnapshot project)
    {
        project.Validate();
        Current = project;
    }

    public void Replace(JoistInstance replacement)
    {
        var index = Current.Joists.FindIndex(j => j.Id == replacement.Id);
        if (index < 0) throw new KeyNotFoundException("Joist ID does not exist.");
        Apply(Current with { Joists = Current.Joists.SetItem(index, replacement) });
    }

    public void Add(JoistInstance joist) => Apply(Current with { Joists = Current.Joists.Add(joist) });

    public void Add(ReferenceSystem system) => Apply(Current with
        { ReferenceSystems = Current.ReferenceSystems.Add(system) });

    public void Replace(ReferenceSystem replacement)
    {
        var index = Current.ReferenceSystems.FindIndex(s => s.Id == replacement.Id);
        if (index < 0) throw new KeyNotFoundException("Reference system ID does not exist.");
        Apply(Current with { ReferenceSystems = Current.ReferenceSystems.SetItem(index, replacement) });
    }

    public void RemoveReferenceSystem(Guid id)
    {
        var index = Current.ReferenceSystems.FindIndex(s => s.Id == id);
        if (index < 0) throw new KeyNotFoundException("Reference system ID does not exist.");
        Apply(Current with
        {
            ReferenceSystems = Current.ReferenceSystems.RemoveAt(index),
            GridDimensions = Current.GridDimensions.Where(d => d.ReferenceSystemId != id).ToImmutableArray()
        });
    }

    public void ApplyEdit(ProjectSnapshot next) => Apply(next);
    public void RecordIssue(DrawingIssue issue)
    {
        var next = Current with { SchemaVersion = ProjectSnapshot.CurrentSchemaVersion,Issues = Current.Issues.Add(issue) };
        next.Validate(); Current = next; redo.Clear();
    }

    public void Add(GridDimension dimension) => Apply(Current with
        { GridDimensions = Current.GridDimensions.Add(dimension) });

    public void Replace(GridDimension replacement)
    {
        var index = Current.GridDimensions.FindIndex(d => d.Id == replacement.Id);
        if (index < 0) throw new KeyNotFoundException("Grid dimension ID does not exist.");
        Apply(Current with { GridDimensions = Current.GridDimensions.SetItem(index, replacement) });
    }

    public void RemoveGridDimension(Guid id)
    {
        var index = Current.GridDimensions.FindIndex(d => d.Id == id);
        if (index < 0) throw new KeyNotFoundException("Grid dimension ID does not exist.");
        Apply(Current with { GridDimensions = Current.GridDimensions.RemoveAt(index) });
    }

    public void Remove(Guid id)
    {
        var index = Current.Joists.FindIndex(j => j.Id == id);
        if (index < 0) throw new KeyNotFoundException("Joist ID does not exist.");
        Apply(Current with { Joists = Current.Joists.RemoveAt(index) });
    }

    private void Apply(ProjectSnapshot next)
    {
        if(next.DocumentHistory!=Current.DocumentHistory)throw new InvalidOperationException("Document creation/save history cannot be changed by a drafting edit.");
        if (!Current.Issues.SequenceEqual(next.Issues)) throw new InvalidOperationException("Existing issue history cannot be replaced by a drafting edit.");
        next = DimensionPreferences.CaptureNew(Current,DrawingVisibility.Prune(next));
        next = ApprovedDesignations.CheckChanges(Current,next);
        next = DraftingReferences.CheckColumnChanges(Current,next);
        next = SupportLevelEdits.Check(Current,next);
        next = BeamContinuations.ReconcileEdits(Current,next);
        next = EndDetailUpdates.Apply(JoistGeometry.UpdateSkew(GridAttachments.Recalculate(next)));
        next = AutomaticMarking.Update(Current,next);
        next.Validate();
        undo.Push(Current);
        redo.Clear();
        Current = next;
    }

    public bool Undo()
    {
        if (!undo.TryPop(out var previous)) return false;
        redo.Push(Current);
        Current = previous.Issues.SequenceEqual(Current.Issues) && previous.DocumentHistory==Current.DocumentHistory ? previous : previous with { Issues = Current.Issues,DocumentHistory=Current.DocumentHistory };
        return true;
    }

    public bool Redo()
    {
        if (!redo.TryPop(out var next)) return false;
        undo.Push(Current);
        Current = next.Issues.SequenceEqual(Current.Issues) && next.DocumentHistory==Current.DocumentHistory ? next : next with { Issues = Current.Issues,DocumentHistory=Current.DocumentHistory };
        return true;
    }

    private ProjectSaveOperation? pendingSave;
    public ProjectSaveOperation BeginSave(string path,string? applicationVersion=null)
    {
        if(pendingSave is not null)throw new InvalidOperationException("The current save is still finishing.");
        var next=applicationVersion is null?Current:Current with {SchemaVersion=ProjectSnapshot.CurrentSchemaVersion,DocumentHistory=ProjectDocumentHistory.Saved(Current.DocumentHistory,applicationVersion)};
        return pendingSave=new ProjectSaveOperation(this,Path.GetFullPath(path),Current,next);
    }
    public void CompleteSave(ProjectSaveOperation operation)
    {
        if(!ReferenceEquals(pendingSave,operation) || !ReferenceEquals(operation.Owner,this) || !operation.Written)
            throw new InvalidOperationException("Only a successfully written save for this project can be completed.");
        // A worker writes only immutable data. Publish metadata on the owning UI thread,
        // preserving edits made while the captured snapshot was being written.
        if(ReferenceEquals(Current,operation.Source))Current=operation.Snapshot;
        else if(Current.DocumentHistory==operation.Source.DocumentHistory)
            Current=Current with {DocumentHistory=operation.Snapshot.DocumentHistory};
        void ReplaceCheckpoint(Stack<ProjectSnapshot> history)
        {
            var rows=history.ToArray();history.Clear();
            for(var i=rows.Length-1;i>=0;i--)history.Push(ReferenceEquals(rows[i],operation.Source)?operation.Snapshot:rows[i]);
        }
        ReplaceCheckpoint(undo);ReplaceCheckpoint(redo);pendingSave=null;
    }
    public void AbandonSave(ProjectSaveOperation operation)
    {
        if(!ReferenceEquals(pendingSave,operation) || !ReferenceEquals(operation.Owner,this))return;
        operation.CancelBeforeWrite();
        pendingSave=null;
    }
    public void Save(string path,string? applicationVersion=null)
    {
        var operation=BeginSave(path,applicationVersion);
        try{operation.Write();CompleteSave(operation);}catch{AbandonSave(operation);throw;}
    }
}

/// <summary>Capture on the UI thread, Write on a worker, then CompleteSave on the UI thread.</summary>
public sealed class ProjectSaveOperation
{
    internal ProjectSession Owner {get;}
    public string Path {get;}
    public ProjectSnapshot Source {get;}
    public ProjectSnapshot Snapshot {get;}
    private int state;
    internal bool Written=>System.Threading.Volatile.Read(ref state)==2;
    internal bool Writing=>System.Threading.Volatile.Read(ref state)==1;
    internal ProjectSaveOperation(ProjectSession owner,string path,ProjectSnapshot source,ProjectSnapshot snapshot)
    {Owner=owner;Path=path;Source=source;Snapshot=snapshot;}
    internal void CancelBeforeWrite()
    {
        if(System.Threading.Interlocked.CompareExchange(ref state,4,0)==1)
            throw new InvalidOperationException("Wait for the file write to finish before abandoning it.");
    }
    public void Write()
    {
        if(System.Threading.Interlocked.CompareExchange(ref state,1,0)!=0)throw new InvalidOperationException("This save has already been started.");
        try{ProjectStorage.Save(Path,Snapshot);System.Threading.Volatile.Write(ref state,2);}
        catch{System.Threading.Volatile.Write(ref state,3);throw;}
    }
}

public static class ProjectStorage
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string Serialize(ProjectSnapshot project) => JsonSerializer.Serialize(PrepareForStorage(project), Options);

    /// <summary>One immutable format-version boundary for authoritative files and embedded recovery snapshots.</summary>
    internal static ProjectSnapshot PrepareForStorage(ProjectSnapshot project)
    {
        project.Validate();
        if(project.DocumentHistory is not null)project=project with {SchemaVersion=Math.Max(25,project.SchemaVersion)};
        if(project.DimensionCreationPreferences is not null || project.DeckCreationPreferences is not null || project.TieJoistPreferences is not null || !project.AxisLevelDisplays.IsEmpty || project.Joists.Any(j=>j.DrawnLengthPercent is not null) || project.Supports.Any(s=>s.DrawnLengthPercent is not null || s.ColumnDetail is not null || s.StartContinuation is not null || s.EndContinuation is not null || s.Curve is not null || s.WallDetail is not null || s.Intersection?.IntersectionIndex>0 || s.StartGrid?.IntersectionIndex>0 || s.EndGrid?.IntersectionIndex>0) || project.ReferenceSystems.Any(r=>r.Axes.Any(a=>a.Curve is not null)) || project.ConstructionLines.Any(l=>l.Curve is not null) || project.BridgingMaterialLibrary is not null || project.DeckSchedule is not null || project.Settings.CloudPreferences is not null || !project.ElementVisibility.IsEmpty || project.GridDimensions.Any(d=>d.CreationPreferencesCaptured || d.CreationPreferences is not null || d.LabelHeight is not null || d.LabelRotationDegrees is not null) || project.Annotations.Any(a=>a.DimensionPreferencesCaptured || a.DimensionPreferences is not null || !a.DimensionLineReferences.IsEmpty || a.IsLeaderPath || a.StartDeck is not null || a.EdgeOfDeck is not null || a.DeckZone is not null || a.DeckLabel is not null || a.DraftArc is not null || a.DraftRotationDegrees!=0 || a.CloudLayer is not null || !a.CloudVertices.IsEmpty || a.GroupEqualSpacing || a.DraftClosed || a.DraftLayer is not null || !a.DraftIntermediatePoints.IsEmpty || a.UsePieceMarkBars || !a.GroupBarOffsets.IsEmpty || a.BridgingDetail is not null) || project.Information.MarkDisplay!=ProjectMarkDisplay.Erection || project.Information.ListExport is not null || project.Information.JoistLengthAccuracyDenominator is not null)project=project with {SchemaVersion=Math.Max(25,project.SchemaVersion)};
        if(project.Supports.Any(s=>s.BeamDetail is {} b && (b.StudGlyph!=BeamStudGlyph.Legacy || b.StudSymbolRadius is not null)) || project.AutomaticMarking is not null || project.Catalog?.SchemaVersion>=3 || project.Joists.Any(j=>j.Placement is {} a && (a.Start.NormalOffset!=Length.Zero || a.End.NormalOffset!=Length.Zero)) || project.Annotations.Any(a=>BridgingDrawing.PatternCode(a).Length>0))project=project with {SchemaVersion=Math.Max(24,project.SchemaVersion)};
        if(project.Joists.Any(j=>j.BeamSlopeLink is not null || j.DesignMark is not null) || project.Supports.Any(s=>s.DesignMark is not null) || project.Annotations.Any(a=>a.UseNumericDepth || a.BridgingStyle?.AffectsPieceMarks==true))project=project with {SchemaVersion=Math.Max(22,project.SchemaVersion)};
        if(project.Supports.Any(s=>BeamWorkflows.HasWorkflow(s.BeamDetail)))project=project with {SchemaVersion=Math.Max(21,project.SchemaVersion)};
        if(project.EndDetailLibrary.Any(t=>t.SmartSection?.Rules is not null) || project.Supports.Any(s=>s.BeamDetail is not null))project=project with {SchemaVersion=Math.Max(20,project.SchemaVersion)};
        if(project.EndDetailLibrary.Any(t=>t.SmartSection is not null))project=project with {SchemaVersion=Math.Max(17,project.SchemaVersion)};
        if(project.EndDetailLibrary.Any(t=>t.SmartSection?.Basis is not null || t.SmartSection is not null && !new[]{"600","600a","600b","600c","600d","600e","607"}.Contains(t.ConditionCode)))project=project with {SchemaVersion=Math.Max(18,project.SchemaVersion)};
        if(project.EndDetailLibrary.Any(t=>t.Detail.SectionParameters is not null || t.SmartSection?.LH.SectionParameters is not null || SmartSections.IsGirder(t) || t.SmartSection is not null && int.TryParse(new string(t.ConditionCode.TakeWhile(char.IsDigit).ToArray()),out var code) && code>=608)
            || SeatConnections.Ends(project).Any(e=>e.End.SectionParameters is not null) || project.Supports.Any(s=>s.GirderDetail is {} g && (g.LeftSection is not null || g.RightSection is not null)))project=project with {SchemaVersion=Math.Max(19,project.SchemaVersion)};
        if(project.SchemaVersion<9) project=JoistGeometry.UpdateSkew(project);
        if (project.Catalog is not null || !project.Issues.IsEmpty || !project.Annotations.IsEmpty || project.Supports.Any(s => s.StartGrid is not null || s.EndGrid is not null || s.Kind == SupportKind.JoistGirder)
            || project.Joists.Any(j => j.Definition.Loads is not null || j.NonStandardAcceptance is not null || j.ReferenceSelection is not null || j.LabelOffset != default))
            project = project with { SchemaVersion = Math.Max(2,project.SchemaVersion) };
        if (project.Supports.Any(s => s.Label is not null || s.SectionWidth is not null || s.StartColumn is not null || s.EndColumn is not null)
            || project.Joists.Any(j => j.Label is not null || j.FollowLeftTemplate || j.FollowRightTemplate)
            || project.EndDetailLibrary.Any(t => t.ConditionCode.Length>0 || !t.ApplicableSupports.IsEmpty)
            || project.Annotations.Any(a => a.Kind == AnnotationKind.SupportDimensions || a.BridgingPlane != BridgingPlane.Unspecified || a.Division.Length>0))
            project = project with { SchemaVersion = Math.Max(3,project.SchemaVersion) };
        if(!project.Plans.IsEmpty || project.Annotations.Any(a=>a.IsSchedule)) project=project with {SchemaVersion=Math.Max(4,project.SchemaVersion)};
        if(project.Annotations.Any(a=>a.IsLinkedBridging)) project=project with {SchemaVersion=Math.Max(5,project.SchemaVersion)};
        if(project.Supports.Any(s=>s.GirderDetail is not null) || project.Annotations.Any(a=>a.Kind is AnnotationKind.GirderSchedule or AnnotationKind.GirderElevation)) project=project with {SchemaVersion=Math.Max(6,project.SchemaVersion)};
        if(project.Annotations.Any(a=>a.IsDetailMarkup)) project=project with {SchemaVersion=Math.Max(7,project.SchemaVersion)};
        if(project.Catalog?.SchemaVersion == 2 || project.Joists.Any(j=>j.Definition.TableInputs is not null)) project=project with {SchemaVersion=Math.Max(8,project.SchemaVersion)};
        if(project.Joists.Any(j=>j.Definition.SlopeGeometry is not null || j.Definition.EndSkew is not null || j.Placement is {} a && PlacementOperations.Resolve(a,project.Supports,j.PlanId) is var e && e.Start.X!=e.End.X && e.Start.Y!=e.End.Y)) project=project with {SchemaVersion=Math.Max(9,project.SchemaVersion)};
        if(SeatConnections.Ends(project).Any(e=>e.End.Connection is not null || e.End.DepthReference is not null) || project.EndDetailLibrary.Any(t=>t.Detail.Connection is not null || t.Detail.DepthReference is not null) || project.Annotations.Any(a=>a.Kind==AnnotationKind.SeatConnectionDiagram)) project=project with {SchemaVersion=Math.Max(10,project.SchemaVersion)};
        if(project.Joists.Any(j=>j.Definition.DesignationEvidence is not null) || project.Supports.Any(s=>s.DesignationEvidence is not null) || !project.ConstructionLines.IsEmpty || !project.HiddenDrawingLayers.IsEmpty || project.Supports.Any(s=>s.Intersection is not null) || project.ReferenceSystems.Any(s=>s.Axes.Any(a=>a.Transform!=PlanTransform.Identity))) project=project with {SchemaVersion=Math.Max(11,project.SchemaVersion)};
        if (project.GridDimensions.Any(d => d.TextOverride is not null) || project.Annotations.Any(a => a.DimensionTextOverride is not null)) project = project with { SchemaVersion = Math.Max(12, project.SchemaVersion) };
        if (project.Annotations.Any(a=>a.IsDraftPrimitive) || project.GridDimensions.Any(d=>d.LabelNormalOffset!=Length.Zero)) project=project with {SchemaVersion=Math.Max(13,project.SchemaVersion)};
        if (project.Information.AdditionalTitleBoxes > 0 || project.Information.OfficeAddress.Length > 0) project=project with {SchemaVersion=Math.Max(14,project.SchemaVersion)};
        if (project.Annotations.Any(a=>a.TextStyle is not null || a.UseDesignationBars)) project=project with {SchemaVersion=Math.Max(15,project.SchemaVersion)};
        if(project.Annotations.Any(a=>a.BridgingStyle is not null)) project=project with {SchemaVersion=Math.Max(16,project.SchemaVersion)};
        if(project.Annotations.Any(a=>a.BridgingReference is not null)) project=project with {SchemaVersion=Math.Max(23,project.SchemaVersion)};
        return project;
    }

    public static ProjectSnapshot Deserialize(string json)
    {
        var project = JsonSerializer.Deserialize<ProjectSnapshot>(json, Options)
            ?? throw new FormatException("Project document is empty.");
        project.Validate();
        if(project.SchemaVersion<9 && project.Joists.Any(j=>j.Placement is not null))
        {
            project=JoistGeometry.UpdateSkew(project);
            if(project.Joists.Any(j=>j.Definition.EndSkew is not null || j.Definition.SlopeGeometry is not null)) project=project with {SchemaVersion=9};
            project.Validate();
        }
        return project;
    }

    public static ProjectSnapshot Load(string path) => Deserialize(File.ReadAllText(path));

    public static void Save(string path, ProjectSnapshot project)
    {
        // Serialize/validate before touching the target. Stage on the same volume.
        var json = Serialize(project);
        var absolute = Path.GetFullPath(path);
        var temporary = absolute + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (var writer = new StreamWriter(stream, leaveOpen: true)) writer.Write(json);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, absolute, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}

internal static class ImmutableArraySearch
{
    internal static int FindIndex<T>(this ImmutableArray<T> source, Func<T, bool> predicate)
    {
        for (var i = 0; i < source.Length; i++) if (predicate(source[i])) return i;
        return -1;
    }
}
