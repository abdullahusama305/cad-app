using System.Collections.Immutable;
using System.Text.RegularExpressions;
namespace JoistDetailer.Core;

/// <summary>User-entered design labels; never substitutes a designation for a fabrication identity.</summary>
public static class DesignMarks
{
    public static void ValidateLabel(string? label)
    {
        if(label is not null && !Regex.IsMatch(label,@"\A[A-Za-z0-9][A-Za-z0-9_.-]{0,39}\z"))throw new ArgumentException("Design marks use 1–40 letters, digits, underscores, dots or hyphens, starting with a letter or digit. Leave blank to clear.");
    }
    public static CombinedMarkingPreview Preview(ProjectSnapshot p,CombinedMarkingOptions options,JoistInstance[] joists,SupportElement[] girders)
    {
        var c=options.Common;var targets=joists.Where(j=>c.ReplaceExisting || j.IsTemporaryMark).Select(j=>(j.Id,Kind:j.IsTieJoist?"Tie joist":"Joist",Plan:j.PlanId,Before:j.PieceMark,After:j.DesignMark,Signature:PieceIdentity.Signature(j,p),Designation:j.Definition.Designation))
            .Concat(girders.Where(g=>c.ReplaceExisting || g.GirderMark is null).Select(g=>(g.Id,Kind:"Girder",Plan:g.PlanId,Before:g.GirderMark?.PieceMark??"Unmarked",After:g.DesignMark,Signature:GirderDetailing.Signature(g),Designation:g.Section??""))).ToArray();
        var ids=targets.Select(t=>t.Id).ToHashSet();var scope=joists.Select(j=>j.Id).Concat(girders.Select(g=>g.Id)).ToHashSet();
        if(targets.Any(t=>t.After is null))throw new ArgumentException("Enter a design mark for every member being marked. Use Design marks… to edit them, or clear Use design marks for automatic numbering.");
        var retained=p.Joists.Where(j=>!ids.Contains(j.Id)).Select(j=>(j.Id,Mark:j.PieceMark,Signature:PieceIdentity.Signature(j,p),Ready:!j.IsTemporaryMark && !PieceIdentity.IsStale(j,p)))
            .Concat(p.Supports.Where(g=>!ids.Contains(g.Id) && g.GirderMark is not null).Select(g=>(g.Id,Mark:g.GirderMark!.PieceMark,Signature:GirderDetailing.Signature(g),Ready:!GirderDetailing.NeedsRemark(p,g)))).ToArray();
        var issued=p.Issues.SelectMany(i=>i.Pieces).Select(j=>(j.Id,Mark:j.Mark,j.Signature)).Concat(GirderDetailing.Issued(p).Where(g=>g.GirderMark is not null).Select(g=>(g.Id,Mark:g.GirderMark!.PieceMark,Signature:GirderDetailing.Signature(g)))).ToArray();
        foreach(var group in targets.GroupBy(t=>t.After!,StringComparer.OrdinalIgnoreCase))
        {
            var signature=group.First().Signature;
            if(group.Select(t=>t.Signature).Distinct().Count()!=1 || group.Select(t=>t.Kind).Distinct().Count()!=1)throw new ArgumentException($"Design mark {group.Key} describes different pieces. Assign different marks before applying.");
            if(issued.Any(i=>string.Equals(i.Mark,group.Key,StringComparison.OrdinalIgnoreCase) && i.Signature!=signature))throw new ArgumentException($"Design mark {group.Key} is reserved by an issued piece with different properties.");
            foreach(var item in retained.Where(i=>string.Equals(i.Mark,group.Key,StringComparison.OrdinalIgnoreCase)))
                if(item.Signature!=signature || !item.Ready || !(scope.Contains(item.Id)?c.RegroupWithRetainedItems:c.RegroupWithOtherItems))throw new ArgumentException($"Design mark {group.Key} conflicts with a retained piece or its regrouping scope.");
            foreach(var t in group)
                if(issued.Any(i=>i.Id==t.Id && i.Signature==t.Signature && string.Equals(i.Mark,t.Before,StringComparison.OrdinalIgnoreCase)) && !string.Equals(t.Before,t.After,StringComparison.OrdinalIgnoreCase))throw new ArgumentException($"Unchanged issued member {t.Before} must retain its issued label.");
        }
        var map=targets.ToDictionary(t=>t.Id);
        var result=p with {
            Joists=p.Joists.Select(j=>map.TryGetValue(j.Id,out var t)?j with {PieceMark=t.After!,IsTemporaryMark=false,AutomaticMark=new(t.After!,t.Signature)}:j).ToImmutableArray(),
            Supports=p.Supports.Select(g=>map.TryGetValue(g.Id,out var t)?g with {GirderMark=new(t.After!,t.Signature)}:g).ToImmutableArray()};
        result.Validate();
        var changes=targets.Select(t=>new CombinedMarkChange(t.Id,t.Kind,t.Plan,t.Before,t.After!,t.Designation,"Entered design mark; property identity checked"))
            .Concat(joists.Where(j=>!ids.Contains(j.Id)).Select(j=>new CombinedMarkChange(j.Id,"Joist",j.PlanId,j.PieceMark,j.PieceMark,j.Definition.Designation,"Kept existing mark")))
            .Concat(girders.Where(g=>!ids.Contains(g.Id)).Select(g=>new CombinedMarkChange(g.Id,"Girder",g.PlanId,g.GirderMark!.PieceMark,g.GirderMark.PieceMark,g.Section??"","Kept existing mark"))).ToImmutableArray();
        return new(p,result,changes,[],BomProjection.BuildDraft(result).Where(r=>r.NeedsRemark).Sum(r=>r.Quantity)+result.Supports.Count(g=>GirderDetailing.NeedsRemark(result,g)));
    }
}
