using System.Collections.Immutable;
namespace JoistDetailer.Core;

public enum MarkLevelOrder { PlanName, BottomToTop, TopToBottom }
public sealed record CombinedMarkingOptions
{
    public bool Joists { get; init; } = true;
    public bool Girders { get; init; } = true;
    public bool UseDesignMarks {get;init;}
    public PieceMarkingOptions Common { get; init; } = new() { LevelOrder=MarkLevelOrder.BottomToTop };
    public string GirderPrefix { get; init; } = "G";
    public int GirderStart { get; init; } = 1;
}
public sealed record CombinedMarkChange(Guid Id,string Kind,string Plan,string Before,string After,string Designation,string Reason);
public sealed record CombinedMarkingPreview(ProjectSnapshot Source,ProjectSnapshot Result,
    ImmutableArray<CombinedMarkChange> Changes,ImmutableArray<string> Warnings,int RemainingReviewCount);

public static class CombinedPieceMarker
{
    // Missing elevations follow recorded levels, ordered by name. Never infer level from a plan name.
    internal static int LevelRank(ProjectSnapshot project,string plan,MarkLevelOrder order)
    {
        var names=DrawingPlans.Names(project);
        if(order==MarkLevelOrder.PlanName) return names.IndexOf(plan);
        return names.OrderBy(n=>DrawingPlans.Find(project,n)?.Elevation is null)
            .ThenBy(n=>(DrawingPlans.Find(project,n)?.Elevation?.Inches ?? 0)*(order==MarkLevelOrder.TopToBottom?-1:1))
            .ThenBy(n=>n,StringComparer.Ordinal).ToList().IndexOf(plan);
    }
    public static CombinedMarkingPreview Preview(ProjectSnapshot project,CombinedMarkingOptions options)
    {
        project.Validate(); ArgumentNullException.ThrowIfNull(options); ArgumentNullException.ThrowIfNull(options.Common);
        var c=options.Common;
        if(!options.Joists && !options.Girders) throw new ArgumentException("Select Joists, Girders, or both.");
        if(!Enum.IsDefined(c.LevelOrder) || !Enum.IsDefined(c.Corner)) throw new ArgumentException("Choose a valid level order and scan corner.");
        if(c.SelectedIds.IsDefault) throw new ArgumentException("Selection must be initialized.");
        var eligible=project.Joists.Select(j=>j.Id).Concat(project.Supports.Where(s=>s.Kind==SupportKind.JoistGirder).Select(s=>s.Id)).ToHashSet();
        if(c.SelectedOnly && (c.SelectedIds.IsEmpty || c.SelectedIds.Any(id=>!eligible.Contains(id)))) throw new ArgumentException("Select existing joists or girders.");
        if(!options.UseDesignMarks && options.Joists && options.Girders && new[]{c.JoistPrefix,c.TiePrefix}.Any(p=>string.Equals(p,options.GirderPrefix,StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Use different prefixes for joists, tie joists and girders.");
        bool Scope(Guid id,string plan,string division)=>(c.PlanId is null || c.PlanId==plan) && (c.DivisionId is null || c.DivisionId==division) && (!c.SelectedOnly || c.SelectedIds.Contains(id));
        var joists=project.Joists.Where(j=>options.Joists && Scope(j.Id,j.PlanId,j.SequenceId)).ToArray();
        var girders=project.Supports.Where(s=>options.Girders && s.Kind==SupportKind.JoistGirder && Scope(s.Id,s.PlanId,s.DivisionId)).ToArray();
        if(joists.Length+girders.Length==0) throw new ArgumentException("No enabled members in this marking scope.");
        if(girders.Any(s=>s.GirderDetail is null)) throw new ArgumentException("Record girder details before marking: "+string.Join(", ",girders.Where(s=>s.GirderDetail is null).Select(s=>s.Name)));
        if(options.UseDesignMarks)return DesignMarks.Preview(project,options,joists,girders);
        var result=project; var changes=ImmutableArray.CreateBuilder<CombinedMarkChange>();
        if(joists.Length>0)
        {
            var preview=PieceMarker.Preview(result,c with {SelectedOnly=true,SelectedIds=joists.Select(j=>j.Id).ToImmutableArray()});
            result=preview.Result;
            changes.AddRange(preview.Changes.Select(r=>new CombinedMarkChange(r.Id,r.IsTieJoist?"Tie joist":"Joist",r.Plan,r.Before,r.After,r.Designation,r.Reason)));
        }
        if(girders.Length>0)
        {
            var preview=GirderDetailing.PreviewMarks(result,new(options.GirderPrefix,options.GirderStart,c.PlanId,girders.Select(s=>s.Id).ToImmutableArray(),c.RegroupWithOtherItems)
            {Division=c.DivisionId,ReplaceExisting=c.ReplaceExisting,ReuseInScope=c.RegroupWithRetainedItems,Corner=c.Corner,LevelOrder=c.LevelOrder});
            result=preview.Result;
            changes.AddRange(preview.Changes.Select(r=>new CombinedMarkChange(r.Id,"Girder",r.Plan,r.Before,r.After,r.Designation,r.Reason)));
        }
        var warnings=ImmutableArray.CreateBuilder<string>();
        var scopedPlans=joists.Select(j=>j.PlanId).Concat(girders.Select(s=>s.PlanId)).Distinct().ToArray();
        if(c.LevelOrder!=MarkLevelOrder.PlanName && scopedPlans.Length>1 && scopedPlans.Any(n=>DrawingPlans.Find(project,n)?.Elevation is null))
            warnings.Add("Plans without a recorded elevation follow the known levels in name order. Set elevations in Plans and drawing sheets for level ordering.");
        return new(project,result,changes.ToImmutable(),warnings.ToImmutable(),BomProjection.BuildDraft(result).Where(r=>r.NeedsRemark).Sum(r=>r.Quantity)+result.Supports.Count(s=>GirderDetailing.NeedsRemark(result,s)));
    }
}
