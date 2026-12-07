using System.Collections.Immutable;
namespace JoistDetailer.Core;
public enum TieJoistBearing { Column,LeftGirder,RightGirder }
/// <summary>Creation preference scoped to recorded plan IDs. Left/right uses the directed joist start to end.</summary>
public sealed record TieJoistPreferences(TieJoistBearing Bearing,ImmutableArray<Guid> PlanIds)
{
    public void Validate(ProjectSnapshot p)
    {
        if(!Enum.IsDefined(Bearing) || PlanIds.IsDefault || PlanIds.Any(id=>id==Guid.Empty) || PlanIds.Distinct().Count()!=PlanIds.Length || PlanIds.Any(id=>!p.Plans.Any(x=>x.Id==id)))
            throw new ArgumentException("Tie-joist preferences need a known attachment choice and distinct existing levels.");
    }
    public bool Applies(ProjectSnapshot p,string plan)=>p.Plans.Any(x=>x.Name==plan && PlanIds.Contains(x.Id));
}
public static class TieJoists
{
    public static JoistInstance Apply(ProjectSnapshot p,JoistInstance j)
    {
        if(!j.IsTieJoist || j.Placement is null || p.TieJoistPreferences is not {} settings || !settings.Applies(p,j.PlanId))return j;
        settings.Validate(p);var points=PlacementOperations.Resolve(j.Placement,p.Supports,j.PlanId);
        var dx=(points.End.X-points.Start.X).Inches;var dy=(points.End.Y-points.Start.Y).Inches;
        SupportAttachment End(SupportAttachment current)
        {
            var support=p.Supports.Single(s=>s.Id==current.SupportId);
            SupportElement? column=support.Kind==SupportKind.Column?support:null;
            if(support.Kind==SupportKind.JoistGirder)
            {
                var t=CurvedSupports.Fraction(support,current);
                var id=t==0?support.StartColumn?.ColumnId:t==1?support.EndColumn?.ColumnId:null;
                column=p.Supports.FirstOrDefault(s=>s.Id==id && s.Kind==SupportKind.Column);
            }
            // Preferences concern girders attached to columns only; other bearings stay explicit.
            if(column is null)return current;
            if(settings.Bearing==TieJoistBearing.Column)return new(column.Id,0);
            var candidates=new List<SupportAttachment>();
            foreach(var girder in p.Supports.Where(s=>s.Kind==SupportKind.JoistGirder && s.PlanId==j.PlanId))
            {
                foreach(var start in new[]{true,false})
                {
                    if((start?girder.StartColumn:girder.EndColumn)?.ColumnId!=column.Id)continue;
                    var away=start?girder.End:girder.Start;var side=dx*(away.Y-column.Start.Y).Inches-dy*(away.X-column.Start.X).Inches;
                    if(settings.Bearing==TieJoistBearing.LeftGirder?side>0:side<0)candidates.Add(new(girder.Id,start?0:1));
                }
            }
            if(candidates.Count!=1)throw new ArgumentException($"{j.PieceMark}: column {column.Name} has {candidates.Count} linked girders on the selected side. Choose one explicitly or exclude this level from tie preferences.");
            return candidates[0];
        }
        var next=j with {Placement=new(End(j.Placement.Start),End(j.Placement.End))};
        return JoistGeometry.Recalculate(next,p.Supports);
    }
}
