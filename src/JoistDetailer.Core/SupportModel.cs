using System.Collections.Immutable;

namespace JoistDetailer.Core;

public enum SupportKind { Column, Beam, ConcreteWall, JoistGirder }

public readonly record struct PlanPoint(Length X, Length Y);

/// <summary>
/// Support geometry is stored in project inches. Columns are represented by a
/// point; beams and walls by a segment. Section data is descriptive until an
/// approved AISC catalogue is integrated.
/// </summary>
public sealed record SupportElement(
    Guid Id,
    string PlanId,
    string Name,
    SupportKind Kind,
    PlanPoint Start,
    PlanPoint End,
    string DivisionId,
    string? Section,
    Length? Thickness,
    decimal RotationDegrees)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public decimal? DrawnLengthPercent {get;init;}
    public DesignationEvidence? DesignationEvidence { get; init; }
    public IntersectionReference? Intersection { get; init; }
    public GirderDetail? GirderDetail { get; init; }
    public AutomaticMarkAssignment? GirderMark { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? DesignMark {get;init;}
    public GridAttachment? StartGrid { get; init; }
    public GridAttachment? EndGrid { get; init; }
    public ColumnLink? StartColumn { get; init; }
    public ColumnLink? EndColumn { get; init; }
    public MemberLabel? Label { get; init; }
    public Length? SectionWidth { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BeamDetail? BeamDetail { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public WallDetail? WallDetail {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CircularArc? Curve {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BeamContinuation? StartContinuation {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BeamContinuation? EndContinuation {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ColumnDetail? ColumnDetail {get;init;}
    /// <summary>Explicit override, otherwise the current cited source's drafting width.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public Length? DisplaySectionWidth => BeamWorkflows.Width(this);
    internal void Validate(HashSet<Guid> projectIds)
    {
        Label?.Validate();MemberDrawing.Validate(DrawnLengthPercent);
        if(DrawnLengthPercent is not null && Kind!=SupportKind.JoistGirder)throw new ArgumentException("This drawn-length field applies to joist girders; beams use their beam properties.");
        CurvedSupports.Validate(this);
        if(ColumnDetail is not null && Kind!=SupportKind.Column)throw new ArgumentException("Column elevations belong to a point column.");
        DesignMarks.ValidateLabel(DesignMark);
        if(DesignMark is not null && Kind!=SupportKind.JoistGirder)throw new ArgumentException("Design marks apply to joists and girders.");
        BeamDetail?.Validate();
        if(BeamDetail is not null && Kind!=SupportKind.Beam)throw new ArgumentException("Beam detail fields belong to beams.");
        if(WallDetail is not null && Kind!=SupportKind.ConcreteWall)throw new ArgumentException("Wall elevation fields belong to concrete walls.");
        if (SectionWidth is { Inches: <= 0 }) throw new ArgumentException("Section width must be positive when specified.");
        if (StartGrid is not null && StartColumn is not null || EndGrid is not null && EndColumn is not null || Kind == SupportKind.Column && (StartColumn is not null || EndColumn is not null)) throw new ArgumentException("An endpoint can follow either a grid or a column; columns cannot follow other columns.");
        if (Id == Guid.Empty || !projectIds.Add(Id))
            throw new ArgumentException("Every support must have a unique nonempty ID.");
        ArgumentException.ThrowIfNullOrWhiteSpace(PlanId);
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(DivisionId);
        if (!Enum.IsDefined(Kind)) throw new ArgumentException("Support contains an unknown kind.");
        if (RotationDegrees is < -360m or > 360m)
            throw new ArgumentOutOfRangeException(nameof(RotationDegrees), "Rotation must be between -360 and 360 degrees.");
        if (Kind == SupportKind.Column && Start != End)
            throw new ArgumentException("A column is located by one plan point.");
        if (Kind != SupportKind.Column && Start == End)
            throw new ArgumentException("A beam or wall requires two different plan points.");
        if (Kind == SupportKind.ConcreteWall && (Thickness is null || Thickness.Value.Inches <= 0))
            throw new ArgumentException("A concrete wall requires a positive thickness.");
        if (Thickness is not null && Thickness.Value.Inches <= 0)
            throw new ArgumentException("Support thickness must be positive when specified.");
    }
}

/// <summary>Exact normalized position from a support's start (0) to end (1).</summary>
public sealed record SupportAttachment(Guid SupportId, decimal Position)
{
    // Additive V9 format: station along the support plan segment. When present,
    // Position must be zero; old projects continue to use normalized Position.
    public Length? DistanceFromStart { get; init; }
    /// <summary>Signed perpendicular distance from the directed support centerline. Positive is left of Start→End; zero preserves legacy attachment geometry.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public Length NormalOffset { get; init; }

    internal void Validate()
    {
        if (SupportId == Guid.Empty) throw new ArgumentException("Select an attachment support.");
        if (Position is < 0m or > 1m)
            throw new ArgumentOutOfRangeException(nameof(Position), "Attachment position must be from 0% through 100%.");
        if (DistanceFromStart is { } distance && (distance.Inches < 0 || Position != 0))
            throw new ArgumentException("An exact support distance must be nonnegative and cannot also use a percentage.");
    }
}

public sealed record JoistPlacement(SupportAttachment Start, SupportAttachment End)
{
    internal void Validate(ImmutableArray<SupportElement> supports, string planId)
    {
        ArgumentNullException.ThrowIfNull(Start);
        ArgumentNullException.ThrowIfNull(End);
        Start.Validate(); End.Validate();
        if (Start.SupportId == End.SupportId)
            throw new ArgumentException("Joist ends must attach to two different supports.");
        var startSupport = supports.SingleOrDefault(s => s.Id == Start.SupportId)
            ?? throw new ArgumentException("Joist start support does not exist.");
        var endSupport = supports.SingleOrDefault(s => s.Id == End.SupportId)
            ?? throw new ArgumentException("Joist end support does not exist.");
        if (!string.Equals(startSupport.PlanId, planId, StringComparison.Ordinal)
            || !string.Equals(endSupport.PlanId, planId, StringComparison.Ordinal))
            throw new ArgumentException("Joist and attachment supports must belong to the same plan.");
        if (startSupport.Kind == SupportKind.Column && Start.Position != 0m)
            throw new ArgumentException("A column attachment position must be 0%.");
        if (endSupport.Kind == SupportKind.Column && End.Position != 0m)
            throw new ArgumentException("A column attachment position must be 0%.");
        _ = PlacementOperations.DeriveReferenceLength(this, supports, planId);
    }
}

public static class PlacementOperations
{
    public static PlanPoint AttachmentPoint(SupportElement support, SupportAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(support);
        ArgumentNullException.ThrowIfNull(attachment);
        attachment.Validate();
        if (support.Id != attachment.SupportId)
            throw new ArgumentException("Attachment does not reference the supplied support.");
        if (support.Kind == SupportKind.Column)
        {
            if (attachment.Position != 0m || attachment.DistanceFromStart is { Inches: not 0 } || attachment.NormalOffset != Length.Zero)
                throw new ArgumentException("A point column attachment requires zero position, station and normal offset.");
            return support.Start;
        }
        if(support.Curve is not null)return CurvedSupports.Attachment(support,attachment);
        var point = attachment.DistanceFromStart is { } distance
            ? JoistGeometry.AtStation(support.Start,support.End,distance)
            : new PlanPoint(
            support.Start.X + (support.End.X - support.Start.X) * attachment.Position,
            support.Start.Y + (support.End.Y - support.Start.Y) * attachment.Position);
        if (attachment.NormalOffset == Length.Zero) return point;
        var dx=support.End.X-support.Start.X;var dy=support.End.Y-support.Start.Y;
        if(dx==Length.Zero && dy==Length.Zero)throw new ArgumentException("A normal offset requires a support direction.");
        if(dx==Length.Zero)return new(point.X-attachment.NormalOffset*Math.Sign(dy.Inches),point.Y);
        if(dy==Length.Zero)return new(point.X,point.Y+attachment.NormalOffset*Math.Sign(dx.Inches));
        var (ux,uy)=DimensionGeometry.Unit(support.Start,support.End);
        return new(point.X+new Length(JoistGeometry.Round(-uy*attachment.NormalOffset.Inches)),
            point.Y+new Length(JoistGeometry.Round(ux*attachment.NormalOffset.Inches)));
    }

    public static SupportAttachment AtCoordinate(SupportElement support, Length coordinate)
    {
        if(support.Curve is not null)throw new ArgumentException("Use separate arc-length bearing stations for repeated joists on curved supports.");
        if (support.Kind == SupportKind.Column || support.Start == support.End)
            throw new ArgumentException("Select a beam or wall for repeated joist placement.");
        var horizontal = support.Start.Y == support.End.Y;
        if (!horizontal && support.Start.X != support.End.X)
            throw new NotSupportedException("Joist runs currently require horizontal or vertical bearing supports.");
        var start = horizontal ? support.Start.X : support.Start.Y;
        var end = horizontal ? support.End.X : support.End.Y;
        if (coordinate.Inches < Math.Min(start.Inches,end.Inches) || coordinate.Inches > Math.Max(start.Inches,end.Inches))
            throw new ArgumentException($"Joist coordinate falls outside support {support.Name}.");
        return new SupportAttachment(support.Id,0) { DistanceFromStart = new Length(decimal.Abs((coordinate-start).Inches)) };
    }

    public static (PlanPoint Start, PlanPoint End) Resolve(
        JoistPlacement placement, ImmutableArray<SupportElement> supports, string planId)
    {
        ArgumentNullException.ThrowIfNull(placement);
        var startSupport = supports.SingleOrDefault(s => s.Id == placement.Start.SupportId)
            ?? throw new KeyNotFoundException("Joist start support does not exist.");
        var endSupport = supports.SingleOrDefault(s => s.Id == placement.End.SupportId)
            ?? throw new KeyNotFoundException("Joist end support does not exist.");
        if (!string.Equals(startSupport.PlanId, planId, StringComparison.Ordinal)
            || !string.Equals(endSupport.PlanId, planId, StringComparison.Ordinal))
            throw new ArgumentException("Joist and attachment supports must belong to the same plan.");
        return (AttachmentPoint(startSupport, placement.Start), AttachmentPoint(endSupport, placement.End));
    }

    /// <summary>Plan-projected bearing distance; diagonal results use the documented V20 precision.</summary>
    public static Length DeriveReferenceLength(
        JoistPlacement placement, ImmutableArray<SupportElement> supports, string planId)
    {
        var points = Resolve(placement, supports, planId);
        if (points.Start == points.End) throw new ArgumentException("Joist attachment points must be different.");
        var distance=JoistGeometry.Distance(points.Start,points.End);
        if(distance.Inches<=0) throw new ArgumentException("Joist span is below the supported geometry precision.");
        return distance;
    }
}
