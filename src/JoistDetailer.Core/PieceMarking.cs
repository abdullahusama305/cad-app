using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace JoistDetailer.Core;

public enum MarkScanCorner { BottomLeft, BottomRight, TopLeft, TopRight }
public sealed record AutomaticMarkAssignment(string PieceMark, string Signature);

/// <summary>Exact equality of the currently modeled fabrication properties; no engineering tolerance is implied.</summary>
public static class PieceIdentity
{
    public static string Signature(JoistInstance j,ProjectSnapshot p)=>BridgingPieceIdentity.Combine(Signature(j),BridgingPieceIdentity.Fingerprint(p,j.Id));
    public static bool IsStale(JoistInstance j,ProjectSnapshot p)=>j.AutomaticMark is {} stamp && (stamp.PieceMark!=j.PieceMark || stamp.Signature!=Signature(j,p));
    public static string Signature(JoistInstance joist)
    {
        var d = joist.Definition;
        static string? L(Length? length) => length?.Inches.ToString("G29", CultureInfo.InvariantCulture);
        static object E(EndDetail e) => new { Extension = L(e.TopExtension), e.SeatType,
            Clearance = L(e.Clearance), Bearing = L(e.BearingDepth), Hole = L(e.SeatHole), Bcx = L(e.BottomChordExtension) };
        var data = new { joist.IsTieJoist, d.Designation, Reference = L(d.ReferenceLength), d.ReferenceBasis,
            Left = E(d.Left), Right = E(d.Right), d.LeftTemplate, d.RightTemplate, d.Slope, d.Notes };
        var serialized = JsonSerializer.Serialize(data);
        // Preserve legacy fingerprints when the new optional fields are absent.
        if (d.Loads is { } loads) serialized += "|PLF:"+loads.TotalPlf.ToString("G29",CultureInfo.InvariantCulture)+":"+loads.LivePlf.ToString("G29",CultureInfo.InvariantCulture);
        if (d.TableInputs is { } input) serialized += "|TABLE:"+L(input.SpanAdjustment)+":"+input.TotalIncludesSelfWeight+":"+input.LiveDeflectionRatio.ToString("G29",CultureInfo.InvariantCulture);
        if (d.SlopeGeometry is {} g) serialized += "|GEOMETRY20:"+string.Join(":",new[] {L(g.Rise),L(g.LeftSeatRun),L(g.RightSeatRun),L(g.LeftSeatWidth),L(g.RightSeatWidth)});
        if (d.EndSkew is {} skew) serialized += "|SKEW20:"+skew.LeftRatio?.ToString("G29",CultureInfo.InvariantCulture)+":"+skew.RightRatio?.ToString("G29",CultureInfo.InvariantCulture);
        if(d.Left.Connection is {} lc) serialized+="|LC21:"+SeatConnections.Signature(lc);
        if(d.Right.Connection is {} rc) serialized+="|RC21:"+SeatConnections.Signature(rc);
        if(d.Left.SectionParameters is {} lp)serialized+="|LP33:"+lp.Signature();
        if(d.Right.SectionParameters is {} rp)serialized+="|RP33:"+rp.Signature();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(serialized)));
    }

    public static bool IsStale(JoistInstance joist) => joist.AutomaticMark is { } stamp
        && (stamp.PieceMark != joist.PieceMark || stamp.Signature != Signature(joist));
}

public sealed record PieceMarkingOptions
{
    public ImmutableArray<string> ReservedMarks {get;init;}=[];
    public string JoistPrefix { get; init; } = "J";
    public string TiePrefix { get; init; } = "TJ";
    public int StartNumber { get; init; } = 1;
    public int TieStartNumber { get; init; } = 1;
    public bool ContinuousTieNumbers { get; init; } = true;
    public MarkScanCorner Corner { get; init; } = MarkScanCorner.BottomLeft;
    public string? PlanId { get; init; }
    public string? DivisionId { get; init; }
    public MarkLevelOrder LevelOrder { get; init; } = MarkLevelOrder.PlanName;
    public bool SelectedOnly { get; init; }
    public ImmutableArray<Guid> SelectedIds { get; init; } = [];
    public bool ReplaceExisting { get; init; } = true;
    public bool RegroupWithRetainedItems { get; init; } = true;
    public bool RegroupWithOtherItems { get; init; }
}

