using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewDetailMarkup(DrawingAnnotation item)
    {
        if(!item.IsDetailMarkup) throw new ArgumentException("Choose a detail annotation.");
        var old=Project.Annotations.FirstOrDefault(a=>a.Id==item.Id);
        var result=Project with {Annotations=old is null?Project.Annotations.Add(item):Project.Annotations.Replace(old,item)}; result.Validate();
        var geometry=item.Geometry(result);
        return new(Project,result,$"{item.Kind} on {item.Plan}: {item.Members.Length} linked members, {geometry.Dimensions.Length} measured dimensions. "+string.Join("; ",geometry.Dimensions.Select(d=>d.Measurement.ToArchitecturalExact()+(d.TextOverride is null?"":" (displayed as: "+d.TextOverride+")")))+". Reference annotations do not change member properties or structural calculations.",old is null?[item.Id]:[]);
    }
    public DetailingPreview PreviewDetachMarkup(Guid id)
    {
        var a=Project.Annotations.Single(a=>a.Id==id);
        if(a.DetailAnchors.IsEmpty || a.Members.IsEmpty) throw new ArgumentException("Choose a leader, callout or point dimension with linked anchors.");
        var text=a.Kind==AnnotationKind.LeaderNote && a.ShowMemberSummary?DetailMarkup.MemberSummary(Project,a.Members.Single())+"\n"+a.Text:a.Text;
        var next=a with {Members=[],Text=text,ShowMemberSummary=false,DetailAnchors=a.DetailAnchors.Select(t=>new DrawingAnchor(null,LabelAnchor.Start,t.Resolve(Project,a.Plan))).ToImmutableArray()};
        return PreviewDetailMarkup(next) with {Description="Detach member links at their current exact coordinates. The annotation becomes free drafting geometry; it no longer follows member edits or marks."};
    }
}
