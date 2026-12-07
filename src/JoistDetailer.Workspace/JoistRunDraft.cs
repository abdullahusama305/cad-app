using System.Collections.Immutable;
using System.Globalization;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed record JoistRunDraft
{
    public string DrawnLengthPercent {get;set;}="";
    public bool UseStations { get; set; }
    public string StartStation { get; set; } = "0\"";
    public string EndStation { get; set; } = "0\"";
    public string StartNormalOffset { get; set; } = "0\"";
    public string EndNormalOffset { get; set; } = "0\"";
    public string StartStep { get; set; } = "4'";
    public string EndStep { get; set; } = "4'";
    public Guid StartSupportId { get; set; }
    public Guid EndSupportId { get; set; }
    public Guid? TemplateJoistId { get; set; }
    public string FirstCoordinate { get; set; } = "0\"";
    public string Spacing { get; set; } = "4'-2\"";
    public string Count { get; set; } = "2";
    public OffsetDirection Direction { get; set; } = OffsetDirection.Positive;
    public string? UnverifiedReason {get;set;}
    public string Designation { get; set; } = "";
    public string Sequence { get; set; } = "01";
    public string TemporaryMarkPrefix { get; set; } = "P";

    public JoistRunRequest ToRequest(ProjectSnapshot project)
    {
        if (!int.TryParse(Count,NumberStyles.None,CultureInfo.InvariantCulture,out var count))
            throw new FormatException("Count must be a whole number between 1 and 1000.");
        var definition = TemplateJoistId is { } id
            ? (project.Joists.SingleOrDefault(j => j.Id == id)
                ?? throw new KeyNotFoundException("The template joist no longer exists.")).Definition
            : new JoistDefinition(Designation.Trim(),new Length(1),ReferenceLengthBasis.Unspecified,
                new EndDetail(Length.Zero),new EndDetail(Length.Zero),null,ImmutableArray<PieceNote>.Empty);
        if(UnverifiedReason is {} reason) definition=definition with {DesignationEvidence=ApprovedDesignations.Retain(definition.Designation,ApprovedDesignations.JoistCategory(definition.Designation),reason)};
        return new JoistRunRequest(StartSupportId,EndSupportId,UseStations?Length.Zero:Length.Parse(FirstCoordinate),UseStations?new Length(1):Length.Parse(Spacing),count,
            Direction,Sequence,TemporaryMarkPrefix,definition)
        { DrawnLengthPercent=string.IsNullOrWhiteSpace(DrawnLengthPercent) && TemplateJoistId is {} templateId?project.Joists.Single(j=>j.Id==templateId).DrawnLengthPercent:MemberDrawing.Parse(DrawnLengthPercent),StartNormalOffset=Length.Parse(StartNormalOffset),EndNormalOffset=Length.Parse(EndNormalOffset),Stations=UseStations?new(Length.Parse(StartStation),Length.Parse(EndStation),Length.Parse(StartStep),Length.Parse(EndStep)):null, IsTieJoist = TemplateJoistId is { } sourceId && project.Joists.Single(j => j.Id == sourceId).IsTieJoist };
    }
}
