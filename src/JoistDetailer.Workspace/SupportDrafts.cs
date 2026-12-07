using System.Globalization;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed class SupportDraft
{
    private PositionCoordinates positionCoordinates;
    private ReferenceSystem? positionReference;
    public void SetCoordinateFrame(PositionCoordinates mode,ReferenceSystem? reference,bool preserveWorldPosition=true)
    {
        var start=PositionEntry.ToWorld(new(Length.Parse(StartX),Length.Parse(StartY)),positionCoordinates,positionReference);
        var end=Kind==SupportKind.Column?start:PositionEntry.ToWorld(new(Length.Parse(EndX),Length.Parse(EndY)),positionCoordinates,positionReference);
        var nextStart=PositionEntry.FromWorld(start,mode,reference);var nextEnd=PositionEntry.FromWorld(end,mode,reference);
        if(preserveWorldPosition){StartX=nextStart.X.ToArchitecturalExact();StartY=nextStart.Y.ToArchitecturalExact();EndX=nextEnd.X.ToArchitecturalExact();EndY=nextEnd.Y.ToArchitecturalExact();}
        positionCoordinates=mode;positionReference=reference;
    }
    private string? designMark;
    public DesignationEvidence? DesignationEvidence {get;set;}
    private GridAttachment? startGrid,endGrid;
    private IntersectionReference? intersection;
    private ColumnLink? startColumn,endColumn;
    private MemberLabel? label;
    private GirderDetail? girderDetail;
    private BeamDetail? beamDetail;
    private WallDetail? wallDetail;
    private ColumnDetail? columnDetail;
    private CircularArc? curve;
    private BeamContinuation? startContinuation,endContinuation;
    private AutomaticMarkAssignment? girderMark;
    public string DrawnLengthPercent {get;set;}="";
    public string SectionWidth { get; set; } = "";
    public string PlanId { get; set; } = "plan_1";
    public string Name { get; set; } = "";
    public SupportKind Kind { get; set; } = SupportKind.Beam;
    public string StartX { get; set; } = "0\"";
    public string StartY { get; set; } = "0\"";
    public string EndX { get; set; } = "30'";
    public string EndY { get; set; } = "0\"";
    public string DivisionId { get; set; } = "1";
    public string Section { get; set; } = "";
    public string Thickness { get; set; } = "";
    public string RotationDegrees { get; set; } = "0";

    public static SupportDraft From(SupportElement support) => new()
    {
        DrawnLengthPercent=support.DrawnLengthPercent?.ToString(CultureInfo.InvariantCulture)??"",columnDetail=support.ColumnDetail,wallDetail=support.WallDetail,startContinuation=support.StartContinuation,endContinuation=support.EndContinuation,curve=support.Curve,designMark=support.DesignMark,beamDetail=support.BeamDetail,DesignationEvidence=support.DesignationEvidence,intersection=support.Intersection,girderDetail=support.GirderDetail,girderMark=support.GirderMark,
        label = support.Label, startColumn = support.StartColumn,endColumn = support.EndColumn,SectionWidth = support.SectionWidth?.ToArchitecturalExact() ?? "",
        startGrid = support.StartGrid, endGrid = support.EndGrid, PlanId = support.PlanId,
        Name = support.Name,
        Kind = support.Kind,
        StartX = support.Start.X.ToArchitecturalExact(),
        StartY = support.Start.Y.ToArchitecturalExact(),
        EndX = support.End.X.ToArchitecturalExact(),
        EndY = support.End.Y.ToArchitecturalExact(),
        DivisionId = support.DivisionId,
        Section = support.Section ?? "",
        Thickness = support.Thickness?.ToArchitecturalExact() ?? "",
        RotationDegrees = support.RotationDegrees.ToString(CultureInfo.InvariantCulture)
    };

    public SupportElement ToSupport(Guid id)
    {
        if (!decimal.TryParse(RotationDegrees, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var rotation))
            throw new FormatException("Rotation must be a decimal number of degrees.");
        var start = PositionEntry.ToWorld(new(Length.Parse(StartX), Length.Parse(StartY)),positionCoordinates,positionReference);
        var end = Kind == SupportKind.Column
            ? start : PositionEntry.ToWorld(new(Length.Parse(EndX), Length.Parse(EndY)),positionCoordinates,positionReference);
        Length? thickness = string.IsNullOrWhiteSpace(Thickness) ? null : Length.Parse(Thickness);
        return new SupportElement(id, PlanId.Trim(), Name.Trim(), Kind, start, end,
            DivisionId.Trim(), string.IsNullOrWhiteSpace(Section)?null:Kind==SupportKind.ConcreteWall?NullIfBlank(Section):ApprovedDesignations.Normalize(Section,Kind==SupportKind.JoistGirder?"GIRDER":"STEEL"), thickness, rotation) { DrawnLengthPercent=Kind==SupportKind.JoistGirder?MemberDrawing.Parse(DrawnLengthPercent):null,ColumnDetail=Kind==SupportKind.Column?columnDetail:null,StartContinuation=startContinuation,EndContinuation=endContinuation,WallDetail=Kind==SupportKind.ConcreteWall?wallDetail:null,Curve=curve,DesignMark=Kind==SupportKind.JoistGirder?designMark:null,BeamDetail=Kind==SupportKind.Beam?beamDetail:null,DesignationEvidence=DesignationEvidence,Intersection=intersection,GirderDetail=girderDetail,GirderMark=girderMark,StartGrid = startGrid,EndGrid = endGrid,StartColumn = startColumn,EndColumn = endColumn,Label = label,SectionWidth = string.IsNullOrWhiteSpace(SectionWidth) ? null : Length.Parse(SectionWidth) };
    }

    private static string? NullIfBlank(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class PlacementDraft
{
    public Guid StartSupportId { get; set; }
    public string StartPercent { get; set; } = "50";
    public Guid EndSupportId { get; set; }
    public string EndPercent { get; set; } = "50";
    public string StartDistance { get; set; } = "";
    public string EndDistance { get; set; } = "";
    public string StartNormalOffset { get; set; } = "0\"";
    public string EndNormalOffset { get; set; } = "0\"";

    public static PlacementDraft From(JoistPlacement? placement, IReadOnlyList<SupportElement> supports) => new()
    {
        StartSupportId = placement?.Start.SupportId ?? supports.FirstOrDefault()?.Id ?? Guid.Empty,
        StartPercent = FormatPercent(placement?.Start.Position ?? DefaultPosition(supports.FirstOrDefault())),
        EndSupportId = placement?.End.SupportId ?? supports.Skip(1).FirstOrDefault()?.Id ?? Guid.Empty,
        EndPercent = FormatPercent(placement?.End.Position ?? DefaultPosition(supports.Skip(1).FirstOrDefault())),
        StartDistance = placement?.Start.DistanceFromStart?.ToArchitecturalExact() ?? "",
        EndDistance = placement?.End.DistanceFromStart?.ToArchitecturalExact() ?? "",
        StartNormalOffset = (placement?.Start.NormalOffset ?? Length.Zero).ToArchitecturalExact(),
        EndNormalOffset = (placement?.End.NormalOffset ?? Length.Zero).ToArchitecturalExact()
    };

    public JoistPlacement ToPlacement() => new(
        Attachment(StartSupportId,StartPercent,StartDistance,"Start") with {NormalOffset=Length.Parse(StartNormalOffset)},
        Attachment(EndSupportId,EndPercent,EndDistance,"End") with {NormalOffset=Length.Parse(EndNormalOffset)});

    private static SupportAttachment Attachment(Guid id,string percent,string distance,string label) =>
        string.IsNullOrWhiteSpace(distance) ? new SupportAttachment(id,ParsePercent(percent,label))
            : new SupportAttachment(id,0) { DistanceFromStart = Length.Parse(distance) };

    private static decimal ParsePercent(string input, string label)
    {
        var text = input.Trim().TrimEnd('%').Trim();
        if (!decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var percent))
            throw new FormatException($"{label} position must be a percentage from 0 through 100.");
        if (percent is < 0m or > 100m)
            throw new ArgumentOutOfRangeException(label, $"{label} position must be from 0% through 100%.");
        return percent / 100m;
    }

    private static decimal DefaultPosition(SupportElement? support) =>
        support?.Kind == SupportKind.Column ? 0m : .5m;

    private static string FormatPercent(decimal position) =>
        (position * 100m).ToString("0.############################", CultureInfo.InvariantCulture);
}
