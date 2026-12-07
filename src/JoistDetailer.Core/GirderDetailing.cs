using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace JoistDetailer.Core;

public sealed record GirderPanelPoint(string Tag,Length Station,decimal? TotalKips,decimal? LiveKips);
public sealed record GirderDetail(Length Depth,EndDetail Left,EndDetail Right,ImmutableArray<GirderPanelPoint> Panels,ImmutableArray<PieceNote> Notes)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GirderSectionAssignment? LeftSection {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GirderSectionAssignment? RightSection {get;init;}
}
public sealed record GirderBomRow(string Mark,int Quantity,SupportElement Prototype,bool NeedsRemark,ImmutableSortedDictionary<string,int> ByPlan);
public sealed record GirderMarkOptions(string Prefix="G",int Start=1,string? Plan=null,ImmutableArray<Guid> Selected=default,bool ReuseRetained=true)
{
    public ImmutableArray<string> ReservedMarks {get;init;}=[];
    public string? Division { get; init; }
    public bool ReplaceExisting { get; init; } = true;
    public bool ReuseInScope { get; init; } = true;
    public MarkScanCorner Corner { get; init; } = MarkScanCorner.BottomLeft;
    public MarkLevelOrder LevelOrder { get; init; } = MarkLevelOrder.PlanName;
}
public sealed record GirderMarkChange(Guid Id,string Name,string Plan,string Before,string After,string Designation) { public string Reason { get; init; } = "Property group"; }
public sealed record GirderMarkPreview(ProjectSnapshot Source,ProjectSnapshot Result,ImmutableArray<GirderMarkChange> Changes);

