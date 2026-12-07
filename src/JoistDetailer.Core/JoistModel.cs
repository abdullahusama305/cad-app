using System.Collections.Immutable;

namespace JoistDetailer.Core;

public enum ReferenceLengthBasis { Unspecified, GridCenterToCenter, InsideWallFaces }

public sealed record EndDetail(
    Length TopExtension,
    string? SeatType = null,
    Length? Clearance = null,
    Length? BearingDepth = null,
    Length? SeatHole = null,
    Length? BottomChordExtension = null)
{
    public SeatConnection? Connection { get; init; }
    public SeatDepthReference? DepthReference { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SectionParameters? SectionParameters {get;init;}
    public void Validate() {Connection?.Validate(); SeatDepthReferences.Validate(DepthReference);SectionParameters?.Validate();}
}

public sealed record PieceNote(string Code, string ContentRevision);

/// <summary>
/// Currently modeled piece properties. Exact grouping preserves null versus zero;
/// engineering tolerances remain outside this model.
/// </summary>
public sealed record JoistDefinition(
    string Designation,
    Length ReferenceLength,
    ReferenceLengthBasis ReferenceBasis,
    EndDetail Left,
    EndDetail Right,
    string? Slope,
    ImmutableArray<PieceNote> Notes)
{
    public DesignationEvidence? DesignationEvidence { get; init; }
    public EndDetailTemplateReference? LeftTemplate { get; init; }
    public EndDetailTemplateReference? RightTemplate { get; init; }
    public JoistLoads? Loads { get; init; }
    public JoistTableInputs? TableInputs { get; init; }
    public JoistSlopeGeometry? SlopeGeometry { get; init; }
    public JoistEndSkew? EndSkew { get; init; }

    // Sample-observed horizontal-projection relationship, not a sloped cut length.
    public Length HorizontalOverallLength => ReferenceLength + Left.TopExtension + Right.TopExtension;

    internal bool MatchesRecordedProperties(JoistDefinition other) =>
        Designation == other.Designation && ReferenceLength == other.ReferenceLength
        && ReferenceBasis == other.ReferenceBasis && (Left with {DepthReference=null}) == (other.Left with {DepthReference=null}) && (Right with {DepthReference=null}) == (other.Right with {DepthReference=null})
        && LeftTemplate == other.LeftTemplate && RightTemplate == other.RightTemplate
        && SlopeGeometry == other.SlopeGeometry && EndSkew == other.EndSkew
        && Slope == other.Slope && Loads == other.Loads && TableInputs == other.TableInputs && Notes.SequenceEqual(other.Notes);

    internal void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Designation);
        ArgumentNullException.ThrowIfNull(Left);
        ArgumentNullException.ThrowIfNull(Right);
        Left.Validate(); Right.Validate();
        ValidateTemplateReference(LeftTemplate);
        ValidateTemplateReference(RightTemplate);
        SlopeGeometry?.Validate();
        Loads?.Validate();
        TableInputs?.Validate(ReferenceLength);
        if (!Enum.IsDefined(ReferenceBasis)) throw new ArgumentException("Unknown reference-length basis.");
        if (ReferenceLength.Inches <= 0 || HorizontalOverallLength.Inches <= 0)
            throw new ArgumentException("Reference and overall lengths must be positive.");
        if (Notes.IsDefault) throw new ArgumentException("Notes must be initialized.");
        foreach (var note in Notes)
        {
            ArgumentNullException.ThrowIfNull(note);
            ArgumentException.ThrowIfNullOrWhiteSpace(note.Code);
            ArgumentException.ThrowIfNullOrWhiteSpace(note.ContentRevision);
        }
    }

    private static void ValidateTemplateReference(EndDetailTemplateReference? reference)
    {
        if (reference is null) return;
        ArgumentException.ThrowIfNullOrWhiteSpace(reference.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(reference.Revision);
        if(reference.FaceDistance is {Inches:<0})throw new ArgumentException("Face distance must be nonnegative.");
    }
}

