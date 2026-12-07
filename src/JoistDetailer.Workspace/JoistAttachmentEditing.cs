using System.Collections.Immutable;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

/// <summary>Entered support stations; reattachment never guesses a new end condition or a face distance.</summary>
public static class JoistAttachmentEditing
{
    public static SupportAttachment AtStation(ProjectSnapshot p,string plan,Guid supportId,Length station,Length normalOffset=default)
    {
        var support=p.Supports.SingleOrDefault(s=>s.Id==supportId && s.PlanId==plan)??throw new ArgumentException("Choose a support on this joist's plan.");
        var link=new SupportAttachment(supportId,0){DistanceFromStart=station,NormalOffset=normalOffset};
        _=PlacementOperations.AttachmentPoint(support,link);return link;
    }
    public static ImmutableArray<EndDetailTemplate> ApplicableSections(ProjectSnapshot p,JoistInstance j,bool left)=>
        p.EndDetailLibrary.Where(t=>t.IsCurrent && EndDetailUpdates.Applicable(p,j,t,left)).ToImmutableArray();
    public static JoistInstance Reattach(ProjectSnapshot p,JoistInstance original,JoistInstance edited,bool leftFaceConfirmed=false,bool rightFaceConfirmed=false)
    {
        if(original.Id!=edited.Id || original.PlanId!=edited.PlanId)throw new ArgumentException("Reattachment retains the joist ID and plan.");
        if(edited.Placement is null)throw new ArgumentException("Choose both attachment supports.");
        var result=JoistGeometry.Recalculate(edited,p.Supports);
        foreach(var left in new[]{true,false})
        {
            var before=left?original.Placement?.Start:original.Placement?.End;var after=left?result.Placement!.Start:result.Placement!.End;
            var reference=left?result.Definition.LeftTemplate:result.Definition.RightTemplate;
            var oldReference=left?original.Definition.LeftTemplate:original.Definition.RightTemplate;
            var t=p.EndDetailLibrary.FirstOrDefault(t=>reference is not null && string.Equals(t.Name,reference.Name,StringComparison.OrdinalIgnoreCase) && t.Revision==reference.Revision);
            if(t is not null && !EndDetailUpdates.Applicable(p,result,t,left))throw new ArgumentException($"The {(left?"left":"right")} section does not match its new support. Choose a compatible section or Manual values.");
            if((before?.SupportId!=after.SupportId || before.NormalOffset!=after.NormalOffset) && t is not null && SmartSections.NeedsFace(t) && reference==oldReference && !(left?leftFaceConfirmed:rightFaceConfirmed))
                throw new ArgumentException("Re-select the face condition and confirm the new support face distance, or choose Manual values.");
        }
        var next=EndDetailUpdates.Apply(p with {Joists=p.Joists.Replace(original,result)});next.Validate();return next.Joists.Single(j=>j.Id==result.Id);
    }
}
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewJoistProperties(ProjectSnapshot source,JoistInstance edited,bool leftFaceConfirmed=false,bool rightFaceConfirmed=false)
    {
        if(!IsCurrent(source))throw new InvalidOperationException("The drawing changed. Reopen joist properties.");
        var original=Project.Joists.SingleOrDefault(j=>j.Id==edited.Id)??throw new ArgumentException("Choose an existing joist.");
        var next=edited.Placement is not null?JoistAttachmentEditing.Reattach(Project,original,edited,leftFaceConfirmed,rightFaceConfirmed):edited;
        var result=EndDetailUpdates.Apply(Project with {Joists=Project.Joists.Replace(original,next)});result.Validate();
        return new(Project,result,"Save both joist attachments and end details together; length, skew and BOM update. Changed pieces require re-marking.",[]);
    }
}
