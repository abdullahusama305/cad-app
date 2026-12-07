using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public enum MemberSubstitutionTarget { Beam,Joist,JoistGirder }
public sealed record MemberSubstitutionRequest(Guid Source,MemberSubstitutionTarget Target,string Name,string Section,Guid? StartBearing=null,Guid? EndBearing=null,JoistDefinition? JoistProperties=null,bool RemoveLinkedAnnotations=false,string? UnverifiedReason=null);
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewMemberSubstitution(MemberSubstitutionRequest request)
    {
        if(!Enum.IsDefined(request.Target))throw new ArgumentException("Choose beam, joist or joist girder.");
        var support=Supports.SingleOrDefault(s=>s.Id==request.Source);var joist=Project.Joists.SingleOrDefault(j=>j.Id==request.Source);
        if(support is null && joist is null || support is not null && support.Kind is not (SupportKind.Beam or SupportKind.JoistGirder))throw new ArgumentException("Select one beam, placed joist or joist girder.");
        if(joist is not null && request.Target==MemberSubstitutionTarget.Joist || support?.Kind==SupportKind.Beam && request.Target==MemberSubstitutionTarget.Beam || support?.Kind==SupportKind.JoistGirder && request.Target==MemberSubstitutionTarget.JoistGirder)throw new ArgumentException("Choose a different member type.");
        var plan=support?.PlanId??joist!.PlanId;var division=support?.DivisionId??joist!.SequenceId;
        var segment=support is not null?(support.Start,support.End):joist!.Placement is {} existingPlacement?PlacementOperations.Resolve(existingPlacement,Supports,plan):throw new ArgumentException("Place this joist before substituting its geometry.");
        var start=segment.Item1;var end=segment.Item2;
        var linked=Project.Annotations.Where(a=>a.Members.Contains(request.Source)||a.DimensionLineReferences.Any(r=>r.ElementId==request.Source)||DetailMarkup.References(a.DetailAnchors).Contains(request.Source)).ToArray();
        var changingContainer=request.Target==MemberSubstitutionTarget.Joist || joist is not null;
        if(changingContainer && linked.Length>0 && !request.RemoveLinkedAnnotations)throw new ArgumentException($"{linked.Length} linked annotations depend on this member type. Include their removal in the preview or revise them first. Nothing changed.");
        var supports=Supports;var joists=Project.Joists;
        if(request.Target==MemberSubstitutionTarget.Joist)
        {
            if(Project.Joists.Any(j=>j.Placement is {} p && (p.Start.SupportId==request.Source || p.End.SupportId==request.Source)) || Supports.Any(s=>s.StartColumn?.ColumnId==request.Source || s.EndColumn?.ColumnId==request.Source))throw new ArgumentException("Other members use this support. Reattach them before substituting it with a joist.");
            var first=Supports.SingleOrDefault(s=>s.Id==request.StartBearing && s.Id!=request.Source && s.PlanId==plan)??throw new ArgumentException("Choose an existing start bearing in this plan.");
            var last=Supports.SingleOrDefault(s=>s.Id==request.EndBearing && s.Id!=request.Source && s.PlanId==plan)??throw new ArgumentException("Choose an existing end bearing in this plan.");
            if(first.Id==last.Id)throw new ArgumentException("Choose two different bearing supports.");
            var properties=request.JoistProperties??throw new ArgumentException("Enter the new joist properties.");
            var placement=new JoistPlacement(AttachmentAt(first,start),AttachmentAt(last,end));
            var mark="P-"+request.Source.ToString("N");
            var added=new JoistInstance(request.Source,plan,division,mark,properties with {ReferenceLength=PlacementOperations.DeriveReferenceLength(placement,Supports,plan)}){Placement=placement,IsTemporaryMark=true};
            supports=supports.Remove(support!);joists=joists.Add(added);
        }
        else
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.Name);ArgumentException.ThrowIfNullOrWhiteSpace(request.Section);
            var kind=request.Target==MemberSubstitutionTarget.Beam?SupportKind.Beam:SupportKind.JoistGirder;
            if(support is not null)
            {
                // Same support identity keeps its exact endpoints and existing bearing dependents.
                var next=support with {Name=request.Name.Trim(),Kind=kind,Section=request.Section.Trim(),BeamDetail=null,GirderDetail=null,GirderMark=null,DesignMark=null,DesignationEvidence=null,SectionWidth=null};supports=supports.Replace(support,next);
            }
            else
            {
                if(Supports.Any(s=>s.PlanId==plan && s.Kind==kind && SameSegment(s.Start,s.End,start,end)))throw new ArgumentException("The replacement overlaps an existing support.");
                supports=supports.Add(new(request.Source,plan,request.Name.Trim(),kind,start,end,division,request.Section.Trim(),null,0));joists=joists.Remove(joist!);
            }
        }
        var annotations=changingContainer?Project.Annotations.Where(a=>!linked.Contains(a)).ToImmutableArray():Project.Annotations;
        var result=NormalizeGeometry(Project with {Supports=supports,Joists=joists,Annotations=annotations});if(request.UnverifiedReason is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.UnverifiedReason);
            result=result with {Supports=result.Supports.Select(s=>s.Id!=request.Source?s:s with {DesignationEvidence=ApprovedDesignations.Retain(s.Section!,ApprovedDesignations.SupportCategory(s),request.UnverifiedReason)}).ToImmutableArray(),Joists=result.Joists.Select(j=>j.Id!=request.Source?j:j with {Definition=j.Definition with {DesignationEvidence=ApprovedDesignations.Retain(j.Definition.Designation,ApprovedDesignations.JoistCategory(j.Definition.Designation),request.UnverifiedReason)}}).ToImmutableArray()};
        }
        result=DrawingVisibility.Prune(result);result=ApprovedDesignations.CheckChanges(Project,result);CheckAssemblyCollisions(result,[request.Source]);result.Validate();
        return new(Project,result,$"Replace {(joist is null?support!.Kind:"Joist")} with {request.Target} at the same endpoints in {plan}, division {division}. {(changingContainer?linked.Length:0)} linked annotations removed. Type-specific sections, marks, connection and capacity properties are replaced by the entered target properties; issued archives remain unchanged. One Undo restores the source and annotations.",[request.Source]);
    }
}
