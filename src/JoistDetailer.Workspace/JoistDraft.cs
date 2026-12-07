using System.Collections.Immutable;
using System.Globalization;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

/// <summary>Editable text buffer; parsing does not modify the saved model.</summary>
public sealed class JoistDraft
{
    public string DrawnLengthPercent {get;set;}="";
    public string? DesignMark {get;set;}
    public BeamSlopeLink? BeamSlopeLink {get;set;}
    public JoistPlacement? Placement {get;private set;}
    public bool LeftFaceConfirmed {get;private set;}
    public bool RightFaceConfirmed {get;private set;}
    public void SetPlacement(JoistPlacement placement)
    {
        if(Placement?.Start.SupportId!=placement.Start.SupportId || Placement?.Start.NormalOffset!=placement.Start.NormalOffset)LeftFaceConfirmed=false;
        if(Placement?.End.SupportId!=placement.End.SupportId || Placement?.End.NormalOffset!=placement.End.NormalOffset)RightFaceConfirmed=false;
        Placement=placement;
    }
    public DesignationEvidence? DesignationEvidence {get;set;}
    private EndDetailTemplateReference? leftTemplate;
    private EndDetailTemplateReference? rightTemplate;
    private EndDetail? originalLeft;
    private EndDetail? originalRight;
    private AutomaticMarkAssignment? automaticMark;
    private NonStandardAcceptance? acceptance;
    private CatalogSelection? selection;
    private JoistTableInputs? tableInputs;
    public JoistTableInputs? TableInputs {get=>tableInputs;set=>tableInputs=value;}
    private JoistEndSkew? endSkew;
    private PlanPoint labelOffset;
    private MemberLabel? label;
    private bool followLeft,followRight;
    public bool IsTieJoist { get; set; }
    public bool IsTemporaryMark { get; set; } = true;
    public string Plan { get; set; } = "Plan 1";
    public string Sequence { get; set; } = "01";
    public string Mark { get; set; } = "";
    public string Designation { get; set; } = "";
    public string Reference { get; set; } = "";
    public ReferenceLengthBasis Basis { get; set; } = ReferenceLengthBasis.Unspecified;
    public string Slope { get; set; } = "";
    public string BearingRise { get; set; } = "";
    public string LeftSeatRun { get; set; } = "";
    public string RightSeatRun { get; set; } = "";
    public string LeftSeatWidth { get; set; } = "";
    public string RightSeatWidth { get; set; } = "";
    public string TotalLoad { get; set; } = "";
    public string LiveLoad { get; set; } = "";
    public string Notes { get; set; } = "";
    public EndDraft Left { get; set; } = new();
    public EndDraft Right { get; set; } = new();

    public void SelectEndTemplate(EndDetailTemplate? template,bool left,bool follow,Length? faceDistance=null)
    {
        if(template is null){if(left){leftTemplate=null;followLeft=false;}else{rightTemplate=null;followRight=false;}return;}
        var resolved=SmartSections.Resolve(template,Designation,faceDistance);
        if(left)LeftFaceConfirmed=SmartSections.NeedsFace(template);else RightFaceConfirmed=SmartSections.NeedsFace(template);
        var reference=new EndDetailTemplateReference(template.Name,template.Revision){FaceDistance=faceDistance};
        if(left){Left=EndDraft.From(resolved);originalLeft=resolved;leftTemplate=reference;followLeft=follow;}
        else{Right=EndDraft.From(resolved);originalRight=resolved;rightTemplate=reference;followRight=follow;}
    }

