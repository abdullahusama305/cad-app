namespace JoistDetailer.Core;

/// <summary>Entered wall elevations; the plan centerline and thickness remain independent drafting geometry.</summary>
public sealed record WallDetail(Length? TopLevel=null,Length? BottomLevel=null,
    BeamLevelReference? TopLevelReference=null,BeamLevelReference? BottomLevelReference=null)
{
    public bool IndependentTopEnds {get;init;}
    public Length? RightTopLevel {get;init;}
    public BeamLevelReference? RightTopLevelReference {get;init;}
    public Length? Top(ProjectSnapshot p,bool right=false)=>right && IndependentTopEnds?Resolve(p,RightTopLevel,RightTopLevelReference):Resolve(p,TopLevel,TopLevelReference);
    public Length? Bottom(ProjectSnapshot p)=>Resolve(p,BottomLevel,BottomLevelReference);
    private static Length? Resolve(ProjectSnapshot p,Length? value,BeamLevelReference? reference)
    {
        if(reference is null)return value;
        var plan=p.Plans.SingleOrDefault(x=>x.Id==reference.PlanId)??throw new ArgumentException("A wall references this level. Detach its elevation reference before deleting the plan.");
        return (plan.Elevation??throw new ArgumentException("A referenced wall level needs a recorded elevation."))+reference.Offset;
    }
    public void Validate(ProjectSnapshot p)
    {
        if(TopLevel is not null && TopLevelReference is not null || BottomLevel is not null && BottomLevelReference is not null || RightTopLevel is not null && RightTopLevelReference is not null || !IndependentTopEnds && (RightTopLevel is not null || RightTopLevelReference is not null))
            throw new ArgumentException("Choose an absolute elevation or a linked level with offset for each wall elevation.");
        var top=Top(p);var bottom=Bottom(p);
        if(top is {} t && bottom is {} b && t.Inches<b.Inches)throw new ArgumentException("The wall top elevation must not be below its bottom elevation.");
        if(Top(p,true) is {} r && bottom is {} rb && r.Inches<rb.Inches)throw new ArgumentException("The right wall top elevation must not be below its bottom elevation.");
    }
    public WallDetail RemapLevel(Guid? from,Guid to)=>this with {
        TopLevelReference=TopLevelReference is {} t && t.PlanId==from?t with {PlanId=to}:TopLevelReference,
        BottomLevelReference=BottomLevelReference is {} b && b.PlanId==from?b with {PlanId=to}:BottomLevelReference,
        RightTopLevelReference=RightTopLevelReference is {} r && r.PlanId==from?r with {PlanId=to}:RightTopLevelReference};
    public WallDetail DetachLevels(ProjectSnapshot p)=>new(Top(p),Bottom(p)){IndependentTopEnds=IndependentTopEnds,RightTopLevel=IndependentTopEnds?Top(p,true):null};
}
