using System.Collections.Immutable;
using System.ComponentModel;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public enum AxisTableModification { KeepSpacing, KeepRunning }
internal enum AxisCoordinateEdit { None, Running, Spacing }

/// <summary>Detached table edits. Apply updates the project once, including linked members.</summary>
public sealed class AxisTableDraft
{
    private ReferenceSystem source;
    public AxisTableRow[] Rows { get; private set; }
    public AxisTableModification Modification { get; set; } = AxisTableModification.KeepRunning;
    public AxisTableDraft(ReferenceSystem system)
    {
        source = system;
        Rows = system.Axes.OrderBy(a => a.Family).ThenBy(a => a.Coordinate.Inches)
            .Select(a => new AxisTableRow(system, a)).ToArray();
    }

    public ReferenceSystem ToReferenceSystem()
    {
        if (!Enum.IsDefined(Modification)) throw new ArgumentException("Choose a table modification mode.");
        var replacements = new Dictionary<Guid, GridAxis>();
        foreach (var family in Enum.GetValues<GridAxisFamily>())
        {
            Length? previous = null, previousSource = null;
            var origin = family == GridAxisFamily.X ? source.OriginX : source.OriginY;
            foreach (var row in Rows.Where(r => r.Family == family))
            {
                var coordinate = row.CoordinateEdit switch
                {
                    AxisCoordinateEdit.Running => Length.Parse(row.Running) + origin,
                    AxisCoordinateEdit.Spacing => (previous ?? origin) + Length.Parse(row.Spacing),
                    _ => Modification == AxisTableModification.KeepSpacing && previous is {} at
                        ? at + (row.Original.Coordinate - previousSource!.Value) : row.Original.Coordinate
                };
                replacements.Add(row.Id, row.ToAxis(source, coordinate));
                previous = coordinate; previousSource = row.Original.Coordinate;
            }
        }
        return source with { Axes = source.Axes.Select(a => replacements[a.Id])
            .Concat(Rows.Where(r => !source.Axes.Any(a => a.Id == r.Id)).Select(r => replacements[r.Id])).ToImmutableArray() };
    }

    public void Recalculate()
    {
        var next = ToReferenceSystem();
        foreach (var family in Enum.GetValues<GridAxisFamily>())
        {
            var previous = family == GridAxisFamily.X ? source.OriginX : source.OriginY;
            foreach (var row in Rows.Where(r => r.Family == family))
            {
                var axis = next.Axes.Single(a => a.Id == row.Id);
                row.Rebase(next, axis, axis.Coordinate - previous); previous = axis.Coordinate;
            }
        }
        source = next;
    }

    public string SuggestedName(Guid referenceId)
    {
        var name = Rows.Single(r => r.Id == referenceId).Name.Trim();
        var names = Rows.Select(r => r.Name.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; ; i++) if (!names.Contains(name + "_" + i)) return name + "_" + i;
    }

    public AxisTableRow Duplicate(Guid referenceId) => Add(referenceId, Length.Zero, SuggestedName(referenceId));
    public AxisTableRow AddOffset(Guid referenceId, string spacing, string name) => Add(referenceId, Length.Parse(spacing), name);
    private AxisTableRow Add(Guid referenceId, Length spacing, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (Rows.Any(r => string.Equals(r.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Choose a unique axis name.");
        var candidate = ToReferenceSystem();
        var original = candidate.Axes.SingleOrDefault(a => a.Id == referenceId)
            ?? throw new ArgumentException("Select an existing reference axis.");
        var added = original with { Id = Guid.NewGuid(), Name = name.Trim(), Coordinate = original.Coordinate + spacing };
        Recalculate();
        var row = new AxisTableRow(candidate, added);
        var list = Rows.ToList(); list.Insert(list.FindIndex(r => r.Id == referenceId) + 1, row);
        Rows = list.ToArray();
        // Adding a row does not move existing axes, in either modification mode.
        source = source with { Axes = source.Axes.Add(added) };
        Recalculate();
        return row;
    }
}

public sealed class AxisTableRow : INotifyPropertyChanged
{
    internal GridAxis Original { get; private set; }
    internal AxisCoordinateEdit CoordinateEdit { get; private set; }
    private bool lengthEdited;
    private string running = "", spacing = "", end = "", length = "";
    public Guid Id => Original.Id;
    public GridAxisFamily Family => Original.Family;
    public string Name { get; set; }
    public string Running { get => running; set { if (running != value) { running = value; CoordinateEdit = AxisCoordinateEdit.Running; } } }
    public string Spacing { get => spacing; set { if (spacing != value) { spacing = value; CoordinateEdit = AxisCoordinateEdit.Spacing; } } }
    public string Start { get; set; }
    public string End { get => end; set { if (end != value) { end = value; lengthEdited = false; } } }
    public string Length { get => length; set { if (length != value) { length = value; lengthEdited = true; } } }
    public GridBubblePlacement Bubbles { get; set; }
    public GridAxisDisplayState State { get; set; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public AxisTableRow(ReferenceSystem system, GridAxis axis)
    {
        Original = axis; Name = axis.Name; Start = axis.Start.ToArchitecturalExact();
        Rebase(system, axis, GridOperations.SpacingFromPrevious(system, axis) ?? GridOperations.RunningCoordinate(system, axis));
    }
    internal void Rebase(ReferenceSystem system, GridAxis axis, Length gap)
    {
        Original = axis; Name = axis.Name;
        running = GridOperations.RunningCoordinate(system, axis).ToArchitecturalExact();
        spacing = gap.ToArchitecturalExact(); Start = axis.Start.ToArchitecturalExact(); end = axis.End.ToArchitecturalExact();
        length = (axis.End - axis.Start).ToArchitecturalExact(); Bubbles = axis.Bubbles; State = axis.State;
        CoordinateEdit = AxisCoordinateEdit.None; lengthEdited = false;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }
    public GridAxis ToAxis(ReferenceSystem system, JoistDetailer.Core.Length? coordinate = null) => Original with
    {
        Name = Name.Trim(),
        Coordinate = coordinate ?? JoistDetailer.Core.Length.Parse(Running) + (Family == GridAxisFamily.X ? system.OriginX : system.OriginY),
        Start = JoistDetailer.Core.Length.Parse(Start),
        End = lengthEdited ? JoistDetailer.Core.Length.Parse(Start) + JoistDetailer.Core.Length.Parse(Length) : JoistDetailer.Core.Length.Parse(End),
        Bubbles = Bubbles, State = State
    };
}
