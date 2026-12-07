using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public sealed record AngularOffsetRequest(Guid SourceId,int Count,decimal AngleDegrees,PlanPoint Pivot,bool Copy=true);
/// <summary>Explicit drafting policy: rigid rotated copies about a user-entered pivot.</summary>
public static class AngularOffsets
{
    public static (string Name,string Plan,PlanPoint Start,PlanPoint End) Source(ProjectSnapshot p,Guid id)
    {
        if(p.Supports.FirstOrDefault(s=>s.Id==id) is {} beam)
        {
            if(BeamContinuations.Related(p,beam.Id).Any())throw new ArgumentException("Rotate the connected beam continuation assembly, including its adjoining beams.");
            if(beam.Kind!=SupportKind.Beam || beam.StartGrid is not null || beam.EndGrid is not null || beam.StartColumn is not null || beam.EndColumn is not null || beam.GirderDetail is not null)
                throw new ArgumentException("Angular offset accepts an independent beam with free endpoints. Attached beams use their attachment/assembly tools.");
            return(beam.Name,beam.PlanId,beam.Start,beam.End);
        }
        var a=p.Annotations.SingleOrDefault(a=>a.Id==id)??throw new ArgumentException("Select one independent beam, drawing line or reference dot.");
        if(a.Kind is not (AnnotationKind.DraftLine or AnnotationKind.DraftPoint or AnnotationKind.DraftRectangle or AnnotationKind.DraftArc))throw new ArgumentException("Angular offset supports drawing lines, arcs, rectangles and reference dots. Ellipses remain axis-aligned.");
        if(a.Kind==AnnotationKind.DraftRectangle){var corners=DraftShapes.RectangleCorners(a);return(DraftPrimitives.Name(a.Kind),a.Plan,corners[0],corners[2]);}
        return(DraftPrimitives.Name(a.Kind),a.Plan,a.Start,a.End);
    }
    public static ImmutableArray<DraftSegment> Copies(ProjectSnapshot p,AngularOffsetRequest r)
    {
        var source=Source(p,r.SourceId);
        if(!r.Copy && r.Count!=1)throw new ArgumentException("Rotation moves one item once. Set the item count to one.");
        if(!r.Copy && p.Joists.Any(j=>j.Placement?.Start.SupportId==r.SourceId || j.Placement?.End.SupportId==r.SourceId))throw new ArgumentException("This beam supports joists. Rotate its connected assembly instead of moving a bearing independently.");
        if(r.Count is <1 or >1000 || r.AngleDegrees is <-360 or >360 || r.AngleDegrees==0)throw new ArgumentException("Enter 1–1000 copies and a nonzero angle from -360 to 360 degrees.");
        var copies=ImmutableArray.CreateBuilder<DraftSegment>();
        var known=p.Supports.Where(s=>s.PlanId==source.Plan && s.Kind==SupportKind.Beam && (r.Copy || s.Id!=r.SourceId)).Select(s=>new DraftSegment(s.Start,s.End))
            .Concat(p.Annotations.Where(a=>a.Plan==source.Plan && (r.Copy || a.Id!=r.SourceId) && a.Kind is AnnotationKind.DraftLine or AnnotationKind.DraftPoint or AnnotationKind.DraftRectangle or AnnotationKind.DraftArc).Select(a=>{var shape=Source(p,a.Id);return new DraftSegment(shape.Start,shape.End);})).ToList();
        for(var i=1;i<=r.Count;i++)
        {
            var t=PlanTransform.Identity.Rotate(r.AngleDegrees*i,r.Pivot);var line=new DraftSegment(GridGeometry.Round(t.Apply(source.Start)),GridGeometry.Round(t.Apply(source.End)));
            if(!r.Copy && line.Start==source.Start && line.End==source.End)throw new ArgumentException("This rotation leaves the item unchanged. Change the angle or pivot.");
            if(known.Any(k=>k==line || k.Start==line.End && k.End==line.Start))throw new ArgumentException($"Angular copy {i} overlaps an existing line, beam or point. Change the angle, count or pivot.");
            copies.Add(line);known.Add(line);
        }
        return copies.ToImmutable();
    }
}
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewAngularOffset(ProjectSnapshot source,AngularOffsetRequest request)
    {
        if(!IsCurrent(source))throw new InvalidOperationException("The drawing changed. Start angular offset again.");
        var lines=AngularOffsets.Copies(Project,request);var ids=ImmutableArray.CreateBuilder<Guid>();var next=Project;
        if(Project.Supports.FirstOrDefault(s=>s.Id==request.SourceId) is {} beam)
        {
            var names=Supports.Select(s=>s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var additions=lines.Select((line,index)=>{
                var id=request.Copy?Guid.NewGuid():beam.Id;ids.Add(id);var rotation=PlanTransform.Identity.Rotate(request.AngleDegrees*(index+1),default);
                return beam with {Id=id,Name=request.Copy?NextName(names,"B"):beam.Name,Start=line.Start,End=line.End,Curve=beam.Curve?.Transform(PlanTransform.Identity.Rotate(request.AngleDegrees*(index+1),request.Pivot)),
                    Label=beam.Label is {} label?label with {Offset=GridGeometry.Round(rotation.Apply(label.Offset))}:null};});
            next=next with {Supports=(request.Copy?next.Supports:next.Supports.Where(s=>s.Id!=beam.Id)).Concat(additions).ToImmutableArray()};
        }
        else
        {
            var a=Project.Annotations.Single(a=>a.Id==request.SourceId);
            next=next with {Annotations=(request.Copy?next.Annotations:next.Annotations.Where(item=>item.Id!=a.Id)).Concat(lines.Select((line,index)=>{var id=request.Copy?Guid.NewGuid():a.Id;ids.Add(id);var rotation=PlanTransform.Identity.Rotate(request.AngleDegrees*(index+1),request.Pivot);return a.Kind==AnnotationKind.DraftArc?DraftArcs.WithCurve(a,a.DraftArc!.Transform(new OrthogonalTransform(AssemblyTransform.RotateArbitrary,request.Pivot,default,request.AngleDegrees*(index+1)%360))) with {Id=id}:a.Kind==AnnotationKind.DraftRectangle?DraftShapes.RotateRectangle(a,request.AngleDegrees*(index+1)%360,request.Pivot) with {Id=id}:a with {Id=id,Start=line.Start,End=line.End,DraftIntermediatePoints=a.DraftIntermediatePoints.Select(q=>GridGeometry.Round(rotation.Apply(q))).ToImmutableArray()};})).ToImmutableArray()};
        }
        next.Validate();if(!request.Copy)return new(Project,next,$"Rotate the selected item {request.AngleDegrees}° about ({request.Pivot.X.ToArchitecturalExact()}, {request.Pivot.Y.ToArchitecturalExact()}). Identity, length and recorded properties are retained. One Undo restores its original position.",ids.ToImmutable());
        return new(Project,next,$"Create {request.Count} rigid angular copies about ({request.Pivot.X.ToArchitecturalExact()}, {request.Pivot.Y.ToArchitecturalExact()}) at {request.AngleDegrees}° intervals. The source remains; lengths and recorded properties are retained. One Undo removes all copies.",ids.ToImmutable());
    }
}