    public static JoistDraft From(JoistInstance joist)
    {
        var draft = new JoistDraft
        {
        Placement=joist.Placement,DesignationEvidence=joist.Definition.DesignationEvidence,tableInputs = joist.Definition.TableInputs, endSkew=joist.Definition.EndSkew,
        DrawnLengthPercent=joist.DrawnLengthPercent?.ToString(CultureInfo.InvariantCulture)??"",DesignMark=joist.DesignMark,BeamSlopeLink=joist.BeamSlopeLink,
        BearingRise=joist.Definition.SlopeGeometry?.Rise.ToArchitecturalExact() ?? "",
        LeftSeatRun=joist.Definition.SlopeGeometry?.LeftSeatRun?.ToArchitecturalExact() ?? "", RightSeatRun=joist.Definition.SlopeGeometry?.RightSeatRun?.ToArchitecturalExact() ?? "",
        LeftSeatWidth=joist.Definition.SlopeGeometry?.LeftSeatWidth?.ToArchitecturalExact() ?? "", RightSeatWidth=joist.Definition.SlopeGeometry?.RightSeatWidth?.ToArchitecturalExact() ?? "",
        label = joist.Label,followLeft = joist.FollowLeftTemplate,followRight = joist.FollowRightTemplate,
        IsTieJoist = joist.IsTieJoist, IsTemporaryMark = joist.IsTemporaryMark, automaticMark = joist.AutomaticMark,
        selection = joist.ReferenceSelection, TotalLoad = joist.Definition.Loads?.TotalPlf.ToString(CultureInfo.InvariantCulture) ?? "", LiveLoad = joist.Definition.Loads?.LivePlf.ToString(CultureInfo.InvariantCulture) ?? "", acceptance = joist.NonStandardAcceptance, labelOffset = joist.LabelOffset,
        Plan = joist.PlanId, Sequence = joist.SequenceId, Mark = joist.PieceMark,
        Designation = joist.Definition.Designation, Reference = joist.Definition.ReferenceLength.ToArchitecturalExact(),
        Basis = joist.Definition.ReferenceBasis, Slope = joist.Definition.Slope ?? "",
        Notes = string.Join(Environment.NewLine, joist.Definition.Notes.Select(n => n.Code + " | " + n.ContentRevision)),
        Left = EndDraft.From(joist.Definition.Left), Right = EndDraft.From(joist.Definition.Right),
        leftTemplate = joist.Definition.LeftTemplate, rightTemplate = joist.Definition.RightTemplate,
        originalLeft = joist.Definition.Left, originalRight = joist.Definition.Right
        };
        return draft;
    }

    public JoistSlopeGeometry? Geometry()
    {
        Length? L(string text)=>string.IsNullOrWhiteSpace(text)?null:Length.Parse(text);
        if(string.IsNullOrWhiteSpace(BearingRise))
        {
            if(new[] {LeftSeatRun,RightSeatRun,LeftSeatWidth,RightSeatWidth}.Any(t=>!string.IsNullOrWhiteSpace(t))) throw new ArgumentException("Enter a bearing rise (including 0 for level) when specifying seat geometry.");
            return null;
        }
        var g=new JoistSlopeGeometry(Length.Parse(BearingRise),L(LeftSeatRun),L(RightSeatRun),L(LeftSeatWidth),L(RightSeatWidth)); g.Validate(); return g;
    }

    public void RefreshEndSkew(JoistPlacement? placement,ImmutableArray<SupportElement> supports)
    {
        if(placement is not null) endSkew=JoistGeometry.DeriveSkew(placement,supports,Plan.Trim(),Geometry() is not null);
    }

