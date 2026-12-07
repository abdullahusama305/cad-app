using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

/// <summary>Null means untouched; a present change may explicitly clear a nullable value.</summary>
public sealed record FieldChange<T>(T Value);
public sealed record SupportBatchChanges
{
    public string? UnverifiedReason {get;init;}
    public FieldChange<string?>? Section { get; init; }
    public FieldChange<string>? Division { get; init; }
    public FieldChange<decimal>? Rotation { get; init; }
    public FieldChange<Length?>? Thickness { get; init; }
}
public enum BatchNoteAction { None, AssignCurrent, RemoveCode, ClearAll }
public sealed record JoistBatchChanges
{
    public string? UnverifiedReason {get;init;}
    public FieldChange<bool>? IsTieJoist { get; init; }
    public FieldChange<string>? Designation { get; init; }
    public FieldChange<string>? Sequence { get; init; }
    public FieldChange<string?>? Slope { get; init; }
    public FieldChange<JoistSlopeGeometry?>? SlopeGeometry { get; init; }
    public FieldChange<Length>? LeftExtension { get; init; }
    public FieldChange<Length>? RightExtension { get; init; }
    public FieldChange<Guid?>? LeftTemplate { get; init; }
    public FieldChange<Guid?>? RightTemplate { get; init; }
    public BatchNoteAction NoteAction { get; init; }
    public Guid? NoteId { get; init; }
    // Explicit drafting identifiers, not automatic equivalence grouping or issued marks.
    public string? TemporaryMarkPrefix { get; init; }
}
public sealed record BatchChanges(SupportBatchChanges Supports,JoistBatchChanges Joists);
public sealed record JoistRunRequest(Guid StartSupportId,Guid EndSupportId,Length FirstCoordinate,
    Length Spacing,int Count,OffsetDirection Direction,string Sequence,string TemporaryMarkPrefix,
    JoistDefinition Definition)
{
    public decimal? DrawnLengthPercent {get;init;}
    public bool IsTieJoist { get; init; }
    public StationRun? Stations { get; init; }
    public Length StartNormalOffset { get; init; }
    public Length EndNormalOffset { get; init; }
}
public sealed record StationRun(Length StartFirst,Length EndFirst,Length StartStep,Length EndStep);