public sealed record JoistInstance(
    Guid Id, string PlanId, string SequenceId, string PieceMark, JoistDefinition Definition)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public decimal? DrawnLengthPercent {get;init;}

    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BeamSlopeLink? BeamSlopeLink {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? DesignMark {get;init;}
    public JoistPlacement? Placement { get; init; }
    public bool IsTieJoist { get; init; }
    public bool IsTemporaryMark { get; init; }
    public AutomaticMarkAssignment? AutomaticMark { get; init; }
    public NonStandardAcceptance? NonStandardAcceptance { get; init; }
    public CatalogSelection? ReferenceSelection { get; init; }
    public PlanPoint LabelOffset { get; init; }
    public MemberLabel? Label { get; init; }
    public bool FollowLeftTemplate { get; init; }
    public bool FollowRightTemplate { get; init; }
}

public sealed record ProjectSnapshot(
    int SchemaVersion, string ProjectName, ImmutableArray<JoistInstance> Joists)
{
    public const int CurrentSchemaVersion = 25;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ProjectDocumentHistory? DocumentHistory {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public AutomaticMarkingPolicy? AutomaticMarking {get;init;}
    public ImmutableArray<ConstructionLine> ConstructionLines { get; init; } = [];
    public ImmutableArray<string> HiddenDrawingLayers { get; init; } = [];
    public ImmutableArray<AxisLevelDisplay> AxisLevelDisplays {get;init;} = [];
    public ImmutableArray<ElementVisibilityOverride> ElementVisibility {get;init;} = [];
    public ImmutableArray<DrawingPlan> Plans { get; init; } = [];
    public ImmutableArray<ReferenceSystem> ReferenceSystems { get; init; } = [];
    public ImmutableArray<GridDimension> GridDimensions { get; init; } = [];
    public ImmutableArray<SupportElement> Supports { get; init; } = [];
    public ProjectSettings Settings { get; init; } = ProjectSettings.ProposedDefaults;
    public ImmutableArray<NoteDefinition> NoteLibrary { get; init; } = [];
    public ImmutableArray<EndDetailTemplate> EndDetailLibrary { get; init; } = [];
    public ProjectInformation Information { get; init; } = new();
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DeckSchedule? DeckSchedule {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TieJoistPreferences? TieJoistPreferences {get;init;}
    public DimensionCreationPreferences? DimensionCreationPreferences {get;init;}
    public DeckCreationPreferences? DeckCreationPreferences {get;init;}
    public EngineeringCatalog? Catalog { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BridgingMaterialLibrary? BridgingMaterialLibrary {get;init;}
    public ImmutableArray<DrawingIssue> Issues { get; init; } = [];
    public ImmutableArray<DrawingAnnotation> Annotations { get; init; } = [];

    public void Validate()
    {
        if (SchemaVersion is < 1 or > CurrentSchemaVersion)
            throw new NotSupportedException($"Unsupported project schema {SchemaVersion}.");
        ArgumentException.ThrowIfNullOrWhiteSpace(ProjectName);
        ArgumentNullException.ThrowIfNull(Information);
        Information.Validate();
        DocumentHistory?.Validate();
        TieJoistPreferences?.Validate(this);
        DeckCreationPreferences?.Validate();DimensionCreationPreferences?.Validate();
        AutomaticMarking?.Validate();
        DrawingVisibility.Validate(this);JoistDetailer.Core.AxisLevelDisplays.Validate(this);
        Catalog?.Validate();
        BridgingMaterialLibrary?.Validate();
        IssueHistory.Validate(Issues);
        ArgumentNullException.ThrowIfNull(Settings);
        Settings.Validate();
        if (Joists.IsDefault) throw new ArgumentException("Joists must be initialized.");
        var ids = new HashSet<Guid>();
        if(Plans.IsDefault) throw new ArgumentException("Plans must be initialized.");
        var planNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase); var sheetNumbers=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var plan in Plans) { ArgumentNullException.ThrowIfNull(plan); plan.Validate(this,ids); if(!planNames.Add(plan.Name) || plan.SheetNumber.Length>0 && !sheetNumbers.Add(plan.SheetNumber.Trim())) throw new ArgumentException("Plan names and nonempty sheet numbers must be unique."); }

        if (NoteLibrary.IsDefault) throw new ArgumentException("Note library must be initialized.");
        var noteVersions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var currentNoteCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var note in NoteLibrary)
        {
            ArgumentNullException.ThrowIfNull(note);
            note.Validate(ids);
            if (!noteVersions.Add(note.Code.Trim() + "\0" + note.Revision.Trim()))
                throw new ArgumentException($"Note {note.Code} revision {note.Revision} is duplicated.");
            if (note.IsCurrent && !currentNoteCodes.Add(note.Code.Trim()))
                throw new ArgumentException($"Note {note.Code} has more than one current revision.");
        }
        if (EndDetailLibrary.IsDefault) throw new ArgumentException("End-detail library must be initialized.");
        var endDetailVersions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var currentEndDetailNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var template in EndDetailLibrary)
        {
            ArgumentNullException.ThrowIfNull(template);
            template.Validate(ids);
            if (!endDetailVersions.Add(template.Name.Trim() + "\0" + template.Revision.Trim()))
                throw new ArgumentException($"End-detail template {template.Name} revision {template.Revision} is duplicated.");
            if (template.IsCurrent && !currentEndDetailNames.Add(template.Name.Trim()))
                throw new ArgumentException($"End-detail template {template.Name} has more than one current revision.");
        }
        if (Supports.IsDefault) throw new ArgumentException("Supports must be initialized.");
        var supportNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var support in Supports)
        {
            ArgumentNullException.ThrowIfNull(support);
            support.Validate(ids);
            BeamWorkflows.Validate(this,support);
            support.WallDetail?.Validate(this);support.ColumnDetail?.Validate(this);
            GirderDetailing.Validate(support,this);
            if (!supportNames.Add(support.PlanId.Trim() + "\0" + support.Name.Trim()))
                throw new ArgumentException($"Support name {support.Name} is duplicated in plan {support.PlanId}.");
        }
        foreach (var joist in Joists)
        {
            ArgumentNullException.ThrowIfNull(joist);
            if (joist.Id == Guid.Empty || !ids.Add(joist.Id))
                throw new ArgumentException("Every placed joist must have a unique nonempty ID.");
            ArgumentException.ThrowIfNullOrWhiteSpace(joist.PlanId);
            ArgumentException.ThrowIfNullOrWhiteSpace(joist.SequenceId);
            ArgumentException.ThrowIfNullOrWhiteSpace(joist.PieceMark);
            ArgumentNullException.ThrowIfNull(joist.Definition);
            joist.Definition.Validate();MemberDrawing.Validate(joist.DrawnLengthPercent); joist.Label?.Validate();
            DesignMarks.ValidateLabel(joist.DesignMark);
            if(joist.BeamSlopeLink is not null && BeamSlopeLinks.Update(this,joist).Definition.SlopeGeometry!=joist.Definition.SlopeGeometry)
                throw new ArgumentException($"Joist {joist.PieceMark} slope does not match its linked beam elevations.");
            foreach (var left in new[] { true,false })
            {
                var reference = left ? joist.Definition.LeftTemplate : joist.Definition.RightTemplate;
                var following = left ? joist.FollowLeftTemplate : joist.FollowRightTemplate;
                var template = EndDetailLibrary.FirstOrDefault(t => reference is not null && string.Equals(t.Name,reference.Name,StringComparison.OrdinalIgnoreCase) && t.Revision == reference.Revision);
                if (following && (template is null || !template.IsCurrent)) throw new ArgumentException("A following end must reference the current library revision.");
                if (template is not null && !EndDetailUpdates.Applicable(this,joist,template,left)) throw new ArgumentException($"Template {template.Name} does not apply to {joist.PieceMark}'s {(left ? "left" : "right")} support.");
            }
            if (joist.ReferenceSelection is { } selection)
            {
                foreach (var value in new[] { selection.CatalogId,selection.Edition,selection.SourcePage }) ArgumentException.ThrowIfNullOrWhiteSpace(value);
                if (selection.RecordedAt == default || selection.Fingerprint is null || selection.Fingerprint.Length != 64 || !selection.Fingerprint.All(Uri.IsHexDigit))
                    throw new ArgumentException("Invalid reference-selection provenance.");
            }
            if (joist.NonStandardAcceptance is { } acceptance)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(acceptance.Reviewer); ArgumentException.ThrowIfNullOrWhiteSpace(acceptance.Reason);
                if (acceptance.RecordedAt == default || acceptance.Fingerprint is null || acceptance.Fingerprint.Length != 64 || !acceptance.Fingerprint.All(Uri.IsHexDigit))
                    throw new ArgumentException("Invalid nonstandard acknowledgement.");
            }
            if (joist.AutomaticMark is { } stamp)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(stamp.PieceMark);
                if (stamp.Signature is null || stamp.Signature.Length != 64 || !stamp.Signature.All(Uri.IsHexDigit))
                    throw new ArgumentException("Invalid automatic-mark signature.");
                if (joist.IsTemporaryMark) throw new ArgumentException("A temporary mark cannot also be an automatic mark.");
            }
            ValidateEndAssignment(joist.PieceMark, "left", joist.Definition.Left,
                joist.Definition.LeftTemplate, EndDetailLibrary,joist.Definition.Designation);
            ValidateEndAssignment(joist.PieceMark, "right", joist.Definition.Right,
                joist.Definition.RightTemplate, EndDetailLibrary,joist.Definition.Designation);
            foreach (var assignment in joist.Definition.Notes)
                if (NoteLibraryOperations.Status(assignment, NoteLibrary) == NoteAssignmentStatus.Incompatible)
                    throw new ArgumentException($"Note {assignment.Code} revision {assignment.ContentRevision} cannot be assigned to a joist.");
            if (joist.Placement is not null)
            {
                joist.Placement.Validate(Supports, joist.PlanId);
                if (joist.Definition.EndSkew != JoistGeometry.DeriveSkew(joist.Placement, Supports, joist.PlanId, joist.Definition.SlopeGeometry is not null) && SchemaVersion >= 9)
                    throw new ArgumentException($"Placed joist {joist.PieceMark} end skew does not match its support geometry.");
                var derived = PlacementOperations.DeriveReferenceLength(joist.Placement, Supports, joist.PlanId);
                if (derived != joist.Definition.ReferenceLength)
                    throw new ArgumentException($"Placed joist {joist.PieceMark} reference length does not match its support geometry.");
            }
        }
        if (ReferenceSystems.IsDefault) throw new ArgumentException("Reference systems must be initialized.");
        var systemNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var system in ReferenceSystems)
        {
            ArgumentNullException.ThrowIfNull(system);
            system.Validate(ids);
            if (!systemNames.Add(system.Name.Trim()))
                throw new ArgumentException($"Reference system name {system.Name} is duplicated.");
        }
        DraftingReferences.Validate(this,ids);
        if (GridDimensions.IsDefault) throw new ArgumentException("Grid dimensions must be initialized.");
        foreach (var dimension in GridDimensions)
        {
            ArgumentNullException.ThrowIfNull(dimension);
            var system = ReferenceSystems.SingleOrDefault(s => s.Id == dimension.ReferenceSystemId)
                ?? throw new ArgumentException("Grid dimension reference system does not exist.");
            dimension.Validate(system, ids);
        }
        foreach (var support in Supports)
        {
            if (support.StartColumn is { } sc && sc.Resolve(Supports,support.PlanId) != support.Start || support.EndColumn is { } ec && ec.Resolve(Supports,support.PlanId) != support.End) throw new ArgumentException("Support coordinates disagree with linked columns. Detach before editing the endpoint manually.");
            if (support.StartGrid is { } start && start.Resolve(this) != support.Start
                || support.EndGrid is { } end && (support.Kind == SupportKind.Column || end.Resolve(this) != support.End))
                throw new ArgumentException("Support grid attachment does not match its coordinates. Detach it before editing coordinates manually.");
        }
        BeamContinuations.Validate(this);
        if (Annotations.IsDefault) throw new ArgumentException("Drawing annotations must be initialized.");
        foreach (var annotation in Annotations) { ArgumentNullException.ThrowIfNull(annotation); annotation.Validate(this,ids); }
        DeckSchedules.Validate(DeckSchedule,ids);
        if((DeckSchedule?.Pages??[]).SelectMany(page=>page.Bundles).Any(b=>b.SourceZoneId is {} owner&&!Annotations.Any(a=>a.Id==owner&&a.Kind==AnnotationKind.DeckZone)))throw new ArgumentException("A generated deck bundle references a missing zone.");
    }

    private static void ValidateEndAssignment(string mark, string side, EndDetail detail,
        EndDetailTemplateReference? reference, ImmutableArray<EndDetailTemplate> library,string designation)
    {
        if (EndDetailLibraryOperations.Status(detail, reference, library,designation) == EndDetailAssignmentStatus.Mismatched)
            throw new ArgumentException($"Joist {mark} {side} end values do not match its assigned template revision.");
    }
}

