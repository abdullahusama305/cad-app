using System.Windows;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private (PlanPoint Point,string Label,double Radius)[]? cachedSnapCandidates;
    private void InvalidateSnapCandidates()=>cachedSnapCandidates=null;
    private (PlanPoint Point,string Label,double Radius)[] SnapCandidates()
    {
        if(cachedSnapCandidates is not null)return cachedSnapCandidates;
        var points=new List<(PlanPoint Point,string Label,double Radius)>();
        var visibleReferenceIds=VisibleAxes().Select(a=>a.Id).Concat(VisibleConstructionLines().Select(l=>l.Id)).ToHashSet();
        if(annotationProject is {} project&&modelPlan is {} plan)
        {
            foreach(var i in DraftingReferences.Intersections(project,plan,ReferenceSystem?.Id))
                if(visibleReferenceIds.Contains(i.Reference.FirstId)&&visibleReferenceIds.Contains(i.Reference.SecondId))points.Add((i.Point,"Intersection "+i.Name,12));
            points.AddRange(DraftPrimitives.Snaps(project,plan).Select(p=>(p.Point,p.Label,10d)));
            var members=ModelSupports().Select(s=>s.Id).Concat(ModelJoists().Select(j=>j.Id)).ToHashSet();
            points.AddRange(detailSnaps.Where(p=>p.Anchor.MemberId is {} id&&members.Contains(id)).Select(p=>(p.Point,p.Label,10d)));
        }
        else
        {
            var axes=VisibleAxes().ToArray();
            for(var i=0;i<axes.Length;i++)for(var j=i+1;j<axes.Length;j++)foreach(var p in GridGeometry.Intersections(axes[i],axes[j]))points.Add((p,"Intersection "+axes[i].Name+" / "+axes[j].Name,12));
        }
        foreach(var l in VisibleConstructionLines())foreach(var p in new[]{l.Start,l.End})points.Add((p,l.Name+" endpoint",10));
        foreach(var s in ModelSupports())
        {points.Add((s.Start,s.Name+" endpoint",10));points.Add((s.End,s.Name+" endpoint",10));if(s.Curve is {} arc)points.Add((arc.Center,s.Name+" arc center",10));}
        return cachedSnapCandidates=points.ToArray();
    }
    private (PlanPoint Point,string Label)? CachedObjectSnap(Point at)
    {
        (PlanPoint Point,string Label)? result=null;var best=double.PositiveInfinity;
        foreach(var candidate in SnapCandidates())
        {var distance=Distance(Map(World(candidate.Point)),at);if(distance<=candidate.Radius&&distance<best){best=distance;result=(candidate.Point,candidate.Label);}}
        // Nearest points on curves depend on the cursor, so they stay live rather than frozen.
        foreach(var s in ModelSupports().Where(s=>s.Curve is not null))
        {var world=Unmap(at);var point=s.Curve!.Point(CurvedSupports.NearestFraction(s,new(new((decimal)world.X),new((decimal)world.Y))));var distance=Distance(Map(World(point)),at);if(distance<=10&&distance<best){best=distance;result=(point,s.Name+" arc");}}
        return result;
    }
}
