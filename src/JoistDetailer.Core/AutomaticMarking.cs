using System.Collections.Immutable;
using System.Text.RegularExpressions;
namespace JoistDetailer.Core;

public sealed record AutomaticMarkingPolicy(string JoistPrefix="J",string TiePrefix="TJ",string GirderPrefix="G",int StartNumber=1,bool ContinuousTieNumbers=true)
{
    public void Validate()
    {
        var prefixes=new[]{JoistPrefix,TiePrefix,GirderPrefix};
        if(prefixes.Any(p=>p is null || !Regex.IsMatch(p,"^[A-Za-z][A-Za-z_-]{0,15}$")) || prefixes.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=3 || StartNumber<1)
            throw new ArgumentException("Automatic marking needs three different letter prefixes (1–16 characters) and a positive starting number.");
    }
}

/// <summary>Stable automatic maintenance of modeled piece identity; does not classify tie joists.</summary>
public static class AutomaticMarking
{
    public static ProjectSnapshot Update(ProjectSnapshot before,ProjectSnapshot next)
    {
        if(next.AutomaticMarking is not {} policy)return next;
        policy.Validate();
        var reserved=before.Joists.Select(j=>j.PieceMark).Concat(before.Supports.Where(s=>s.GirderMark is not null).Select(s=>s.GirderMark!.PieceMark))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToImmutableArray();
        var targets=next.Joists.Where(j=>j.AutomaticMark is null || j.IsTemporaryMark || PieceIdentity.IsStale(j,next)
            || IssueHistory.Conflicts(next,j.PieceMark,PieceIdentity.Signature(j,next))
            || next.Supports.Concat(GirderDetailing.Issued(next)).Any(s=>string.Equals(s.GirderMark?.PieceMark,j.PieceMark,StringComparison.OrdinalIgnoreCase))).Select(j=>j.Id).ToHashSet();
        // Corrupt/conflicting imported groups without a visibly changed member need a fresh consistent allocation.
        foreach(var group in next.Joists.GroupBy(j=>j.PieceMark,StringComparer.OrdinalIgnoreCase))
            if(group.Select(j=>PieceIdentity.Signature(j,next)).Distinct().Skip(1).Any() && !group.Any(j=>targets.Contains(j.Id)))targets.UnionWith(group.Select(j=>j.Id));
        if(targets.Count>0)next=PieceMarker.Preview(next,new(){JoistPrefix=policy.JoistPrefix,TiePrefix=policy.TiePrefix,StartNumber=policy.StartNumber,TieStartNumber=policy.StartNumber,
            ContinuousTieNumbers=policy.ContinuousTieNumbers,SelectedOnly=true,SelectedIds=targets.ToImmutableArray(),ReplaceExisting=true,RegroupWithOtherItems=true,ReservedMarks=reserved}).Result;
        var girders=next.Supports.Where(s=>s.GirderDetail is not null && (s.GirderMark is null || s.GirderMark.Signature!=GirderDetailing.Signature(s)
            || next.Joists.Any(j=>string.Equals(j.PieceMark,s.GirderMark.PieceMark,StringComparison.OrdinalIgnoreCase))
            || next.Issues.SelectMany(i=>i.Pieces).Any(j=>string.Equals(j.Mark,s.GirderMark.PieceMark,StringComparison.OrdinalIgnoreCase))
            || GirderDetailing.Issued(next).Any(old=>string.Equals(old.GirderMark?.PieceMark,s.GirderMark.PieceMark,StringComparison.OrdinalIgnoreCase) && GirderDetailing.Signature(old)!=GirderDetailing.Signature(s))))
            .Select(s=>s.Id).ToHashSet();
        foreach(var group in next.Supports.Where(s=>s.GirderDetail is not null && s.GirderMark is not null).GroupBy(s=>s.GirderMark!.PieceMark,StringComparer.OrdinalIgnoreCase))
            if(group.Select(GirderDetailing.Signature).Distinct().Skip(1).Any() && !group.Any(s=>girders.Contains(s.Id)))girders.UnionWith(group.Select(s=>s.Id));
        if(girders.Count>0)next=GirderDetailing.PreviewMarks(next,new(policy.GirderPrefix,policy.StartNumber,Selected:girders.ToImmutableArray()){ReservedMarks=reserved}).Result;
        return next;
    }
}
