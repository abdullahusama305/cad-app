using System.Collections.Immutable;

namespace JoistDetailer.Core;

/// <summary>
/// X axes have a fixed X coordinate and extend along Y. Y axes have a fixed Y
/// coordinate and extend along X. Coordinates are stored in project inches.
/// </summary>
public enum GridAxisFamily { X, Y }
public enum GridBubblePlacement { None, Start, End, Both }
public enum GridAxisDisplayState { Visible, Hidden, Invisible }
public enum OffsetDirection { Positive = 1, Negative = -1 }

public sealed record GridAxis(
    Guid Id,
    string Name,
    GridAxisFamily Family,
    Length Coordinate,
    Length Start,
    Length End,
    GridBubblePlacement Bubbles,
    GridAxisDisplayState State)
{
    public PlanTransform Transform { get; init; } = PlanTransform.Identity;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CircularArc? Curve {get;init;}
    // Drawing annotation offsets only; the measured axis coordinate is unchanged.
    public PlanPoint StartBubbleOffset { get; init; }
    public PlanPoint EndBubbleOffset { get; init; }

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Transform);
        if(Transform.Degrees<0 || Transform.Degrees>=360)throw new ArgumentException("Grid orientation must be normalized to 0–360 degrees.");
        if(Curve is {} curve){curve.Validate();if(Coordinate!=Length.Zero || Start!=Length.Zero || End!=curve.Length)throw new ArgumentException("Curved axis extents are its arc length. Edit its center, radius and angles with Arc Properties.");}
        if (Id == Guid.Empty) throw new ArgumentException("Every grid axis must have a nonempty ID.");
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        if (!Enum.IsDefined(Family) || !Enum.IsDefined(Bubbles) || !Enum.IsDefined(State))
            throw new ArgumentException("Grid axis contains an unknown option.");
        if (End.Inches <= Start.Inches)
            throw new ArgumentException($"Grid axis {Name} must have an end greater than its start.");
    }
}

