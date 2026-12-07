using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewSplitBeam(Guid id)
    {
        var original=Supports.Single(s=>s.Id==id);var parts=BeamSplitting.Segments(Project,id);
        if(Project.Annotations.Any(a=>a.DimensionLineReferences.Any(r=>r.ElementId==id)))throw new ArgumentException("A linked line dimension references this complete beam. Detach or retarget that dimension before splitting the beam into spans.");
        if(Project.Annotations.Any(a=>a.Members.Contains(id) && a.DetailAnchors.IsEmpty && a.Kind is not (AnnotationKind.SupportDimensions or AnnotationKind.MemberDimensions)))throw new ArgumentException("A drawing annotation references this complete beam. Detach or update that annotation before splitting it.");
        var supports=Supports.Remove(original).AddRange(parts.Select(x=>x.Beam));
        DrawingAnchor Anchor(DrawingAnchor anchor)
        {
            if(anchor.MemberId!=id)return anchor;var world=anchor.Resolve(Project,original.PlanId);
            var fraction=anchor.Location switch{LabelAnchor.Start=>0m,LabelAnchor.End=>1m,_=>.5m};var station=CurvedSupports.Length(original)*fraction;
            var part=parts.First(x=>station.Inches>=x.StartStation.Inches && station.Inches<=x.EndStation.Inches);
            return new(part.Beam.Id,LabelAnchor.Start,new(world.X-part.Beam.Start.X,world.Y-part.Beam.Start.Y));
        }
        var annotations=Project.Annotations.Select(a=>
        {
            if(!a.Members.Contains(id))return a;
            if(a.Kind is AnnotationKind.SupportDimensions or AnnotationKind.MemberDimensions)return a; // The first span retains the same bearing line; duplicate collinear references would create zero spacing.
            var anchors=a.DetailAnchors.Select(Anchor).ToImmutableArray();return a with {DetailAnchors=anchors,Members=DetailMarkup.References(anchors)};
        }).ToImmutableArray();
        var joists=Project.Joists.Select(j=>j.Placement is {} at?j with {Placement=new(BeamSplitting.Remap(original,parts,at.Start),BeamSplitting.Remap(original,parts,at.End))}:j).ToImmutableArray();
        var result=NormalizeGeometry(Project with {Supports=supports,Joists=joists,Annotations=annotations});result.Validate();_=BomProjection.BuildDraft(result);
        var desc=$"Split {original.Name} into {parts.Length} beams at {parts.Length-1} intermediate columns. The first span retains {original.Name}; additional spans receive unique marks. Joist bearing positions and normal offsets stay fixed; linked detail-anchor positions are retained. Calculated stud positions are partitioned, and intermediate elevations use the recorded end-level interpolation. One Undo restores the original beam and all links.\n"+string.Join("\n",parts.Select(x=>$"{x.Beam.Name}: {CurvedSupports.Length(x.Beam).ToArchitecturalExact()}"));
        return new(Project,result,desc,parts.Skip(1).Select(x=>x.Beam.Id).ToImmutableArray());
    }
}
