using JoistDetailer.Core;
namespace JoistDetailer.Export;
internal static partial class ExcelReviewSheets
{
    private static IEnumerable<Sheet> CircularArcSheets(ProjectSnapshot p)
    {
        var rows=p.Annotations.Where(a=>a.DraftArc is not null).Select(a=>Row(a.Id,"Draft arc",a.Text,a.Plan,a.DraftArc!))
            .Concat(p.ReferenceSystems.SelectMany(s=>s.Axes.Where(a=>a.Curve is not null).Select(a=>Row(a.Id,"Arched axis",a.Name,s.Name,GridGeometry.Curve(a)!))))
            .Concat(p.ConstructionLines.Where(c=>c.Curve is not null).Select(c=>Row(c.Id,"Construction arc",c.Name,c.PlanId,c.Curve!))).ToArray();
        if(rows.Length>0)yield return new("Circular Arcs","Actual world circular geometry; positive sweep is counterclockwise; lengths rounded to six decimal inches",["ID","Kind","Name","Plan / reference system","Center X","Center Y","Radius","Start angle degrees","Signed sweep degrees","Arc length","Start X","Start Y","End X","End Y"],rows);
        if(p.Supports.Any(s=>s.Intersection?.IntersectionIndex>0 || s.StartGrid?.IntersectionIndex>0 || s.EndGrid?.IntersectionIndex>0))yield return new("Crossing Branches","Intersection branches are ordered along the first directed reference; stored index is zero based",["Support ID","Name","Plan","End","First reference ID","Second reference ID","Branch index"],p.Supports.SelectMany(s=>
        {
            var result=new List<string[]>();if(s.Intersection is {} r)result.Add([s.Id.ToString(),s.Name,s.PlanId,"Column",r.FirstId.ToString(),r.SecondId.ToString(),r.IntersectionIndex.ToString()]);foreach(var pair in new[]{(End:"Start",Link:s.StartGrid),(End:"End",Link:s.EndGrid)})if(pair.Link is {} g)result.Add([s.Id.ToString(),s.Name,s.PlanId,pair.End,g.XAxisId.ToString(),g.YAxisId.ToString(),g.IntersectionIndex.ToString()]);return result;
        }));
        static string[] Row(Guid id,string kind,string name,string plan,CircularArc a)=>[id.ToString(),kind,name,plan,L(a.Center.X),L(a.Center.Y),L(a.Radius),N(a.StartAngleDegrees),N(a.SweepDegrees),L(a.Length),L(a.Start.X),L(a.Start.Y),L(a.End.X),L(a.End.Y)];
    }
}
