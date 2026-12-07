using System.Collections.Immutable;

namespace JoistDetailer.Core;

public enum AnnotationKind { Note, Equipment, Opening, HorizontalBridging, CrossBridging, UpliftBridging, MemberDimensions, GroupMark, RevisionCloud, SupportDimensions, NoteSchedule, EndDetailSchedule, JoistSchedule, GirderSchedule, GirderElevation, LeaderNote, DetailCallout, PointDimension, JoistEndDiagram, SeatConnectionDiagram, DraftLine, DraftRectangle, DraftEllipse, DraftPoint, AngularDimension, WallThicknessDimension, LinkedLinearDimension, PersonalizedOffset, ManualDeckLabel, DraftArc, DeckZone, StartDeck, EdgeOfDeck }
public enum BridgingPlane { Unspecified, Top, Bottom, Both }
public sealed record DrawingAnnotation(Guid Id,string Plan,AnnotationKind Kind,PlanPoint Start,PlanPoint End,string Text,
    string Material,int Quantity,decimal? WeightPounds,ImmutableArray<Guid> Members)
{
    public DimensionCreationPreferences? DimensionPreferences {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool DimensionPreferencesCaptured {get;init;}
    public StartDeckData? StartDeck {get;init;}
    public EdgeOfDeckData? EdgeOfDeck {get;init;}
    public DeckZoneData? DeckZone {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DeckLabelData? DeckLabel {get;init;}
    public ImmutableArray<DrawingLineReference> DimensionLineReferences {get;init;} = [];
    public bool IsLinkedDimension => LinkedDimensions.IsKind(Kind);
    public ImmutableArray<PlanPoint> LeaderPoints {get;init;}=[];
    public bool IsLeaderPath=>!LeaderPoints.IsDefaultOrEmpty;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PersonalizedOffsetData? PersonalizedOffset {get;init;}
    public ImmutableArray<DrawingAnchor> DetailAnchors { get; init; } = [];
    public Length DetailTextHeight { get; init; } = new(6);
    public string DetailNumber { get; init; } = "";
    public string SheetReference { get; init; } = "";
    public bool ShowMemberSummary { get; init; } = true;
    public DimensionDirection DimensionDirection { get; init; }
    public string? DimensionTextOverride { get; init; }
    public decimal? LinearDimensionAngleDegrees {get;init;}
    public PlanPoint? LinearDimensionFreeStart {get;init;}
    public bool IsDraftPrimitive => DraftPrimitives.IsKind(Kind);
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CircularArc? DraftArc {get;init;}
    public ImmutableArray<PlanPoint> DraftIntermediatePoints {get;init;}=[];
    public bool DraftClosed {get;init;}
    public string? DraftLayer {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public decimal DraftRotationDegrees {get;init;}
    public Length PointDiameter {get;init;} = new(6);
    public bool ConnectionAtStart {get;init;} = true;
    public bool IsDetailMarkup => Kind is AnnotationKind.LeaderNote or AnnotationKind.DetailCallout or AnnotationKind.PointDimension or AnnotationKind.JoistEndDiagram or AnnotationKind.SeatConnectionDiagram;
    public ImmutableArray<Length> BridgingStations { get; init; } = [];
    public bool IsLinkedBridging => IsBridging && !Members.IsDefaultOrEmpty;
    public bool IsSchedule => Kind is AnnotationKind.NoteSchedule or AnnotationKind.EndDetailSchedule or AnnotationKind.JoistSchedule or AnnotationKind.GirderSchedule;
    public bool IncludeTypicalNotes { get; init; } = true;
    public Length ScheduleWidth { get; init; } = new(400);
    public Length ScheduleTextHeight { get; init; } = new(6);
    public BridgingPlane BridgingPlane { get; init; }
    public string Division { get; init; } = "";
    public decimal TextRotationDegrees { get; init; }
    public BridgingDrawingStyle? BridgingStyle {get;init;}
    public BridgingPlanReference? BridgingReference {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BridgingDetailProperties? BridgingDetail {get;init;}
    public DrawingTextStyle? TextStyle { get; init; }
    public bool UseDesignationBars { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool GroupEqualSpacing {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool UsePieceMarkBars { get; init; }
    public ImmutableArray<GroupBarMemberOffset> GroupBarOffsets {get;init;} = [];
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool UseNumericDepth { get; init; }
    public ImmutableArray<PlanPoint> CloudVertices {get;init;}=[];
    public string? CloudLayer {get;init;}
    public Length CloudArcSpan { get; init; } = new(24);
    public string Layer => CloudLayer ?? DraftLayer ?? (UseDesignationBars ? "MEMBER_LABELS" : TextStyle?.Layer ?? (Kind switch { AnnotationKind.Opening => "OPENINGS",AnnotationKind.Equipment or AnnotationKind.DraftLine or AnnotationKind.DraftRectangle or AnnotationKind.DraftEllipse or AnnotationKind.DraftPoint or AnnotationKind.DraftArc => "DETAILS",
        AnnotationKind.DeckZone or AnnotationKind.StartDeck or AnnotationKind.EdgeOfDeck => "DECK", AnnotationKind.HorizontalBridging or AnnotationKind.CrossBridging or AnnotationKind.UpliftBridging => "BRIDGING",
        AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions or AnnotationKind.PointDimension or AnnotationKind.AngularDimension or AnnotationKind.WallThicknessDimension or AnnotationKind.LinkedLinearDimension or AnnotationKind.PersonalizedOffset => "DIMENSIONS",_ => "TEXT" }));
    public bool IsBridging => Kind is AnnotationKind.HorizontalBridging or AnnotationKind.CrossBridging or AnnotationKind.UpliftBridging;
    internal void Validate(ProjectSnapshot project,HashSet<Guid> ids)
    {
        DimensionPreferences?.Validate();if(DimensionPreferences is not null && !JoistDetailer.Core.DimensionPreferences.Applies(Kind))throw new ArgumentException("Dimension preferences apply only to dimension annotations.");
        if(DraftLayer is not null && (!IsDraftPrimitive || !project.Settings.Layers.Any(l=>l.Name==DraftLayer)))throw new ArgumentException("Choose an existing drawing layer for this primitive.");
        if(DraftArc is not null && Kind!=AnnotationKind.DraftArc)throw new ArgumentException("Circular geometry belongs to an arc primitive.");
        if(Kind!=AnnotationKind.LinkedLinearDimension && (LinearDimensionFreeStart is not null || LinearDimensionAngleDegrees is not null && Kind!=AnnotationKind.PointDimension))throw new ArgumentException("Linear dimension tracking fields belong only to continued or rotated point dimensions.");
        if(LinearDimensionAngleDegrees is <-360 or >360 || Kind==AnnotationKind.PointDimension && LinearDimensionAngleDegrees is not null && DimensionDirection==DimensionDirection.Aligned)throw new ArgumentException("Projected point dimensions need a tracking angle from -360 to 360 degrees; aligned dimensions follow their two anchors.");
        if(CloudVertices.IsDefault || Kind!=AnnotationKind.RevisionCloud && (!CloudVertices.IsEmpty || CloudLayer is not null) || CloudLayer is not null && !project.Settings.Layers.Any(l=>l.Name==CloudLayer))throw new ArgumentException("Cloud outlines/layers belong to revision clouds and must use an existing layer.");
        BridgingStyle?.Validate(this);
        BridgingReferences.Validate(BridgingReference,this);
        BridgingDetail?.Validate(this);
        if(GroupEqualSpacing && Kind is not (AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions))throw new ArgumentException("Equal-spacing grouping applies only to member spacing dimensions.");
        if (UseDesignationBars && Kind != AnnotationKind.GroupMark) throw new ArgumentException("Designation bars require a group annotation.");
        if (UseNumericDepth && !UseDesignationBars) throw new ArgumentException("Numeric depth requires a designation bar.");
        if(UsePieceMarkBars && (!UseDesignationBars || UseNumericDepth))throw new ArgumentException("Piece mark bars require the bar mode without numeric depth.");
        if(GroupBarOffsets.IsDefault || !UseDesignationBars && !GroupBarOffsets.IsEmpty || GroupBarOffsets.Select(o=>o.MemberId).Distinct().Count()!=GroupBarOffsets.Length || GroupBarOffsets.Any(o=>!Members.Contains(o.MemberId)))throw new ArgumentException("Bar positions must uniquely reference members of this styled bar.");
        if (TextStyle is not null)
        {
            if (Kind is not (AnnotationKind.Note or AnnotationKind.GroupMark) && !IsLeaderPath) throw new ArgumentException("Text style applies to text, group bars or continuous leaders.");
            TextStyle.Validate(project);
            if (Kind == AnnotationKind.Note) DrawingTextStyle.ValidateText(Text);
        }
        DimensionText.Validate(DimensionTextOverride);
        if (DimensionTextOverride is not null && Kind is not (AnnotationKind.PointDimension or AnnotationKind.LinkedLinearDimension))
            throw new ArgumentException("Custom dimension text applies only to a point dimension.");
        if (Id == Guid.Empty || !ids.Add(Id) || !Enum.IsDefined(Kind)) throw new ArgumentException("Invalid drawing annotation ID/type.");
        ArgumentException.ThrowIfNullOrWhiteSpace(Plan); ArgumentNullException.ThrowIfNull(Text); ArgumentNullException.ThrowIfNull(Material);
        if (TextRotationDegrees is < -360 or > 360 || CloudArcSpan.Inches <= 0) throw new ArgumentException("Text rotation must be -360 to 360 degrees and cloud arc span must be positive.");
        ArgumentNullException.ThrowIfNull(Division);
        if (!Enum.IsDefined(BridgingPlane) || !IsBridging && BridgingPlane != BridgingPlane.Unspecified) throw new ArgumentException("Bridging plane applies only to bridging annotations.");
        if (Quantity < 1 || WeightPounds < 0 || Members.IsDefault) throw new ArgumentException("Annotation quantity must be positive; weight must be nonnegative.");
        if (Members.Distinct().Count() != Members.Length) throw new ArgumentException("Repeated member reference.");
        if(LeaderPoints.IsDefault || !LeaderPoints.IsEmpty && Kind!=AnnotationKind.LeaderNote)throw new ArgumentException("Leader points apply only to continuous leader annotations.");
        if(IsLeaderPath){LeaderPaths.Validate(project,this);return;}
        if(PersonalizedOffset is not null && Kind!=AnnotationKind.PersonalizedOffset)throw new ArgumentException("Personalized text and distance apply only to personalized offset dimensions.");
        if(DimensionLineReferences.IsDefault || !IsLinkedDimension && !DimensionLineReferences.IsEmpty)throw new ArgumentException("Line references apply only to linked dimensions.");
        if(Kind is AnnotationKind.StartDeck or AnnotationKind.EdgeOfDeck){DeckDrafting.Validate(project,this);return;}
        if(StartDeck is not null || EdgeOfDeck is not null)throw new ArgumentException("Deck symbols need their matching annotation kind.");
        if(Kind==AnnotationKind.DeckZone){DeckZones.Validate(project,this);return;}
        if(DeckZone is not null)throw new ArgumentException("Deck zone data belongs to deck zone annotations.");
        if(Kind==AnnotationKind.ManualDeckLabel){DeckLabels.Validate(project,this);return;}
        if(DeckLabel is not null)throw new ArgumentException("Deck data applies only to manual deck labels.");
        if(IsLinkedDimension){LinkedDimensions.Validate(project,this);return;}
        if(DetailAnchors.IsDefault || !IsDetailMarkup && !DetailAnchors.IsEmpty) throw new ArgumentException("Point references apply only to detail markup.");
        if(DraftIntermediatePoints.IsDefault || Kind!=AnnotationKind.DraftLine && (!DraftIntermediatePoints.IsEmpty || DraftClosed))throw new ArgumentException("Only lines have intermediate vertices or a Closed option.");
        if(IsDraftPrimitive) {DraftPrimitives.Validate(this); return;}
        if(IsDetailMarkup) {DetailMarkup.Validate(project,this); return;}
        if(BridgingStations.IsDefault || !IsLinkedBridging && !BridgingStations.IsEmpty) throw new ArgumentException("Stations apply only to linked bridging rows.");
        if(IsLinkedBridging) { ArgumentException.ThrowIfNullOrWhiteSpace(Text); ArgumentException.ThrowIfNullOrWhiteSpace(Material); _=LinkedBridging.Points(project,this); return; }
        if(Kind==AnnotationKind.GirderElevation) {if(TextRotationDegrees!=0) throw new ArgumentException("Girder reference diagrams do not support text rotation."); _=GirderDrawing.Elevation(project,this); return;}
        if(IsSchedule)
        {
            if(Members.Length!=0 || TextRotationDegrees!=0) throw new ArgumentException("Schedules use all matching plan records and cannot have member links or text rotation.");
            if(ScheduleTextHeight.Inches<1 || ScheduleTextHeight.Inches>120 || ScheduleWidth.Inches<ScheduleTextHeight.Inches*20 || ScheduleWidth.Inches>10000) throw new ArgumentException("Schedule text must be 1–120 inches high; width must be at least 20 text heights and at most 10,000 inches.");
            _=Geometry(project); return;
        }
        if (Kind is AnnotationKind.MemberDimensions or AnnotationKind.GroupMark or AnnotationKind.SupportDimensions)
        {
            if (Members.Length < 2) throw new ArgumentException("Select at least two parallel members for dimensions or a group bar.");
            foreach (var id in Members)
                if (!project.Supports.Any(s => s.Id == id && s.PlanId == Plan && s.Kind != SupportKind.Column) && !project.Joists.Any(j => j.Id == id && j.PlanId == Plan && j.Placement is not null))
                    throw new ArgumentException("An annotation references a missing/unplaced member or another plan. Remove the annotation before deleting its members.");
            _ = Geometry(project);
        }
        else
        {
            if (Members.Length != 0) throw new ArgumentException("This annotation cannot reference members.");
            if(Kind!=AnnotationKind.RevisionCloud || CloudVertices.IsEmpty)ArgumentException.ThrowIfNullOrWhiteSpace(Text);
            if (IsBridging) { ArgumentException.ThrowIfNullOrWhiteSpace(Material); if (Start == End) throw new ArgumentException("Bridging requires two distinct plan points."); }
            if ((Kind is AnnotationKind.Equipment or AnnotationKind.Opening || Kind==AnnotationKind.RevisionCloud && CloudVertices.IsEmpty) && (Start.X == End.X || Start.Y == End.Y)) throw new ArgumentException("Rectangle width and height must be nonzero.");
            if (Kind == AnnotationKind.RevisionCloud) _ = Geometry(project);
        }
    }
    public AnnotationGeometry Geometry(ProjectSnapshot project)=>JoistDetailer.Core.DimensionPreferences.Format(this,RawGeometry(project));
    private AnnotationGeometry RawGeometry(ProjectSnapshot project)
    {
        if(Kind is AnnotationKind.StartDeck or AnnotationKind.EdgeOfDeck)return DeckDrafting.Geometry(project,this);
        if(Kind==AnnotationKind.DeckZone)return DeckZones.Geometry(project,this);
        if(IsLeaderPath)return LeaderPaths.Geometry(this);
        if(Kind==AnnotationKind.RevisionCloud && !CloudVertices.IsEmpty)return RevisionCloudGeometry.Geometry(this);
        if(Kind==AnnotationKind.ManualDeckLabel)return DeckLabels.Geometry(project,this);
        if(IsLinkedDimension)return LinkedDimensions.Geometry(project,this);
        if(BridgingStyle is not null) return BridgingDrawing.Geometry(project,this);
        if(UseDesignationBars) return DesignationBars.Geometry(project,this);
        if(Kind==AnnotationKind.Note && TextStyle is {} style) return new([], [new(Start,Text,TextRotationDegrees) {TextHeight=style.Height,Style=style}], []);
        if(IsDraftPrimitive) return DraftPrimitives.Geometry(this);
        if(IsDetailMarkup) return DetailMarkup.Geometry(project,this);
        if(IsSchedule) return DrawingSchedules.Geometry(project,this);
        if(Kind==AnnotationKind.GirderElevation) return GirderDrawing.Elevation(project,this);
        if(IsLinkedBridging)
        {
            var points=LinkedBridging.Points(project,this);
            var free=this with {Members=[],BridgingStations=[],Start=points[0],End=points[^1]};
            var geometry=free.Geometry(project);
            return geometry with {Lines=points.Zip(points.Skip(1),(a,b)=>new DraftSegment(a,b)).ToImmutableArray()};
        }
        var lines = ImmutableArray.CreateBuilder<DraftSegment>(); var labels = ImmutableArray.CreateBuilder<DraftLabel>(); var dims = ImmutableArray.CreateBuilder<DraftDimension>(); var arcs = ImmutableArray.CreateBuilder<DraftArc>();
        if (Kind is AnnotationKind.MemberDimensions or AnnotationKind.GroupMark or AnnotationKind.SupportDimensions)
        {
            var members=project.Joists.Where(j=>Members.Contains(j.Id)).ToArray();
            var pairs=Members.Select(id=>project.Supports.FirstOrDefault(s=>s.Id==id) is {} s?(Start:s.Start,End:s.End):PlacementOperations.Resolve(members.Single(j=>j.Id==id).Placement!,project.Supports,Plan)).ToArray();
            var layout=DimensionGeometry.Parallel(pairs,Start);var stations=layout.Stations;
            PlanPoint At(Length station)=>layout.At(station);
            if (Kind is AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions)
                dims.AddRange(SpacingDimensions.Geometry(project,this,pairs));
            else
            {
                lines.Add(new(At(stations[0]),At(stations[^1])));
                var groups = members.GroupBy(j => j.PieceMark).OrderBy(g => g.Key,StringComparer.Ordinal);
                // Group text is derived on every render/export so re-marking cannot leave old labels behind.
                var groupText=new System.Text.StringBuilder();var bold=ImmutableArray.CreateBuilder<DraftTextRange>();
                foreach(var group in groups)
                {
                    if(groupText.Length>0)groupText.Append("; ");var prefix=$"{group.Count()} - {group.Key}";
                    bold.Add(new(groupText.Length,prefix.Length));groupText.Append(prefix).Append(" (").Append(ApprovedDesignations.Normalize(group.First().Definition.Designation)).Append(')');
                }
                foreach(var group in project.Supports.Where(s=>Members.Contains(s.Id)).GroupBy(s=>s.Section is {} section?ApprovedDesignations.Normalize(section):null))
                {if(groupText.Length>0)groupText.Append("; ");groupText.Append($"{group.Count()} - {group.Key ?? "UNASSIGNED"}");}
                labels.Add(new(At(stations[0]*.5m+stations[^1]*.5m),groupText.ToString()){Style=TextStyle,TextHeight=TextStyle?.Height,BoldRanges=TextStyle is null?bold.ToImmutable():[]});
            }
        }
        else
        {
            if (Kind is AnnotationKind.Equipment or AnnotationKind.Opening)
            {
                var a = new PlanPoint(End.X,Start.Y); var b = new PlanPoint(Start.X,End.Y);
                lines.Add(new(Start,a)); lines.Add(new(a,End)); lines.Add(new(End,b)); lines.Add(new(b,Start));
            }
            else if (IsBridging) lines.Add(new(Start,End));
            else if (Kind == AnnotationKind.RevisionCloud)
            {
                var minX = new Length(Math.Min(Start.X.Inches,End.X.Inches)); var maxX = new Length(Math.Max(Start.X.Inches,End.X.Inches));
                var minY = new Length(Math.Min(Start.Y.Inches,End.Y.Inches)); var maxY = new Length(Math.Max(Start.Y.Inches,End.Y.Inches));
                void Edge(Length from,Length to,Length fixedCoordinate,bool horizontal,decimal angle)
                {
                    while (from.Inches < to.Inches)
                    {
                        if (arcs.Count >= 2048) throw new ArgumentException("Revision cloud exceeds 2048 arcs. Increase its arc span.");
                        var step = new Length(Math.Min(CloudArcSpan.Inches,(to-from).Inches)); var radius = step*.5m;
                        arcs.Add(new(horizontal ? new(from+radius,fixedCoordinate) : new(fixedCoordinate,from+radius),radius,angle,angle+180));
                        from += step;
                    }
                }
                Edge(minX,maxX,minY,true,180); Edge(minX,maxX,maxY,true,0);
                Edge(minY,maxY,minX,false,90); Edge(minY,maxY,maxX,false,270);
            }
            labels.Add(new(Start,Text+(IsBridging ? $" | {Kind} | {Material} | Qty {Quantity}"+(BridgingPlane != BridgingPlane.Unspecified ? " | "+BridgingPlane : "")+(Division.Length>0 ? " | Div "+Division : "") : "")+(WeightPounds is { } w ? $" | {w} lb" : "")));
        }
        return new(lines.ToImmutable(),labels.Select(l => l with { RotationDegrees = TextRotationDegrees }).ToImmutableArray(),dims.ToImmutable()) { Arcs = arcs.ToImmutable() };
    }
}
public sealed record DraftSegment(PlanPoint Start,PlanPoint End)
{ public string? StyleLayer { get; init; } }
public sealed record DraftLabel(PlanPoint At,string Text,decimal RotationDegrees = 0)
{ public Length? TextHeight { get; init; } public DrawingTextStyle? Style { get; init; }
  public ImmutableArray<DraftTextRange> BoldRanges {get;init;}=[]; }
public sealed record DraftTriangle(PlanPoint A,PlanPoint B,PlanPoint C);
public sealed record DraftArc(PlanPoint Center,Length Radius,decimal StartDegrees,decimal EndDegrees);
public sealed record DraftDimension(PlanPoint Start,PlanPoint End,Length Measurement)
{ public PlanPoint? FirstOrigin {get;init;} public PlanPoint? SecondOrigin {get;init;} public string? TextOverride {get;init;}
  public string DisplayText => TextOverride ?? Measurement.ToArchitecturalExact(); }
public sealed record AnnotationGeometry(ImmutableArray<DraftSegment> Lines,ImmutableArray<DraftLabel> Labels,ImmutableArray<DraftDimension> Dimensions)
{ public ImmutableArray<DraftTriangle> Triangles { get; init; } = [];
  public ImmutableArray<DraftArc> Arcs { get; init; } = [];
  public ImmutableArray<DraftEllipse> Ellipses {get;init;} = [];
  public ImmutableArray<DraftDot> Dots {get;init;} = []; }