public sealed record BomRow(
    string PieceMark, int Quantity, JoistDefinition Definition,
    ImmutableSortedDictionary<string, int> ByPlan,
    ImmutableSortedDictionary<string, int> BySequence)
{
    public bool IsTieJoist { get; init; }
    public bool HasMarkConflict { get; init; }
    public bool HasStaleMark { get; init; }
    public bool HasTemporaryMark { get; init; }
    public bool HasIssuedConflict { get; init; }
    public bool NeedsRemark => HasMarkConflict || HasStaleMark || HasTemporaryMark || HasIssuedConflict;
}

public static class BomProjection
{
    /// <summary>Export requires consistent marks and up-to-date automatic assignments.</summary>
    public static ImmutableArray<BomRow> Build(ProjectSnapshot project)
    {
        var rows = BuildDraft(project);
        var pending = rows.FirstOrDefault(r => r.NeedsRemark);
        if (pending is not null)
            throw new InvalidOperationException($"Piece mark {pending.PieceMark} needs re-marking (changed properties, conflicting definitions or temporary mark). Use Tools → Joist piece marker before exporting.");
        return rows;
    }

    /// <summary>Keep differing definitions visible as separate draft rows until re-marking, as in the walkthrough.</summary>
    public static ImmutableArray<BomRow> BuildDraft(ProjectSnapshot project)
    {
        project.Validate();
        return BuildRows(project);
    }
    internal static ImmutableArray<BomRow> BuildRows(ProjectSnapshot project)
    {
        return project.Joists.GroupBy(j => j.PieceMark, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .SelectMany(group =>
            {
                var pieces = group.GroupBy(j=>PieceIdentity.Signature(j,project)).ToArray();
                return pieces.Select(piece => new BomRow(group.Key, piece.Count(), piece.First().Definition,
                    piece.GroupBy(j => j.PlanId).ToImmutableSortedDictionary(g => g.Key, g => g.Count()),
                    piece.GroupBy(j => j.SequenceId).ToImmutableSortedDictionary(g => g.Key, g => g.Count()))
                {
                    IsTieJoist = piece.First().IsTieJoist, HasMarkConflict = pieces.Length > 1 || project.Supports.Concat(GirderDetailing.Issued(project)).Any(s=>string.Equals(s.GirderMark?.PieceMark,group.Key,StringComparison.OrdinalIgnoreCase)),
                    HasStaleMark = piece.Any(j=>PieceIdentity.IsStale(j,project)), HasTemporaryMark = piece.Any(j => j.IsTemporaryMark),
                    HasIssuedConflict = IssueHistory.Conflicts(project,group.Key,piece.Key)
                });
            }).ToImmutableArray();
    }
}
