using System.Collections.Immutable;
namespace JoistDetailer.Core;

public sealed record DuplicateDrawingItem(Guid Id,string Label);
public sealed record DuplicateDrawingGroup(string Plan,DrawingCategory Category,ImmutableArray<DuplicateDrawingItem> Items);

/// <summary>Exact, plan-scoped geometry only. Equal fabrication marks at different positions are not duplicates.</summary>
public static class DrawingDuplicates
{
    private readonly record struct Shape(string Plan,DrawingCategory Category,PlanPoint First,PlanPoint Second,PlanPoint? Center,Length? Radius,PlanPoint? Middle);
    private static Shape Key(string plan,DrawingCategory category,PlanPoint a,PlanPoint b,CircularArc? arc=null)
    {
        if(a.X.Inches>b.X.Inches || a.X==b.X && a.Y.Inches>b.Y.Inches)(a,b)=(b,a);
        return new(plan,category,a,b,arc?.Center,arc?.Radius,arc?.Point(.5m));
    }
    public static (PlanPoint Start,PlanPoint End) Resolve(JoistInstance j,IReadOnlyDictionary<Guid,SupportElement> supports)
    {
        var p=j.Placement??throw new ArgumentException("Place the joist before checking its geometry.");
        if(!supports.TryGetValue(p.Start.SupportId,out var a)||!supports.TryGetValue(p.End.SupportId,out var b)||a.PlanId!=j.PlanId||b.PlanId!=j.PlanId)throw new ArgumentException("A joist bearing is missing from its plan.");
        return (PlacementOperations.AttachmentPoint(a,p.Start),PlacementOperations.AttachmentPoint(b,p.End));
    }
    public static ImmutableArray<DuplicateDrawingGroup> Find(ProjectSnapshot p,string? plan=null,bool includeAxes=true)
    {
        var groups=new Dictionary<Shape,List<DuplicateDrawingItem>>();
        void Add(Shape key,Guid id,string label)
        {
            if(plan is not null && key.Plan!=plan)return;
            if(!groups.TryGetValue(key,out var items))groups.Add(key,items=[]);
            items.Add(new(id,label));
        }
        var supports=p.Supports.ToDictionary(s=>s.Id);
        foreach(var s in p.Supports)
        {
            var category=s.Kind switch{SupportKind.Column=>DrawingCategory.Columns,SupportKind.Beam=>DrawingCategory.Beams,SupportKind.ConcreteWall=>DrawingCategory.ConcreteWalls,_=>DrawingCategory.Girders};
            Add(Key(s.PlanId,category,s.Start,s.End,s.Curve),s.Id,s.Name);
        }
        foreach(var j in p.Joists.Where(j=>j.Placement is not null))
        {var segment=Resolve(j,supports);Add(Key(j.PlanId,DrawingCategory.Joists,segment.Start,segment.End),j.Id,j.PieceMark);}
        if(includeAxes)foreach(var system in p.ReferenceSystems)
        {
            var owners=p.Plans.Where(x=>x.ReferenceSystemId==system.Id).Select(x=>x.Name).DefaultIfEmpty(plan??"").ToArray();
            foreach(var axis in system.Axes)
            {var (a,b)=GridGeometry.Ends(axis);foreach(var owner in owners)Add(Key(owner,DrawingCategory.Axes,a,b,GridGeometry.Curve(axis)),axis.Id,system.Name+" / "+axis.Name);}
        }
        return groups.Where(g=>g.Value.Count>1).Select(g=>new DuplicateDrawingGroup(g.Key.Plan,g.Key.Category,g.Value.ToImmutableArray())).ToImmutableArray();
    }
}
