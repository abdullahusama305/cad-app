using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewReferenceBridging(IEnumerable<Guid> selection,BridgingReferenceRequest request,string tag,string material,Guid? replaceRun=null)
    {
        var ids=selection.Distinct().ToImmutableArray();
        if(ids.Length<2 || ids.Except(Project.Joists.Select(j=>j.Id)).Any())throw new ArgumentException("Select at least two placed parallel joists.");
        if(!request.ConfirmLevel || string.IsNullOrWhiteSpace(request.PropertySource) || string.IsNullOrWhiteSpace(request.SpanBasis))
            throw new ArgumentException("Confirm a level bay and record both the chord-property source and why the bearing reference length equals the SJI span.");
        var joists=ids.Select(id=>Project.Joists.Single(j=>j.Id==id)).ToArray();var first=joists[0];
        if(joists.Any(j=>j.Placement is null || j.PlanId!=first.PlanId || j.Definition.Designation!=first.Definition.Designation || j.Definition.ReferenceLength!=first.Definition.ReferenceLength))
            throw new ArgumentException("Use one plan with placed joists of the same designation and reference length. Plan differing bays separately.");
        if(joists.Any(j=>JoistGeometry.IsSpecial(j.Definition) || j.Definition.TableInputs?.SpanAdjustment.Inches is not (null or 0)))
            throw new ArgumentException("This layout covers level, unskewed joists whose bearing reference length equals the SJI span. Resolve slope, skew or span adjustments separately.");
        if(first.Definition.ReferenceLength.Inches>720)throw new ArgumentException("Automatic layout is limited to spans through 60 ft. Longer spans need the erection-bridging load-table zones and a separately detailed arrangement.");
        var ends=joists.Select(j=>PlacementOperations.Resolve(j.Placement!,Project.Supports,j.PlanId)).ToArray();
        var vertical=ends[0].Start.X==ends[0].End.X;
        decimal A((PlanPoint Start,PlanPoint End) e)=>Math.Min((vertical?e.Start.Y:e.Start.X).Inches,(vertical?e.End.Y:e.End.X).Inches);
        decimal B((PlanPoint Start,PlanPoint End) e)=>Math.Max((vertical?e.Start.Y:e.Start.X).Inches,(vertical?e.End.Y:e.End.X).Inches);
        if(ends.Any(e=>(vertical?e.Start.X!=e.End.X:e.Start.Y!=e.End.Y) || A(e)!=A(ends[0]) || B(e)!=B(ends[0])))
            throw new ArgumentException("Select coextensive horizontal or vertical joists with aligned bearing lines.");
        var result=BridgingReferences.Evaluate(first.Definition.Designation,first.Definition.ReferenceLength,request.TopChordRy);
        var basis=Project;
        if(replaceRun is {} oldRun)
        {
            var old=Project.Annotations.Where(a=>a.BridgingReference?.RunId==oldRun).ToArray();
            if(old.Length==0 || old.Any(a=>!a.Members.ToHashSet().SetEquals(ids)))throw new ArgumentException("The reference run changed or belongs to another selection. Reopen its review.");
            basis=Project with {Annotations=Project.Annotations.Where(a=>a.BridgingReference?.RunId!=oldRun).ToImmutableArray()};
        }
        var worker=FromSample(basis);
        var layout=worker.PreviewBridgingRows(ids,AnnotationKind.HorizontalBridging,BridgingPlane.Both,tag,material,"",checked(2*(ids.Length-1)),result.DrawingSpacing,result.DrawingSpacing,result.Rows);
        var run=replaceRun??Guid.NewGuid();var record=new BridgingPlanReference(run,result.Rows,request,BridgingReferences.SourceFor(first.Definition.Designation),new string('0',64),first.Definition.Designation,first.Definition.ReferenceLength,result);
        var next=layout.Result with {Annotations=layout.Result.Annotations.Select(a=>layout.NewIds.Contains(a.Id)?a with {BridgingReference=record,BridgingStyle=new(){AffectsPieceMarks=true}}:a).ToImmutableArray()};
        record=record with {Fingerprint=BridgingReferences.Fingerprint(next,run,request)};
        next=next with {Annotations=next.Annotations.Select(a=>a.BridgingReference?.RunId==run?a with {BridgingReference=record}:a).ToImmutableArray()};next.Validate();
        return new(Project,next,$"{(replaceRun is null?"Add":"Replace")} {result.Rows} horizontal bridging rows on BOTH chords across {ids.Length} joists. Table minimum: {result.TableRows}; spacing limit: {result.MaximumSpacing.ToArchitecturalExact()}; regular spacing: {result.DrawingSpacing.ToArchitecturalExact()}. Equal intervals are a rebuild layout policy. Scheduled quantity per row: {2*(ids.Length-1)} straight pieces; cuts, laps and stock lengths are not optimized.\n\nMinimum table force: {result.HorizontalForcePounds} lb; connection demand is at least 700 lb and must also resist the governing calculated force. Reference weld: {result.ReferenceWeld}; no connection capacity has been checked.\n\n{BridgingReferences.Scope}\n\nMaterial is entered explicitly. Both-chord rows and their inputs are saved; changes to this run or its joists flag the whole run for review. Re-mark affected joists after applying. One Undo restores the previous drawing.",layout.NewIds);
    }
}