public sealed record ReferenceSystem(
    Guid Id,
    string Name,
    Length OriginX,
    Length OriginY,
    ImmutableArray<GridAxis> Axes)
{
    internal void Validate(HashSet<Guid> projectIds)
    {
        if (Id == Guid.Empty || !projectIds.Add(Id))
            throw new ArgumentException("Every reference system must have a unique nonempty ID.");
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        if (Axes.IsDefault) throw new ArgumentException($"Axes for reference system {Name} must be initialized.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var axis in Axes)
        {
            ArgumentNullException.ThrowIfNull(axis);
            axis.Validate();
            if (!projectIds.Add(axis.Id)) throw new ArgumentException("Every grid axis must have a project-wide unique ID.");
            if (!names.Add(axis.Name.Trim()))
                throw new ArgumentException($"Grid name {axis.Name} is duplicated in reference system {Name}.");
        }
    }
}

/// <summary>
/// A grid dimension references two stable, parallel axis IDs. For X axes the
/// dimension line has a fixed Y coordinate; for Y axes it has a fixed X
/// coordinate. The label offset is measured along the dimension line from its
/// midpoint, so moving an axis updates the displayed measurement without
/// detaching the annotation.
/// </summary>
public sealed record GridDimension(
    Guid Id,
    Guid ReferenceSystemId,
    Guid FirstAxisId,
    Guid SecondAxisId,
    Length LineCoordinate,
    Length LabelOffset)
{
    public DimensionCreationPreferences? CreationPreferences {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool CreationPreferencesCaptured {get;init;}
    public string? TextOverride { get; init; }
    public Length LabelNormalOffset {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Length? LabelHeight {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public decimal? LabelRotationDegrees {get;init;}
    internal void Validate(ReferenceSystem system, HashSet<Guid> projectIds)
    {
        CreationPreferences?.Validate();DimensionText.Validate(TextOverride);
        if(LabelHeight is {} height && height.Inches is <.125m or >120 || LabelRotationDegrees is <-360 or >360)throw new ArgumentException("Dimension label height must be 1/8–120 inches; rotation must be -360–360 degrees.");
        if (Id == Guid.Empty || !projectIds.Add(Id))
            throw new ArgumentException("Every grid dimension must have a unique nonempty ID.");
        if (ReferenceSystemId == Guid.Empty || system.Id != ReferenceSystemId)
            throw new ArgumentException("Grid dimension reference system does not exist.");
        if (FirstAxisId == Guid.Empty || SecondAxisId == Guid.Empty || FirstAxisId == SecondAxisId)
            throw new ArgumentException("A grid dimension requires two different axes.");
        var first = system.Axes.SingleOrDefault(a => a.Id == FirstAxisId)
            ?? throw new ArgumentException("Grid dimension first axis does not exist.");
        var second = system.Axes.SingleOrDefault(a => a.Id == SecondAxisId)
            ?? throw new ArgumentException("Grid dimension second axis does not exist.");
        if (!GridGeometry.Parallel(first,second))
            throw new ArgumentException("A grid dimension requires two parallel axes.");
    }
}

public static class GridDimensionOperations
{
    public static ImmutableArray<GridDimension> CreateChain(ReferenceSystem system,Guid firstId,Guid lastId,Length lineCoordinate)
    {
        var first = system.Axes.SingleOrDefault(axis => axis.Id == firstId)
            ?? throw new ArgumentException("Select an existing first axis.");
        var last = system.Axes.SingleOrDefault(axis => axis.Id == lastId)
            ?? throw new ArgumentException("Select an existing last axis.");
        if (first.Curve is not null || last.Curve is not null || first.Id == last.Id || first.Family != last.Family || first.Transform != last.Transform)
            throw new ArgumentException("A dimension chain needs two different parallel axes.");
        var low = Math.Min(first.Coordinate.Inches,last.Coordinate.Inches);
        var high = Math.Max(first.Coordinate.Inches,last.Coordinate.Inches);
        var axes = system.Axes.Where(axis => axis.Curve is null && axis.Family == first.Family && axis.Transform == first.Transform && axis.Coordinate.Inches >= low && axis.Coordinate.Inches <= high)
            .OrderBy(axis => axis.Coordinate.Inches).ToArray();
        if (axes.Select(axis => axis.Coordinate).Distinct().Count() != axes.Length)
            throw new ArgumentException("A chain cannot include axes at the same coordinate.");
        return axes.Zip(axes.Skip(1),(a,b) => new GridDimension(Guid.NewGuid(),system.Id,a.Id,b.Id,lineCoordinate,Length.Zero)).ToImmutableArray();
    }

    public static Length Measure(ReferenceSystem system, GridDimension dimension)
    {
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(dimension);
        var first = system.Axes.SingleOrDefault(a => a.Id == dimension.FirstAxisId)
            ?? throw new KeyNotFoundException("Grid dimension first axis does not exist.");
        var second = system.Axes.SingleOrDefault(a => a.Id == dimension.SecondAxisId)
            ?? throw new KeyNotFoundException("Grid dimension second axis does not exist.");
        if (!GridGeometry.Parallel(first,second))
            throw new ArgumentException("A grid dimension requires two parallel axes.");
        if(first.Transform == second.Transform && first.Family == second.Family) return new Length(decimal.Abs(second.Coordinate.Inches-first.Coordinate.Inches));
        var points=GridGeometry.Dimension(system,dimension);
        return JoistGeometry.Distance(points.Start,points.End);
    }
}

public sealed record GridOffsetRequest(
    Guid ReferenceAxisId,
    Length Spacing,
    int Count,
    OffsetDirection Direction,
    string Prefix,
    int FirstNumber,
    string Suffix,
    GridBubblePlacement Bubbles = GridBubblePlacement.Both,
    GridAxisDisplayState State = GridAxisDisplayState.Visible,
    int NumberIncrement = 1,
    string? FirstLabel = null)
{
    public string NameAt(int index)
    {
        if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (FirstLabel is null)
            return Prefix.Trim() + checked(FirstNumber + index * NumberIncrement)
                .ToString(System.Globalization.CultureInfo.InvariantCulture) + Suffix.Trim();
        ArgumentException.ThrowIfNullOrWhiteSpace(FirstLabel);
        var label = FirstLabel.Trim();
        if (Count > 1)
        {
            if (label.Length != 1 || !char.IsAsciiLetter(label[0]))
                throw new ArgumentException("For multiple axes, use a numeric auto mark or a single letter A–Z.");
            var letter = label[0] + index * NumberIncrement;
            var first = char.IsUpper(label[0]) ? 'A' : 'a';
            if (letter < first || letter > first + 25)
                throw new ArgumentException("Alphabetic axis names must stay within A–Z; create the next group explicitly.");
            label = ((char)letter).ToString();
        }
        return Prefix.Trim() + label + Suffix.Trim();
    }

    internal void Validate()
    {
        if (ReferenceAxisId == Guid.Empty) throw new ArgumentException("Select a reference axis.");
        if (Spacing.Inches <= 0) throw new ArgumentException("Grid spacing must be greater than zero.");
        if (Count is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(Count), "Create between 1 and 1000 axes at once.");
        if (!Enum.IsDefined(Direction) || !Enum.IsDefined(Bubbles) || !Enum.IsDefined(State))
            throw new ArgumentException("Grid offset contains an unknown option.");
        ArgumentNullException.ThrowIfNull(Prefix);
        ArgumentNullException.ThrowIfNull(Suffix);
        if (FirstNumber < 0) throw new ArgumentOutOfRangeException(nameof(FirstNumber));
        if (NumberIncrement is not (1 or -1)) throw new ArgumentException("Grid numbering must be ascending or descending.");
        if (FirstLabel is null && checked(FirstNumber + (Count - 1) * NumberIncrement) < 0)
            throw new ArgumentException("Descending grid numbers cannot pass below zero.");
        _ = NameAt(0); _ = NameAt(Count - 1);
    }
}

public static class GridOperations
{
    /// <summary>
    /// Creates equally spaced axes from one existing axis. Naming is explicit
    /// prefix + integer + suffix; no undocumented legacy naming rules are guessed.
    /// The reference axis extents are copied to each new axis.
    /// </summary>
    public static ReferenceSystem AddOffsets(ReferenceSystem system, GridOffsetRequest request)
    {
        ArgumentNullException.ThrowIfNull(system);
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();
        var reference = system.Axes.FirstOrDefault(a => a.Id == request.ReferenceAxisId)
            ?? throw new KeyNotFoundException("Reference axis does not exist in this reference system.");
        if(reference.Curve is not null)throw new ArgumentException("Use Arc Properties for curved axes. Straight-axis offset spacing does not define a curved-axis copy.");
        var additions = ImmutableArray.CreateBuilder<GridAxis>(request.Count);
        var direction = (int)request.Direction;
        for (var index = 1; index <= request.Count; index++)
        {
            var name = request.NameAt(index - 1);
            additions.Add(new GridAxis(Guid.NewGuid(), name, reference.Family,
                reference.Coordinate + request.Spacing * (index * direction),
                reference.Start, reference.End, request.Bubbles, request.State) { Transform = reference.Transform });
        }
        var result = system with { Axes = system.Axes.AddRange(additions) };
        result.Validate(new HashSet<Guid>());
        return result;
    }

    public static Length RunningCoordinate(ReferenceSystem system, GridAxis axis) => axis.Family switch
    {
        GridAxisFamily.X => axis.Coordinate - system.OriginX,
        GridAxisFamily.Y => axis.Coordinate - system.OriginY,
        _ => throw new ArgumentException("Unknown grid-axis family.")
    };

    public static Length? SpacingFromPrevious(ReferenceSystem system, GridAxis axis)
    {
        if(axis.Curve is not null)return null;
        var previous = system.Axes.Where(a => a.Curve is null && a.Family == axis.Family && a.Coordinate.Inches < axis.Coordinate.Inches)
            .OrderByDescending(a => a.Coordinate.Inches).FirstOrDefault();
        return previous is null ? null : axis.Coordinate - previous.Coordinate;
    }
}