    public void SelectReferenceCandidate(EngineeringCatalog catalog,CatalogLoadRow row)
    {
        var current=ToInstance(Guid.NewGuid());
        if(!EngineeringChecks.Candidates(current.Definition,catalog,row.Series).Contains(row))
            throw new ArgumentException("Candidate inputs changed. Find candidates again.");
        var evidence=ApprovedDesignations.CheckAssignment(row.Designation,ApprovedDesignations.JoistCategory(row.Designation),null);
        Designation=row.Designation;DesignationEvidence=evidence;
        var next=ToInstance(Guid.NewGuid());
        selection=new(catalog.Id,catalog.Edition,row.SourcePage,DateTimeOffset.UtcNow,EngineeringChecks.Fingerprint(next,catalog));
    }
    public void AcknowledgeNonStandard(EngineeringCatalog? catalog,string reviewer,string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewer); ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var member = ToInstance(Guid.NewGuid());
        if (EngineeringChecks.Check(member.Definition,catalog).Status is not (DesignationStatus.OutsideLimits or DesignationStatus.Unsupported))
            throw new InvalidOperationException("Only a failed/unsupported check can be retained as nonstandard.");
        acceptance = new(reviewer.Trim(),reason.Trim(),DateTimeOffset.UtcNow,EngineeringChecks.Fingerprint(member,catalog));
    }
    public JoistInstance ToInstance(Guid id)
    {
        JoistLoads? loads = null;
        if (!string.IsNullOrWhiteSpace(TotalLoad) || !string.IsNullOrWhiteSpace(LiveLoad))
        { loads = new(decimal.Parse(TotalLoad,CultureInfo.InvariantCulture),decimal.Parse(LiveLoad,CultureInfo.InvariantCulture)); loads.Validate(); }
        var notes = Notes.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line =>
            {
                var parts = line.Split('|', 2, StringSplitOptions.TrimEntries);
                if (parts.Length != 2 || parts.Any(string.IsNullOrWhiteSpace))
                    throw new FormatException("Enter each note as CODE | revision. Both fields are required.");
                return new PieceNote(parts[0], parts[1]);
            }).ToImmutableArray();
        var left = Left.ToDetail();
        var right = Right.ToDetail();
        return new(id, Plan.Trim(), Sequence.Trim(), Mark.Trim(), new JoistDefinition(
            ApprovedDesignations.Normalize(Designation,ApprovedDesignations.JoistCategory(Designation)), Length.Parse(Reference), Basis, left, right,
            string.IsNullOrWhiteSpace(Slope) ? null : Slope.Trim(), notes)
        {
            DesignationEvidence=DesignationEvidence,Loads = loads, TableInputs = tableInputs, SlopeGeometry = Geometry(), EndSkew=endSkew, LeftTemplate = originalLeft == left ? leftTemplate : null,
            RightTemplate = originalRight == right ? rightTemplate : null
        }) { DrawnLengthPercent=MemberDrawing.Parse(DrawnLengthPercent),DesignMark=DesignMark,BeamSlopeLink=BeamSlopeLink,Placement=Placement,Label = label,FollowLeftTemplate = followLeft && originalLeft == left && leftTemplate is not null,FollowRightTemplate = followRight && originalRight == right && rightTemplate is not null,IsTieJoist = IsTieJoist, IsTemporaryMark = IsTemporaryMark, ReferenceSelection = selection, NonStandardAcceptance = acceptance,LabelOffset = labelOffset,
            AutomaticMark = IsTemporaryMark ? null : automaticMark };
    }
}

public sealed class EndDraft
{
    public SectionParameters? SectionParameters {get;set;}
    public SeatConnection? Connection { get; set; }
    private SeatDepthReference? depthReference;
    private Length? originalDepth;
    public string TopExtension { get; set; } = "0\"";
    public string SeatType { get; set; } = "";
    public string Clearance { get; set; } = "";
    public string BearingDepth { get; set; } = "";
    public string SeatHole { get; set; } = "";
    public string BottomChordExtension { get; set; } = "";

    public static EndDraft From(EndDetail detail) => new()
    {
        SectionParameters=detail.SectionParameters,Connection=detail.Connection,depthReference=detail.DepthReference,originalDepth=detail.BearingDepth,
        TopExtension = detail.TopExtension.ToArchitecturalExact(), SeatType = detail.SeatType ?? "",
        Clearance = detail.Clearance?.ToArchitecturalExact() ?? "",
        BearingDepth = detail.BearingDepth?.ToArchitecturalExact() ?? "",
        SeatHole = detail.SeatHole?.ToArchitecturalExact() ?? "",
        BottomChordExtension = detail.BottomChordExtension?.ToArchitecturalExact() ?? ""
    };

    public EndDetail ToDetail() => new(Length.Parse(TopExtension),
        string.IsNullOrWhiteSpace(SeatType) ? null : SeatType.Trim(),
        Optional(Clearance), Optional(BearingDepth), Optional(SeatHole), Optional(BottomChordExtension))
        {SectionParameters=SectionParameters,Connection=Connection,DepthReference=Optional(BearingDepth)==originalDepth?depthReference:null};

    private static Length? Optional(string text) => string.IsNullOrWhiteSpace(text) ? null : Length.Parse(text);
}
