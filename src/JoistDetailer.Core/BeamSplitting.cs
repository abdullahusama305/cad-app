using System.Collections.Immutable;
namespace JoistDetailer.Core;
public sealed record BeamSplitSegment(SupportElement Beam,Length StartStation,Length EndStation);
public static class BeamSplitting
{
    public static ImmutableArray<BeamSplitSegment> Segments(ProjectSnapshot p,Guid id)
    {
        var beam=p.Supports.SingleOrDefault(s=>s.Id==id)??throw new ArgumentException("Select a beam to split.");
        if(beam.Kind!=SupportKind.Beam || beam.Curve is not null || beam.StartColumn is null || beam.EndColumn is null)
            throw new ArgumentException("Split Beam requires a straight beam attached to a column at each end.");
        if(BeamContinuations.Related(p,id).Any())throw new ArgumentException("Detach this beam's continuation group before splitting it.");
        if(beam.BeamDetail is {StudLayout:null,Studs:>0})throw new ArgumentException("A manual total stud quantity has no recorded positions. Record its stud layout or clear that quantity before splitting; it cannot be assigned to new spans automatically.");
        var total=CurvedSupports.Length(beam);var dx=(beam.End.X-beam.Start.X).Inches;var dy=(beam.End.Y-beam.Start.Y).Inches;var square=dx*dx+dy*dy;
        decimal Fraction(PlanPoint point)=>((point.X-beam.Start.X).Inches*dx+(point.Y-beam.Start.Y).Inches*dy)/square;
        var cuts=p.Supports.Where(s=>s.Kind==SupportKind.Column && s.PlanId==beam.PlanId && s.Id!=beam.StartColumn.ColumnId && s.Id!=beam.EndColumn.ColumnId)
            .Select(c=>(Column:c,Fraction:Fraction(c.Start)))
            .Where(c=>c.Fraction>0 && c.Fraction<1 && JoistGeometry.Distance(c.Column.Start,new(beam.Start.X+new Length(dx*c.Fraction),beam.Start.Y+new Length(dy*c.Fraction))).Inches<=.00001m)
            .OrderBy(c=>c.Fraction).ToArray();
        if(cuts.Length==0)throw new ArgumentException("No intermediate column lies on this beam's centerline.");
        if(cuts.Zip(cuts.Skip(1),(a,b)=>decimal.Abs(a.Fraction-b.Fraction)<.0000000001m).Any(x=>x))throw new ArgumentException("Multiple intermediate columns occupy one split point. Resolve the duplicate columns first.");
        var stations=new[]{Length.Zero}.Concat(cuts.Select(c=>new Length(JoistGeometry.Round(total.Inches*c.Fraction)))).Append(total).ToArray();
        var points=new[]{beam.Start}.Concat(cuts.Select(c=>c.Column.Start)).Append(beam.End).ToArray();
        var columns=new[]{beam.StartColumn}.Concat(cuts.Select(c=>new ColumnLink(c.Column.Id,default))).Append(beam.EndColumn).ToArray();
        var left=BeamWorkflows.Elevation(p,beam,true);var right=BeamWorkflows.Elevation(p,beam,false);var studs=BeamWorkflows.StudStations(beam);
        Length? Level(int index)=>index==0?left:index==stations.Length-1?right:left is {} a && right is {} b?new(JoistGeometry.Round(a.Inches+(b-a).Inches*stations[index].Inches/total.Inches)):null;
        var names=p.Supports.Where(s=>s.PlanId==beam.PlanId).Select(s=>s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string Name(){for(var n=1;;n++){var name="B"+n;if(names.Add(name))return name;}}
        var result=ImmutableArray.CreateBuilder<BeamSplitSegment>();
        for(var i=0;i<stations.Length-1;i++)
        {
            var detail=beam.BeamDetail;
            if(detail is not null)
            {
                detail=detail with {LeftLevel=i==0 && detail.LeftLevelReference is not null?null:Level(i),RightLevel=i==stations.Length-2 && detail.RightLevelReference is not null?null:Level(i+1),LeftLevelReference=i==0?detail.LeftLevelReference:null,RightLevelReference=i==stations.Length-2?detail.RightLevelReference:null};
                if(detail.StudLayout is {} layout)
                {
                    var row=studs.Where(s=>s.Inches>=stations[i].Inches && (i==stations.Length-2?s.Inches<=stations[i+1].Inches:s.Inches<stations[i+1].Inches)).ToArray();
                    detail=row.Length==0?detail with {StudLayout=null,Studs=0,StudSpacing=null}:detail with {StudLayout=new(layout.Spacing,row[0]-stations[i],stations[i+1]-row[^1]),Studs=null,StudSpacing=null};
                }
            }
            var next=beam with {Id=i==0?beam.Id:Guid.NewGuid(),Name=i==0?beam.Name:Name(),Start=points[i],End=points[i+1],StartColumn=columns[i],EndColumn=columns[i+1],StartGrid=null,EndGrid=null,BeamDetail=detail};
            result.Add(new(next,stations[i],stations[i+1]));
        }
        return result.ToImmutable();
    }
    public static SupportAttachment Remap(SupportElement original,ImmutableArray<BeamSplitSegment> segments,SupportAttachment at)
    {
        if(at.SupportId!=original.Id)return at;
        var station=at.DistanceFromStart??CurvedSupports.Length(original)*at.Position;
        var part=segments.FirstOrDefault(x=>station.Inches>=x.StartStation.Inches && station.Inches<=x.EndStation.Inches)??throw new ArgumentException("A joist station lies outside the beam being split.");
        return new(part.Beam.Id,0){DistanceFromStart=station-part.StartStation,NormalOffset=at.NormalOffset};
    }
}