public static class GirderDetailing
{
    // Snapshots and their issue arrays are immutable; avoid reparsing every archive for each canvas label.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProjectSnapshot,SupportElement[]> issuedCache=new();
    public static Length Span(SupportElement s)
    {
        if(s.Kind!=SupportKind.JoistGirder || s.Start==s.End) throw new ArgumentException("Choose a girder with two distinct endpoints.");
        if(s.Start.X!=s.End.X && s.Start.Y!=s.End.Y) throw new NotSupportedException("Detailed girders currently require horizontal or vertical plan geometry.");
        return new(decimal.Abs(s.Start.X==s.End.X?(s.End.Y-s.Start.Y).Inches:(s.End.X-s.Start.X).Inches));
    }
    public static Length Overall(SupportElement s)=>Span(s)+s.GirderDetail!.Left.TopExtension+s.GirderDetail.Right.TopExtension;
    public static PlanPoint PanelPosition(SupportElement s,Length distance)
    {
        if(distance.Inches<0 || distance.Inches>Span(s).Inches) throw new ArgumentException("Panel station lies outside the girder reference span.");
        return new(s.Start.X+distance*Math.Sign((s.End.X-s.Start.X).Inches),s.Start.Y+distance*Math.Sign((s.End.Y-s.Start.Y).Inches));
    }
    internal static void Validate(SupportElement s,ProjectSnapshot p)
    {
        if(s.GirderDetail is not {} d) {if(s.GirderMark is not null) throw new ArgumentException("A girder mark requires detailed girder data."); return;}
        ArgumentException.ThrowIfNullOrWhiteSpace(s.Section); ArgumentNullException.ThrowIfNull(d.Left); ArgumentNullException.ThrowIfNull(d.Right); d.Left.Validate(); d.Right.Validate();
        GirderSections.Validate(p,s);
        if(d.Depth.Inches<=0 || Overall(s).Inches<=0) throw new ArgumentException("Girder depth and horizontal overall length must be positive.");
        if(d.Panels.IsDefault || d.Notes.IsDefault || d.Panels.Length>1000) throw new ArgumentException("Initialize girder panels/notes; use at most 1000 panel points.");
        var tags=new HashSet<string>(StringComparer.OrdinalIgnoreCase); var stations=new HashSet<Length>();
        foreach(var panel in d.Panels)
        {
            ArgumentNullException.ThrowIfNull(panel); ArgumentException.ThrowIfNullOrWhiteSpace(panel.Tag);
            if(!tags.Add(panel.Tag.Trim()) || !stations.Add(panel.Station)) throw new ArgumentException("Girder panel tags and stations must be unique.");
            _=PanelPosition(s,panel.Station);
            if(panel.TotalKips<0 || panel.LiveKips<0 || panel.TotalKips is {} total && panel.LiveKips>total) throw new ArgumentException("Recorded panel loads must be nonnegative; live load cannot exceed recorded total load.");
        }
        foreach(var note in d.Notes)
        {
            ArgumentNullException.ThrowIfNull(note); ArgumentException.ThrowIfNullOrWhiteSpace(note.Code); ArgumentException.ThrowIfNullOrWhiteSpace(note.ContentRevision);
            if(NoteStatus(note,p)==NoteAssignmentStatus.Incompatible) throw new ArgumentException($"Note {note.Code} is not assignable to a girder.");
        }
        if(s.GirderMark is {} mark)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(mark.PieceMark);
            if(mark.Signature is null || mark.Signature.Length!=64 || !mark.Signature.All(Uri.IsHexDigit)) throw new ArgumentException("Invalid girder mark fingerprint.");
        }
    }
    public static NoteAssignmentStatus NoteStatus(PieceNote assignment,ProjectSnapshot p)
    {
        var n=p.NoteLibrary.FirstOrDefault(n=>string.Equals(n.Code,assignment.Code,StringComparison.OrdinalIgnoreCase) && n.Revision==assignment.ContentRevision);
        return n is null?NoteAssignmentStatus.Unresolved:n.Type is ProjectNoteType.GirderOnly or ProjectNoteType.JoistAndGirder?NoteAssignmentStatus.Resolved:NoteAssignmentStatus.Incompatible;
    }
    public static string Signature(SupportElement s)
    {
        var d=s.GirderDetail ?? throw new ArgumentException("Add girder details first.");
        string? L(Length? v)=>v?.Inches.ToString("G29",CultureInfo.InvariantCulture);
        object End(EndDetail e)=>new {Extension=L(e.TopExtension),e.SeatType,Clearance=L(e.Clearance),BearingDepth=L(e.BearingDepth),SeatHole=L(e.SeatHole),BCX=L(e.BottomChordExtension)};
        var value=new {s.Section,Width=L(s.SectionWidth),Span=L(Span(s)),Depth=L(d.Depth),Left=End(d.Left),Right=End(d.Right),
            Panels=d.Panels.OrderBy(t=>t.Station.Inches).Select(t=>new {t.Tag,Station=L(t.Station),Total=t.TotalKips?.ToString("G29",CultureInfo.InvariantCulture),Live=t.LiveKips?.ToString("G29",CultureInfo.InvariantCulture)}),d.Notes};
        var serialized=JsonSerializer.Serialize(value);
        if(d.Left.Connection is {} lc) serialized+="|LC21:"+SeatConnections.Signature(lc);
        if(d.Right.Connection is {} rc) serialized+="|RC21:"+SeatConnections.Signature(rc);
        if(d.Left.SectionParameters is {} lp)serialized+="|LP33:"+lp.Signature();
        if(d.Right.SectionParameters is {} rp)serialized+="|RP33:"+rp.Signature();
        if(d.LeftSection is {} ls)serialized+="|LS33:"+ls.Signature();
        if(d.RightSection is {} rs)serialized+="|RS33:"+rs.Signature();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(serialized)));
    }
    public static string Label(SupportElement s)=>s.GirderDetail is null?s.Name:s.GirderMark?.PieceMark ?? s.Name+" (unmarked)";
    public static IEnumerable<SupportElement> Issued(ProjectSnapshot p)=>issuedCache.GetValue(p,key=>key.Issues.SelectMany(i=>IssueHistory.ReadSnapshot(i).Supports.Where(s=>s.GirderDetail is not null)).ToArray());
    public static bool NeedsRemark(ProjectSnapshot p,SupportElement s)
    {
        if(s.GirderDetail is null) return false;
        if(s.GirderMark is not {} mark) return true;
        var signature=Signature(s);
        return mark.Signature!=signature || p.Joists.Any(j=>string.Equals(j.PieceMark,mark.PieceMark,StringComparison.OrdinalIgnoreCase))
            || p.Issues.SelectMany(i=>i.Pieces).Any(j=>string.Equals(j.Mark,mark.PieceMark,StringComparison.OrdinalIgnoreCase))
            || p.Supports.Any(o=>o.Id!=s.Id && o.GirderDetail is not null && string.Equals(o.GirderMark?.PieceMark,mark.PieceMark,StringComparison.OrdinalIgnoreCase) && Signature(o)!=signature)
            || Issued(p).Any(o=>string.Equals(o.GirderMark?.PieceMark,mark.PieceMark,StringComparison.OrdinalIgnoreCase) && Signature(o)!=signature);
    }
    public static ImmutableArray<GirderBomRow> Rows(ProjectSnapshot p)=>p.Supports.Where(s=>s.GirderDetail is not null)
        .GroupBy(s=>(Mark:s.GirderMark?.PieceMark.ToUpperInvariant() ?? "",Signature:Signature(s))).OrderBy(g=>g.Key.Mark,StringComparer.Ordinal)
        .Select(g=>new GirderBomRow(g.First().GirderMark?.PieceMark ?? "Unmarked",g.Count(),g.First(),g.Any(s=>NeedsRemark(p,s)),g.GroupBy(s=>s.PlanId).ToImmutableSortedDictionary(x=>x.Key,x=>x.Count()))).ToImmutableArray();
    public static ImmutableArray<string> OutputIssues(ProjectSnapshot p,string? plan=null)=>p.Supports.Where(s=>s.GirderDetail is not null && (plan is null || s.PlanId==plan))
        .SelectMany(s=>(NeedsRemark(p,s)?new[] {$"Girder {s.Name} requires marking / re-marking."}:[])
            .Concat(s.GirderDetail!.Notes.Where(n=>NoteStatus(n,p)!=NoteAssignmentStatus.Resolved).Select(n=>$"Girder {s.Name}: unresolved note {n.Code} / {n.ContentRevision}."))
            .Concat(GirderSections.OutputIssues(p,s))).Distinct().ToImmutableArray();
    public static void EnsureReady(ProjectSnapshot p)
    {var issues=OutputIssues(p); if(!issues.IsEmpty) throw new InvalidOperationException(string.Join("\n",issues));}
    public static GirderMarkPreview PreviewMarks(ProjectSnapshot p,GirderMarkOptions options)
    {
        p.Validate(); if(!Regex.IsMatch(options.Prefix,"^[A-Za-z][A-Za-z_-]{0,15}$") || options.Start<1) throw new ArgumentException("Use a letter prefix (up to 16 characters) and a positive starting number.");
        var all=p.Supports.Where(s=>s.GirderDetail is not null).ToArray(); var selected=options.Selected.IsDefault?[]:options.Selected.ToHashSet();
        if(selected.Except(all.Select(s=>s.Id)).Any()) throw new ArgumentException("Select detailed girders.");
        if(!Enum.IsDefined(options.Corner) || !Enum.IsDefined(options.LevelOrder)) throw new ArgumentException("Choose valid marking orientation.");
        var scope=all.Where(s=>(options.Plan is null || s.PlanId==options.Plan) && (options.Division is null || s.DivisionId==options.Division) && (selected.Count==0 || selected.Contains(s.Id))).ToArray();
        if(scope.Length==0) throw new ArgumentException("No detailed girders in the selected scope.");
        var scopeIds=scope.Select(s=>s.Id).ToHashSet();
        var targets=scope.Where(s=>options.ReplaceExisting || s.GirderMark is null)
            .OrderBy(s=>CombinedPieceMarker.LevelRank(p,s.PlanId,options.LevelOrder))
            .ThenBy(s=>(s.Start.Y.Inches/2+s.End.Y.Inches/2)*(options.Corner is MarkScanCorner.TopLeft or MarkScanCorner.TopRight?-1:1))
            .ThenBy(s=>(s.Start.X.Inches/2+s.End.X.Inches/2)*(options.Corner is MarkScanCorner.TopRight or MarkScanCorner.BottomRight?-1:1)).ThenBy(s=>s.Id).ToArray();
        var ids=targets.Select(s=>s.Id).ToHashSet(); var retained=all.Where(s=>!ids.Contains(s.Id)).ToArray();
        var reserved=p.Joists.Select(j=>j.PieceMark).Concat(p.Issues.SelectMany(i=>i.Pieces).Select(j=>j.Mark)).Concat(Issued(p).Select(s=>s.GirderMark?.PieceMark ?? "")).Concat(retained.Select(s=>s.GirderMark?.PieceMark ?? "")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var reusable=new Dictionary<string,string>();
        if(options.ReservedMarks.IsDefault || options.ReservedMarks.Any(string.IsNullOrWhiteSpace))throw new ArgumentException("Mark reservations must contain nonempty labels.");
        reserved.UnionWith(options.ReservedMarks);
        foreach(var group in retained.Where(s=>s.GirderMark is not null).GroupBy(s=>s.GirderMark!.PieceMark,StringComparer.OrdinalIgnoreCase))
            if(group.All(s=>!NeedsRemark(p,s) && (scopeIds.Contains(s.Id)?options.ReuseInScope:options.ReuseRetained)))
                reusable.TryAdd(Signature(group.First()),group.First().GirderMark!.PieceMark);
        var issued=Issued(p).ToArray();
        var ownIssued=targets.Where(s=>s.GirderMark is {} m && m.Signature==Signature(s)
            && issued.Any(i=>string.Equals(i.GirderMark?.PieceMark,m.PieceMark,StringComparison.OrdinalIgnoreCase) && Signature(i)==m.Signature)
            && !issued.Concat(retained).Any(i=>string.Equals(i.GirderMark?.PieceMark,m.PieceMark,StringComparison.OrdinalIgnoreCase) && Signature(i)!=m.Signature)
            && !p.Joists.Any(j=>string.Equals(j.PieceMark,m.PieceMark,StringComparison.OrdinalIgnoreCase)))
            .ToDictionary(s=>s.Id,s=>s.GirderMark!.PieceMark);
        long counter=options.Start; var replacements=new Dictionary<Guid,SupportElement>(); var changes=ImmutableArray.CreateBuilder<GirderMarkChange>();
        foreach(var group in targets.GroupBy(Signature))
        {
            var mark=group.Where(s=>ownIssued.ContainsKey(s.Id)).Select(s=>ownIssued[s.Id]).OrderBy(m=>m,StringComparer.Ordinal).FirstOrDefault();
            if(mark is null && !reusable.TryGetValue(group.Key,out mark))
            { do {if(counter>int.MaxValue) throw new ArgumentException("Girder mark numbers exhausted."); mark=options.Prefix+counter++;} while(!reserved.Add(mark)); }
            foreach(var s in group) {var assigned=ownIssued.GetValueOrDefault(s.Id,mark); replacements[s.Id]=s with {GirderMark=new(assigned,group.Key)}; changes.Add(new(s.Id,s.Name,s.PlanId,s.GirderMark?.PieceMark ?? "Unmarked",assigned,s.Section!));}
        }
        foreach(var s in scope.Where(s=>!ids.Contains(s.Id))) changes.Add(new(s.Id,s.Name,s.PlanId,s.GirderMark!.PieceMark,s.GirderMark.PieceMark,s.Section!) {Reason="Kept existing mark"});
        var result=p with {Supports=p.Supports.Select(s=>replacements.GetValueOrDefault(s.Id,s)).ToImmutableArray()}; result.Validate();
        return new(p,result,changes.ToImmutable());
    }
}
