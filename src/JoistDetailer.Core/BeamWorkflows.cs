using System.Collections.Immutable;
using System.Text.Json.Serialization;
namespace JoistDetailer.Core;

/// <summary>Geometric pattern along the plan centerline; not a shear design or fabrication rule.</summary>
public sealed record BeamStudLayout(Length Spacing,Length StartClearance,Length EndClearance)
{
    public void Validate()
    {
        if(Spacing.Inches<=0 || StartClearance.Inches<0 || EndClearance.Inches<0)throw new ArgumentException("Stud spacing must be positive and both end clearances nonnegative.");
    }
}
public sealed record BeamLevelReference(Guid PlanId,Length Offset)
{
    public Length Resolve(ProjectSnapshot p)
    {
        var plan=p.Plans.SingleOrDefault(x=>x.Id==PlanId)??throw new ArgumentException("A beam references this level. Detach its level reference before deleting the plan.");
        return (plan.Elevation??throw new ArgumentException("A referenced beam level needs a recorded elevation."))+Offset;
    }
}
public sealed record BeamStud(int Number,Length Station,PlanPoint Position);
public static class BeamWorkflows
{
    public static bool HasWorkflow(BeamDetail? d)=>d is not null && (d.StudLayout is not null || d.LeftLevelReference is not null || d.RightLevelReference is not null || d.DrawnLengthPercent is not null);
    public static Length? Elevation(ProjectSnapshot p,SupportElement s,bool left)=>left?s.BeamDetail?.LeftLevelReference?.Resolve(p)??s.BeamDetail?.LeftLevel:s.BeamDetail?.RightLevelReference?.Resolve(p)??s.BeamDetail?.RightLevel;
    public static Length? Gauge(SupportElement s)=>s.BeamDetail?.Gauge ?? Property(s,"Gage");
    public static Length? Property(SupportElement s,string name)=>ApprovedDesignations.CurrentRecord(s)?.Properties.FirstOrDefault(p=>p.Name==name && p.Unit=="in") is {Value:>0} value?new(value.Value):null;
    public static Length? Width(SupportElement s)
    {
        if(s.SectionWidth is {} width)return width;
        var record=ApprovedDesignations.CurrentRecord(s);
        if(s.Kind==SupportKind.Beam && s.BeamDetail is {} d)
        {
            if(d.InvertHssDimensions && record?.Series=="HSS")return Property(s,"Outside height")??ApprovedDesignations.PublishedSectionWidth(s);
            if(d.Orientation is BeamOrientation.Top or BeamOrientation.Bottom && record?.Series is "C" or "MC")return Property(s,"Depth (detailing)");
        }
        return ApprovedDesignations.PublishedSectionWidth(s);
    }
    public static (PlanPoint Start,PlanPoint End) DrawnSegment(SupportElement s)
    {
        var percent=s.BeamDetail?.DrawnLengthPercent??s.DrawnLengthPercent??100m;
        if(percent is <=0 or >100 || decimal.Round(percent,3)!=percent)throw new ArgumentException("Drawn length must be greater than 0% and at most 100%, with up to three decimal places.");
        var inset=(100m-percent)/200m;
        if(s.Curve is not null)return (CurvedSupports.AtFraction(s,inset),CurvedSupports.AtFraction(s,1-inset));
        PlanPoint At(decimal t)=>new(s.Start.X+(s.End.X-s.Start.X)*t,s.Start.Y+(s.End.Y-s.Start.Y)*t);
        return (At(inset),At(1m-inset));
    }
    public static ImmutableArray<Length> StudStations(SupportElement s)
    {
        if(s.BeamDetail?.StudLayout is not {} layout)return [];
        layout.Validate();var run=CurvedSupports.Length(s);
        var usable=run-layout.StartClearance-layout.EndClearance;
        if(usable.Inches<0)throw new ArgumentException("Stud end clearances exceed the beam's plan length.");
        var whole=(usable-new Length(usable.Inches%layout.Spacing.Inches)).Inches/layout.Spacing.Inches;
        if(whole>=10000)throw new ArgumentException("Limit a beam layout to 10,000 studs; increase the spacing.");
        return Enumerable.Range(0,checked((int)whole+1)).Select(i=>layout.StartClearance+layout.Spacing*i).ToImmutableArray();
    }
    public static int? StudCount(SupportElement s)=>s.BeamDetail?.StudLayout is null?s.BeamDetail?.Studs:StudStations(s).Length;
    public static ImmutableArray<BeamStud> Studs(SupportElement s)=>StudStations(s).Select((at,i)=>new BeamStud(i+1,at,CurvedSupports.AtStation(s,at))).ToImmutableArray();
    public static IEnumerable<BeamStud> VisibleStuds(SupportElement s)
    {
        if(s.BeamDetail?.StudLayout is null)return [];
        var run=CurvedSupports.Length(s);var inset=run*((100m-(s.BeamDetail?.DrawnLengthPercent??100m))/200m);
        return Studs(s).Where(x=>x.Station.Inches>=inset.Inches && x.Station.Inches<=(run-inset).Inches);
    }
    public static void Validate(ProjectSnapshot p,SupportElement s)
    {
        if(s.BeamDetail is not {} d)return;
        _=DrawnSegment(s);_=StudStations(s);_=Elevation(p,s,true);_=Elevation(p,s,false);
        if(d.StudLayout is not null && (d.Studs is not null || d.StudSpacing is not null))throw new ArgumentException("Calculated studs use the layout spacing and quantity; clear the manual stud fields.");
        if(d.LeftLevelReference is not null && d.LeftLevel is not null || d.RightLevelReference is not null && d.RightLevel is not null)throw new ArgumentException("Choose an absolute elevation or a linked level with offset for each beam end.");
    }
    public static BeamDetail? RemapLevel(BeamDetail? d,Guid? from,Guid to)=>d is null?null:d with {
        LeftLevelReference=d.LeftLevelReference is {} l && l.PlanId==from?l with {PlanId=to}:d.LeftLevelReference,
        RightLevelReference=d.RightLevelReference is {} r && r.PlanId==from?r with {PlanId=to}:d.RightLevelReference};
}
