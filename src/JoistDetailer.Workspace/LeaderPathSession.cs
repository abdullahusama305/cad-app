using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;
public sealed class LeaderPathSession(ProjectSnapshot source,string plan)
{
    public ProjectSnapshot Source {get;}=source;
    public string Plan {get;}=plan;
    public ImmutableArray<PlanPoint> Points {get;private set;}=[];
    public bool Finished {get;private set;}
    public void Pick(PlanPoint point)
    {
        if(Finished)throw new InvalidOperationException("Start a new leader.");
        if(Points.Length>=10000)throw new ArgumentException("Limit a leader to 10,000 points.");
        if(!Points.IsEmpty && Points[^1]==point)throw new ArgumentException("Choose a different next leader point.");
        Points=Points.Add(point);
    }
    public DrawingAnnotation? Preview(PlanPoint? hover=null)
    {
        var points=hover is {} h && !Points.IsEmpty && h!=Points[^1]?Points.Add(h):Points;
        if(points.Length<2)return null;var item=LeaderPaths.Create(Plan,points);(Source with {Annotations=Source.Annotations.Add(item)}).Validate();return item;
    }
    public DrawingAnnotation? Finish(){if(Finished)throw new InvalidOperationException("This leader is already finished.");var item=Preview();Finished=true;return item;}
    public void Cancel()=>Finished=true;
}