public sealed record PieceMarkChange(Guid Id, string Plan, string Before, string After,
    string Designation, string Notes, bool IsTieJoist, bool HasPlacement, string Reason);
public sealed record PieceMarkingPreview(ProjectSnapshot Source, ProjectSnapshot Result,
    ImmutableArray<PieceMarkChange> Changes, int ScopeCount, int RemainingReviewCount);

public static class PieceMarker
{
    public static PieceMarkingPreview Preview(ProjectSnapshot project, PieceMarkingOptions options)
    {
        project.Validate(); ArgumentNullException.ThrowIfNull(options);
        foreach (var prefix in new[] { options.JoistPrefix, options.TiePrefix })
            if (prefix is null || !Regex.IsMatch(prefix, "^[A-Za-z][A-Za-z_-]{0,15}$"))
                throw new ArgumentException("Prefixes must have 1–16 letters, hyphens or underscores, starting with a letter.");
        if (string.Equals(options.JoistPrefix, options.TiePrefix, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Joist and tie-joist prefixes must differ.");
        if (options.StartNumber < 1 || options.TieStartNumber < 1)
            throw new ArgumentException("Start numbers must be positive whole numbers.");
        if (!Enum.IsDefined(options.LevelOrder)) throw new ArgumentException("Choose a level order.");
        if (!Enum.IsDefined(options.Corner)) throw new ArgumentException("Choose a scan corner.");
        if (options.SelectedIds.IsDefault) throw new ArgumentException("Selection must be initialized.");
        var ids = options.SelectedIds.ToHashSet();
        if (options.SelectedOnly && (ids.Count == 0 || !ids.IsSubsetOf(project.Joists.Select(j => j.Id).ToHashSet())))
            throw new ArgumentException("Select existing joists to mark.");
        var scope = project.Joists.Where(j => (options.PlanId is null || j.PlanId == options.PlanId)
            && (options.DivisionId is null || j.SequenceId == options.DivisionId)
            && (!options.SelectedOnly || ids.Contains(j.Id))).ToArray();
        if (scope.Length == 0) throw new ArgumentException("There are no joists in this marking scope.");
        var scopeIds = scope.Select(j => j.Id).ToHashSet();
        var targets = scope.Where(j => options.ReplaceExisting || j.IsTemporaryMark).ToArray();
        var targetIds = targets.Select(j => j.Id).ToHashSet();
        var retained = project.Joists.Where(j => !targetIds.Contains(j.Id)).ToArray();
        var signatures = project.Joists.ToDictionary(j => j.Id, j=>PieceIdentity.Signature(j,project));
        var reserved = retained.Select(j => j.PieceMark).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if(options.ReservedMarks.IsDefault || options.ReservedMarks.Any(string.IsNullOrWhiteSpace))throw new ArgumentException("Mark reservations must contain nonempty labels.");
        reserved.UnionWith(options.ReservedMarks);
        var reusable = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var issued in project.Issues.SelectMany(i => i.Pieces)) reserved.Add(issued.Mark);
        foreach(var girder in project.Supports.Concat(GirderDetailing.Issued(project)).Where(s=>s.GirderMark is not null)) reserved.Add(girder.GirderMark!.PieceMark);
        foreach (var group in retained.GroupBy(j => j.PieceMark, StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            if(project.Supports.Concat(GirderDetailing.Issued(project)).Any(s=>string.Equals(s.GirderMark?.PieceMark,group.Key,StringComparison.OrdinalIgnoreCase))) continue;
            // A retained mark can only be reused if its entire group is consistent and permitted by scope.
            if (group.Any(j => j.IsTemporaryMark || PieceIdentity.IsStale(j,project)
                || (scopeIds.Contains(j.Id) ? !options.RegroupWithRetainedItems : !options.RegroupWithOtherItems))) continue;
            var signature = signatures[group.First().Id];
            if (group.Any(j => signatures[j.Id] != signature)) continue;
            reusable.TryAdd(signature, group.First().PieceMark);
        }
        var number = (long)options.StartNumber;
        var tieNumber = (long)options.TieStartNumber;
        string Allocate(bool tie)
        {
            var prefix = tie ? options.TiePrefix : options.JoistPrefix;
            ref var counter = ref (tie && !options.ContinuousTieNumbers ? ref tieNumber : ref number);
            while (counter <= int.MaxValue)
            {
                var suffix = (counter++).ToString(CultureInfo.InvariantCulture);
                var mark = prefix + suffix;
                if (reserved.Contains(mark) || options.ContinuousTieNumbers
                    && (reserved.Contains(options.JoistPrefix + suffix) || reserved.Contains(options.TiePrefix + suffix))) continue;
                reserved.Add(mark); return mark;
            }
            throw new ArgumentException("No mark numbers remain within the supported integer range. Choose a lower start number.");
        }
        var assignments = new Dictionary<Guid, JoistInstance>();
        var changes = ImmutableArray.CreateBuilder<PieceMarkChange>();
        // An unchanged issued piece keeps its own label even when another matching
        // (new or previously issued) piece is encountered earlier in the scan.
        var issuedTargets = targets.Where(j => project.Issues.SelectMany(i => i.Pieces).Any(p =>
            string.Equals(p.Mark,j.PieceMark,StringComparison.OrdinalIgnoreCase) && p.Signature == signatures[j.Id])
            && !IssueHistory.Conflicts(project,j.PieceMark,signatures[j.Id])).ToDictionary(j => j.Id,j => j.PieceMark);
        var groupMarks = targets.Where(j => issuedTargets.ContainsKey(j.Id)).OrderBy(j => j.PieceMark,StringComparer.Ordinal)
            .GroupBy(j => signatures[j.Id]).ToDictionary(g => g.Key,g => g.First().PieceMark,StringComparer.Ordinal);
        var ordered = targets.Select(j =>
        {
            var pair = j.Placement is null ? ((PlanPoint Start, PlanPoint End)?)null
                : PlacementOperations.Resolve(j.Placement, project.Supports, j.PlanId);
            return (Joist:j, X:pair is { } p ? p.Start.X.Inches / 2 + p.End.X.Inches / 2 : 0m,
                Y:pair is { } q ? q.Start.Y.Inches / 2 + q.End.Y.Inches / 2 : 0m);
        }).OrderBy(p => CombinedPieceMarker.LevelRank(project,p.Joist.PlanId,options.LevelOrder)).ThenBy(p => p.Joist.Placement is null)
          .ThenBy(p => options.Corner is MarkScanCorner.TopLeft or MarkScanCorner.TopRight ? -p.Y : p.Y)
          .ThenBy(p => options.Corner is MarkScanCorner.BottomRight or MarkScanCorner.TopRight ? -p.X : p.X)
          .ThenBy(p => p.Joist.Id);
        foreach (var item in ordered)
        {
            var joist = item.Joist; var signature = signatures[joist.Id];
            string reason;
            string? mark;
            if (issuedTargets.TryGetValue(joist.Id,out mark)) reason = "Preserves issued mark";
            else if (groupMarks.TryGetValue(signature, out mark)) reason = "Matches a piece in this run";
            else
            {
                if (reusable.TryGetValue(signature, out mark) && !IssueHistory.Conflicts(project,mark,signature)) reason = "Reuses a retained mark";
                else { mark = Allocate(joist.IsTieJoist); reason = "New property group"; }
                groupMarks.Add(signature, mark);
            }
            assignments.Add(joist.Id, joist with { PieceMark = mark, IsTemporaryMark = false,
                AutomaticMark = new AutomaticMarkAssignment(mark, signature) });
            changes.Add(Row(joist, mark, reason));
        }
        foreach (var joist in scope.Where(j => !targetIds.Contains(j.Id))) changes.Add(Row(joist, joist.PieceMark, "Kept existing mark"));
        var result = project with { Joists = project.Joists.Select(j => assignments.GetValueOrDefault(j.Id, j)).ToImmutableArray() };
        result.Validate();
        return new(project, result, changes.ToImmutable(), scope.Length,
            BomProjection.BuildDraft(result).Where(r => r.NeedsRemark).Sum(r => r.Quantity));
    }

    private static PieceMarkChange Row(JoistInstance j, string mark, string reason) => new(j.Id, j.PlanId,
        j.PieceMark, mark, j.Definition.Designation,
        string.Join(", ", j.Definition.Notes.Select(n => n.Code + " / " + n.ContentRevision)),
        j.IsTieJoist, j.Placement is not null, reason);
}
