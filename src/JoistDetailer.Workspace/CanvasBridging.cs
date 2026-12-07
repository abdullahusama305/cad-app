using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

public sealed class CanvasBridgingSession(ProjectSnapshot source,string plan)
{
    public ProjectSnapshot Source {get;}=source;
    public string Plan {get;}=plan;
    public PlanPoint? First {get;private set;}
    public bool Finished {get;private set;}
    public void Cancel()=>Finished=true;
    public DrawingAnnotation? Preview(PlanPoint at)
    {
        if(Finished)throw new InvalidOperationException("Start a new bridging command.");
        if(First is not {} first || first==at)return null;
        return new(Guid.NewGuid(),Plan,AnnotationKind.HorizontalBridging,first,at,"BR","",1,null,[]) {BridgingStyle=new()};
    }
    public DrawingAnnotation? Pick(PlanPoint at)
    {
        if(Finished)throw new InvalidOperationException("Start a new bridging command.");
        if(First is null){First=at;return null;}
        var result=Preview(at) ?? throw new ArgumentException("Choose a different endpoint.");Finished=true;return result;
    }
}
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewBridgingDrawing(ProjectSnapshot source,DrawingAnnotation row)
    {
        if(!IsCurrent(source))throw new InvalidOperationException("The project changed. Start this bridging operation again.");
        if(row.BridgingStyle is null || !row.IsBridging)throw new ArgumentException("Choose a bridging drawing row.");
        var old=Project.Annotations.FirstOrDefault(a=>a.Id==row.Id);
        var result=Project with {Annotations=old is null?Project.Annotations.Add(row):Project.Annotations.Replace(old,row)};result.Validate();
        var points=BridgingDrawing.Points(result,row);
        foreach(var other in Project.Annotations.Where(a=>a.Id!=row.Id && a.IsBridging && a.Plan==row.Plan && a.Kind==row.Kind && a.BridgingPlane==row.BridgingPlane && a.Division==row.Division))
        {
            var existing=BridgingDrawing.Points(Project,other);
            if(points[0]==existing[0] && points[^1]==existing[^1] || points[0]==existing[^1] && points[^1]==existing[0])throw new ArgumentException("This bridging row already exists. Edit it instead of placing a duplicate.");
        }
        return new(Project,result,"Update explicitly placed bridging. No structural row count or material sizing is selected.",old is null?[row.Id]:[]);
    }
}
