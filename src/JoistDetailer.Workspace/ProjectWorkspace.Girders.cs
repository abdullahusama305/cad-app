using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewGirderSectionAssignment(IEnumerable<Guid> ids,Guid templateId,bool left,bool right,SupportKind bearing,bool follow,Length? leftFace=null,Length? rightFace=null)
    {
        var selected=ids.ToHashSet();if(selected.Count==0 || !left && !right)throw new ArgumentException("Select detailed girders and at least one end.");
        if(selected.Except(Supports.Where(s=>s.GirderDetail is not null).Select(s=>s.Id)).Any())throw new ArgumentException("Select existing detailed girders.");
        var t=EndDetailLibrary.Single(t=>t.Id==templateId && t.IsCurrent);
        var next=Supports.Select(s=>{if(!selected.Contains(s.Id))return s;var result=s;if(left)result=GirderSections.Assign(Project,result,t,true,bearing,follow,leftFace);if(right)result=GirderSections.Assign(Project,result,t,false,bearing,follow,rightFace);return result;}).ToImmutableArray();
        var result=Project with {Supports=next};result.Validate();
        return new(Project,result,$"Assign {t.Name} / {t.Revision} to {selected.Count} girders. Entered end dimensions and lengths update; changed pieces require re-marking. Bearing kind is explicitly recorded, or checked against a linked column.",[]);
    }
    public DetailingPreview PreviewGirderDetails(Guid id,string designation,GirderDetail detail,string? unverifiedReason=null,decimal? drawnLengthPercent=null)
    {
        var s=Supports.Single(s=>s.Id==id && s.Kind==SupportKind.JoistGirder);
        var next=s with {DrawnLengthPercent=drawnLengthPercent is null?s.DrawnLengthPercent:drawnLengthPercent==100?null:drawnLengthPercent,Section=designation.Trim(),GirderDetail=detail,DesignationEvidence=unverifiedReason is {} reason?ApprovedDesignations.Retain(designation.Trim(),"GIRDER",reason):s.DesignationEvidence};
        var result=Project with {Supports=Supports.Replace(s,next)}; result.Validate();
        return new(Project,result,$"{s.Name}: {detail.Panels.Length} recorded panel points; reference span {GirderDetailing.Span(next).ToArchitecturalExact()}, horizontal OAL {GirderDetailing.Overall(next).ToArchitecturalExact()}. Changed properties require re-marking. No structural design calculation is performed.",[]);
    }
    public ImmutableArray<GirderPanelPoint> GirderPanelsFromJoists(Guid id)
    {
        var s=Supports.Single(s=>s.Id==id); var span=GirderDetailing.Span(s);
        var stations=Project.Joists.Where(j=>j.Placement is not null).SelectMany(j=>new[] {j.Placement!.Start,j.Placement.End})
            .Where(a=>a.SupportId==id).Select(a=>a.DistanceFromStart ?? span*a.Position).Distinct().OrderBy(d=>d.Inches).ToArray();
        if(stations.Length==0) throw new ArgumentException("No joist bearings are attached to this girder.");
        var existing=s.GirderDetail?.Panels ?? []; var names=existing.Select(p=>p.Tag).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return stations.Select(station=>existing.FirstOrDefault(p=>p.Station==station) ?? new(NextName(names,"P"),station,null,null)).ToImmutableArray();
    }
    public GirderMarkPreview PreviewGirderMarks(GirderMarkOptions options)=>GirderDetailing.PreviewMarks(Project,options);
    public void ApplyGirderMarks(GirderMarkPreview preview)
    {
        if(!IsCurrent(preview.Source)) throw new InvalidOperationException("The drawing changed. Preview girder marking again.");
        session.ApplyEdit(CurrentPreview(preview.Source,preview.Result));
    }
    public DrawingAnnotation AddGirderDiagram(Guid id,PlanPoint point)
    {
        var s=Supports.Single(s=>s.Id==id && s.GirderDetail is not null);
        var a=new DrawingAnnotation(Guid.NewGuid(),s.PlanId,AnnotationKind.GirderElevation,point,point,"","",1,null,[id]);
        AddAnnotation(a); return a;
    }
}
