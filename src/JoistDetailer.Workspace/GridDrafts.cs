using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed class ReferenceSystemDraft
{
    public string Name { get; set; } = "Global";
    public string OriginX { get; set; } = "0\"";
    public string OriginY { get; set; } = "0\"";

    public static ReferenceSystemDraft From(ReferenceSystem system) => new()
    {
        Name = system.Name,
        OriginX = system.OriginX.ToArchitecturalExact(),
        OriginY = system.OriginY.ToArchitecturalExact()
    };

    public ReferenceSystem ToReferenceSystem(Guid id, ImmutableArray<GridAxis> axes) =>
        new(id, Name.Trim(), Length.Parse(OriginX), Length.Parse(OriginY), axes);
}

public sealed class GridAxisDraft
{
    public PlanTransform Transform { get; set; } = PlanTransform.Identity;
    public CircularArc? Curve {get;set;}
    public PlanPoint StartBubbleOffset { get; set; }
    public PlanPoint EndBubbleOffset { get; set; }
    public string Name { get; set; } = "";
    public GridAxisFamily Family { get; set; }
    public string Coordinate { get; set; } = "0\"";
    public string Start { get; set; } = "0\"";
    public string End { get; set; } = "30'";
    public GridBubblePlacement Bubbles { get; set; } = GridBubblePlacement.Both;
    public GridAxisDisplayState State { get; set; } = GridAxisDisplayState.Visible;

    public static GridAxisDraft From(GridAxis axis) => new()
    {
        Transform = axis.Transform,
        Curve = axis.Curve,
        Name = axis.Name,
        Family = axis.Family,
        Coordinate = axis.Coordinate.ToArchitecturalExact(),
        Start = axis.Start.ToArchitecturalExact(),
        End = axis.End.ToArchitecturalExact(),
        Bubbles = axis.Bubbles,
        State = axis.State,
        StartBubbleOffset = axis.StartBubbleOffset,
        EndBubbleOffset = axis.EndBubbleOffset
    };

    public GridAxis ToAxis(Guid id) => new(id, Name.Trim(), Family,
        Length.Parse(Coordinate), Length.Parse(Start), Length.Parse(End), Bubbles, State)
        { Transform = Transform,Curve=Curve, StartBubbleOffset = StartBubbleOffset, EndBubbleOffset = EndBubbleOffset };
}

public sealed class GridOffsetDraft
{
    public bool ToConstructionLine {get;set;}
    private string? literalLabel;
    public string AdditionalPrefix { get; set; } = "";
    public int NumberIncrement { get; set; } = 1;
    public string AutoMark
    {
        get => literalLabel ?? Prefix + FirstNumber;
        set
        {
            var match = System.Text.RegularExpressions.Regex.Match(value.Trim(), @"^(.*?)(\d+)$");
            if (!match.Success) { literalLabel = value.Trim(); return; }
            literalLabel = null;
            Prefix = match.Groups[1].Value; FirstNumber = match.Groups[2].Value;
        }
    }
    public string Spacing { get; set; } = "10'";
    public string Count { get; set; } = "1";
    public OffsetDirection Direction { get; set; } = OffsetDirection.Positive;
    public string Prefix { get; set; } = "A";
    public string FirstNumber { get; set; } = "2";
    public string Suffix { get; set; } = "";
    public GridBubblePlacement Bubbles { get; set; } = GridBubblePlacement.Both;
    public GridAxisDisplayState State { get; set; } = GridAxisDisplayState.Visible;

    public GridOffsetRequest ToRequest(Guid referenceAxisId)
    {
        if (!int.TryParse(Count, out var count)) throw new FormatException("Count must be a whole number.");
        if (literalLabel is not null)
            return new(referenceAxisId, Length.Parse(Spacing), count, Direction,
                AdditionalPrefix, 0, Suffix, Bubbles, State, NumberIncrement, literalLabel);
        if (!int.TryParse(FirstNumber, out var firstNumber)) throw new FormatException("First number must be a whole number.");
        return new(referenceAxisId, Length.Parse(Spacing), count, Direction,
            AdditionalPrefix + Prefix, firstNumber, Suffix, Bubbles, State, NumberIncrement);
    }
}
