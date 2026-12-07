using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed partial class ProjectWorkspace
{
    public SupportElement AddBeamBetweenPoints(string plan,PlanPoint start,PlanPoint end,
        string? section = null,string division = "1")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plan);
        if (start == end) throw new ArgumentException("Choose two different beam endpoints.");
        plan = plan.Trim();
        if (Supports.Any(s => s.PlanId == plan && s.Kind == SupportKind.Beam && SameSegment(s.Start,s.End,start,end)))
            throw new ArgumentException("A beam already occupies these endpoints.");
        var names = Supports.Where(s => s.PlanId == plan).Select(s => s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var beam = new SupportElement(Guid.NewGuid(),plan,NextName(names,"B"),SupportKind.Beam,
            start,end,division.Trim(),BlankToNull(section),null,0);
        AddSupport(beam);
        return Supports.Single(s=>s.Id==beam.Id);
    }

    public ImmutableArray<JoistInstance> PreviewJoistRun(JoistRunRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Definition);MemberDrawing.Validate(request.DrawnLengthPercent);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Sequence);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.TemporaryMarkPrefix);
        var start = Supports.SingleOrDefault(s => s.Id == request.StartSupportId)
            ?? throw new KeyNotFoundException("First bearing support no longer exists.");
        var end = Supports.SingleOrDefault(s => s.Id == request.EndSupportId)
            ?? throw new KeyNotFoundException("Second bearing support no longer exists.");
        var placements = request.Stations is {} stations ? JoistRunLayout.CreateStations(start,end,stations.StartFirst,stations.EndFirst,stations.StartStep,stations.EndStep,request.Count)
            : JoistRunLayout.Create(start,end,request.FirstCoordinate,request.Spacing,request.Count,request.Direction);
        var names = Project.Joists.Select(j => j.PieceMark).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existing = Project.Joists.Where(j => j.PlanId == start.PlanId && j.Placement is not null)
            .Select(j => PlacementOperations.Resolve(j.Placement!,Supports,j.PlanId)).ToArray();
        var additions = placements.Select(p=>new JoistPlacement(p.Start with {NormalOffset=request.StartNormalOffset},p.End with {NormalOffset=request.EndNormalOffset})).Select(placement =>
        {
            var points = PlacementOperations.Resolve(placement,Supports,start.PlanId);
            if (existing.Any(pair => SameSegment(pair.Start,pair.End,points.Start,points.End)))
                throw new ArgumentException("A joist already occupies one of the run positions. Adjust the first coordinate, spacing or count.");
            return new JoistInstance(Guid.NewGuid(),start.PlanId,request.Sequence.Trim(),
                NextName(names,request.TemporaryMarkPrefix.Trim()),request.Definition with
                { ReferenceLength = PlacementOperations.DeriveReferenceLength(placement,Supports,start.PlanId) })
                { DrawnLengthPercent=request.DrawnLengthPercent,Placement = placement, IsTemporaryMark = true, IsTieJoist = request.IsTieJoist };
        }).Select(j=>JoistGeometry.Recalculate(TieJoists.Apply(Project,j),Supports)).ToImmutableArray();
        _ = BomProjection.BuildDraft(Project with { Joists = Project.Joists.AddRange(additions) });
        return additions;
    }

    public ImmutableArray<JoistInstance> AddJoistRun(JoistRunRequest request)
    {
        var additions = PreviewJoistRun(request);
        session.ApplyEdit(Project with { Joists = Project.Joists.AddRange(additions) });
        return additions.Select(j=>Project.Joists.Single(p=>p.Id==j.Id)).ToImmutableArray();
    }

    public int BulkEdit(IEnumerable<Guid> selectedIds,BatchChanges changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        var ids = selectedIds.ToHashSet();
        if (ids.Count == 0) throw new ArgumentException("Select supports or joists to update.");
        var known = Supports.Select(s => s.Id).Concat(Project.Joists.Select(j => j.Id)).ToHashSet();
        if (!ids.IsSubsetOf(known)) throw new KeyNotFoundException("A selected item no longer exists. Select the items again.");
        var supportChanges = changes.Supports;
        var joistChanges = changes.Joists;
        var selectedJoists = Project.Joists.Where(j => ids.Contains(j.Id)).ToArray();
        if (selectedJoists.Length > 0)
        {
            if (joistChanges.LeftTemplate is not null && joistChanges.LeftExtension is not null
                || joistChanges.RightTemplate is not null && joistChanges.RightExtension is not null)
                throw new ArgumentException("Choose either a template change or a manual extension for each end, not both.");
            if (!Enum.IsDefined(joistChanges.NoteAction)) throw new ArgumentException("Unknown note action.");
            if (joistChanges.TemporaryMarkPrefix is not null)
                ArgumentException.ThrowIfNullOrWhiteSpace(joistChanges.TemporaryMarkPrefix);
        }
        var supports = Supports.Select(s => !ids.Contains(s.Id) ? s : s with
        {
            Section = supportChanges.Section is { } section ? BlankToNull(section.Value) : s.Section,
            DesignationEvidence = supportChanges.Section is {} name && supportChanges.UnverifiedReason is {} reason && !string.IsNullOrWhiteSpace(name.Value) ? ApprovedDesignations.Retain(name.Value.Trim(),ApprovedDesignations.SupportCategory(s),reason) : s.DesignationEvidence,
            DivisionId = supportChanges.Division is { } division ? division.Value.Trim() : s.DivisionId,
            RotationDegrees = s.Kind == SupportKind.Column ? supportChanges.Rotation?.Value ?? s.RotationDegrees : s.RotationDegrees,
            Thickness = s.Kind == SupportKind.ConcreteWall && supportChanges.Thickness is { } thickness ? thickness.Value : s.Thickness
        }).ToImmutableArray();
        var names = Project.Joists.Select(j => j.PieceMark).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var joists = Project.Joists.Select(joist =>
        {
            if (!ids.Contains(joist.Id)) return joist;
            var definition = joist.Definition;
            definition = definition with
            {
                Designation = joistChanges.Designation is { } designation ? designation.Value.Trim() : definition.Designation,
                DesignationEvidence = joistChanges.Designation is {} name && joistChanges.UnverifiedReason is {} reason ? ApprovedDesignations.Retain(name.Value.Trim(),ApprovedDesignations.JoistCategory(name.Value.Trim()),reason) : definition.DesignationEvidence,
                SlopeGeometry = joistChanges.SlopeGeometry is {} geometry ? geometry.Value : definition.SlopeGeometry,
                Slope = joistChanges.Slope is { } slope ? BlankToNull(slope.Value) : definition.Slope
            };
            if (joistChanges.LeftExtension is { } left)
                definition = definition with { Left = definition.Left with { TopExtension = left.Value }, LeftTemplate = null };
            if (joistChanges.RightExtension is { } right)
                definition = definition with { Right = definition.Right with { TopExtension = right.Value }, RightTemplate = null };
            definition = ApplyBatchTemplate(definition,joistChanges.LeftTemplate,true);
            definition = ApplyBatchTemplate(definition,joistChanges.RightTemplate,false);
            if (joistChanges.NoteAction == BatchNoteAction.ClearAll) definition = definition with { Notes = [] };
            else if (joistChanges.NoteAction != BatchNoteAction.None)
            {
                var note = NoteLibrary.SingleOrDefault(n => n.Id == joistChanges.NoteId)
                    ?? throw new ArgumentException("Select a note from the library.");
                if (joistChanges.NoteAction == BatchNoteAction.AssignCurrent && (!note.IsCurrent || !note.CanAssignToJoist))
                    throw new ArgumentException("Select a current, joist-compatible note.");
                var notes = definition.Notes;
                var matching = notes.Select((n,i) => (Note:n,Index:i))
                    .Where(pair => string.Equals(pair.Note.Code,note.Code,StringComparison.OrdinalIgnoreCase)).ToArray();
                if (joistChanges.NoteAction == BatchNoteAction.AssignCurrent)
                {
                    var assignment = new PieceNote(note.Code,note.Revision);
                    notes = matching.Length == 0 ? notes.Add(assignment)
                        : notes.SetItem(matching[0].Index,assignment);
                }
                else notes = notes.Where(n => !string.Equals(n.Code,note.Code,StringComparison.OrdinalIgnoreCase)).ToImmutableArray();
                definition = definition with { Notes = notes };
            }
            return joist with { BeamSlopeLink=joistChanges.SlopeGeometry is null?joist.BeamSlopeLink:null,Definition = definition,FollowLeftTemplate = definition.LeftTemplate is not null && joist.FollowLeftTemplate,FollowRightTemplate = definition.RightTemplate is not null && joist.FollowRightTemplate,
                IsTieJoist = joistChanges.IsTieJoist?.Value ?? joist.IsTieJoist,
                IsTemporaryMark = joistChanges.TemporaryMarkPrefix is not null || joist.IsTemporaryMark,
                AutomaticMark = joistChanges.TemporaryMarkPrefix is not null ? null : joist.AutomaticMark,
                SequenceId = joistChanges.Sequence is { } sequence ? sequence.Value.Trim() : joist.SequenceId,
                PieceMark = joistChanges.TemporaryMarkPrefix is { } prefix ? NextName(names,prefix.Trim()) : joist.PieceMark };
        }).ToImmutableArray();
        var candidate = JoistGeometry.Recalculate(Project with { Supports = supports, Joists = joists });
        // Validate the complete batch before changing either history or live data.
        _ = BomProjection.BuildDraft(candidate);
        // Only these arrays can change here. Reuse the old notes array for value-equivalent
        // assignments so a no-op does not serialize a whole project or consume an undo slot.
        var unchanged=candidate.Supports.SequenceEqual(Project.Supports) && candidate.Joists.Zip(Project.Joists).All(pair=>
        {
            var (next,old)=pair;
            if(!next.Definition.Notes.SequenceEqual(old.Definition.Notes))return false;
            return (next with {Definition=next.Definition with {Notes=old.Definition.Notes}})==old;
        });
        if(unchanged)return 0;
        session.ApplyEdit(candidate);
        return ids.Count;
    }

    private JoistDefinition ApplyBatchTemplate(JoistDefinition definition,FieldChange<Guid?>? change,bool left)
    {
        if (change is null) return definition;
        if (change.Value is null) return left ? definition with { LeftTemplate = null } : definition with { RightTemplate = null };
        var template = EndDetailLibrary.SingleOrDefault(t => t.Id == change.Value)
            ?? throw new ArgumentException("Select an existing end-detail template.");
        if (!template.IsCurrent) throw new ArgumentException("Select a current end-detail revision.");
        var reference = new EndDetailTemplateReference(template.Name,template.Revision);
        return left ? definition with { Left = SmartSections.Resolve(template,definition.Designation), LeftTemplate = reference }
            : definition with { Right = SmartSections.Resolve(template,definition.Designation), RightTemplate = reference };
    }

    private static bool SameSegment(PlanPoint a,PlanPoint b,PlanPoint c,PlanPoint d) => a == c && b == d || a == d && b == c;
    private static string? BlankToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string NextName(HashSet<string> names,string prefix)
    {
        var number = 1;
        while (!names.Add(prefix+number.ToString(System.Globalization.CultureInfo.InvariantCulture))) number = checked(number+1);
        return prefix+number.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
