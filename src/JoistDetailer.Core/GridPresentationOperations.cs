namespace JoistDetailer.Core;

public static class GridPresentationOperations
{
    public static GridAxis MoveEnd(GridAxis axis, bool start, Length coordinate)
    {
        if(axis.Curve is not null)throw new ArgumentException("Edit a curved axis endpoint with its arc angle or arc grip.");
        var changed = start ? axis with { Start = coordinate } : axis with { End = coordinate };
        changed.Validate();
        return changed;
    }

    public static GridAxis MoveBubble(GridAxis axis, bool start, PlanPoint center)
    {
        var along = start ? axis.Start : axis.End;
        var anchor = axis.Curve is {} curve?(start?curve.Start:curve.End):axis.Family == GridAxisFamily.X
            ? new PlanPoint(axis.Coordinate, along) : new PlanPoint(along, axis.Coordinate);
        center = axis.Transform.Inverse(center);
        var offset = new PlanPoint(center.X - anchor.X, center.Y - anchor.Y);
        return start ? axis with { StartBubbleOffset = offset } : axis with { EndBubbleOffset = offset };
    }

    public static PlanPoint BubbleCenter(GridAxis axis, bool start)
    {
        var along = start ? axis.Start : axis.End;
        var offset = start ? axis.StartBubbleOffset : axis.EndBubbleOffset;
        if(axis.Curve is {} curve){var point=start?curve.Start:curve.End;return GridGeometry.Round(axis.Transform.Apply(new(point.X+offset.X,point.Y+offset.Y)));}
        return axis.Transform.Apply(axis.Family == GridAxisFamily.X
            ? new PlanPoint(axis.Coordinate + offset.X, along + offset.Y)
            : new PlanPoint(along + offset.X, axis.Coordinate + offset.Y));
    }
}
