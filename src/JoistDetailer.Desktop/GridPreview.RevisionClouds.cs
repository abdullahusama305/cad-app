using System.Collections.Immutable;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public enum RevisionCloudMode { Freehand,Rectangle,Polygon }
public sealed partial class GridPreview
{
    private ProjectSnapshot? cloudSource;
    private RevisionCloudMode cloudMode;
    private readonly List<PlanPoint> cloudPoints=[];
    private PlanPoint? cloudHover;
    private DrawingAnnotation? cloudPreview;
    private bool cloudDragged;
    public void BeginRevisionCloud(RevisionCloudMode mode)
    {
        CancelTransientInteraction();ClearSelection();if(annotationProject is null || modelPlan is null)throw new ArgumentException("Open a drawing plan first.");
        cloudSource=annotationProject;cloudMode=mode;Cursor=Cursors.Cross;Focus();Report(mode==RevisionCloudMode.Polygon?"Polygon cloud: drag an outline and release to close, or click vertices and double-click to close. Esc cancels.":"Revision cloud: hold the mouse button, draw the outline, then release to close. Esc cancels.");
    }
    private void CancelRevisionCloud(){cloudSource=null;cloudPoints.Clear();cloudHover=null;cloudPreview=null;cloudDragged=false;}
    private DrawingAnnotation CloudCandidate(IEnumerable<PlanPoint> points)=>RevisionCloudGeometry.Create(modelPlan!,points,cloudSource!.Settings.CloudPreferences??RevisionCloudDefaults.Default);
    private bool PickRevisionCloud(Point at,int clicks)
    {
        if(cloudSource is null)return false;
        try
        {
            var point=PickDrawingPoint(at);
            if(cloudMode==RevisionCloudMode.Polygon && cloudPoints.Count>=3 && (clicks>=2 || Distance(at,Map(World(cloudPoints[0])))<8)){FinishRevisionCloud(CloudCandidate(cloudPoints));return true;}
            if(cloudPoints.Count==0 || cloudPoints[^1]!=point)cloudPoints.Add(point);
            cloudDragged=false;CaptureMouse();
        }catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}InvalidateVisual();return true;
    }
    private bool MoveRevisionCloud(Point at)
    {
        if(cloudSource is null)return false;
        cloudHover=PickDrawingPoint(at);cloudPreview=null;
        try
        {
            if(cloudMode!=RevisionCloudMode.Rectangle && IsMouseCaptured && cloudPoints.Count>0 && Distance(at,Map(World(cloudPoints[^1])))>=(cloudMode==RevisionCloudMode.Polygon?16:6) && cloudPoints.Count<2048){cloudPoints.Add(cloudHover.Value);cloudDragged=true;}
            if(cloudPoints.Count>0)
            {
                IEnumerable<PlanPoint> points=cloudMode==RevisionCloudMode.Rectangle?[cloudPoints[0],new(cloudHover.Value.X,cloudPoints[0].Y),cloudHover.Value,new(cloudPoints[0].X,cloudHover.Value.Y)]:cloudMode==RevisionCloudMode.Polygon && cloudPoints[^1]!=cloudHover.Value?cloudPoints.Append(cloudHover.Value):cloudPoints;
                cloudPreview=CloudCandidate(points);
            }
        }catch(ArgumentException){}InvalidateOverlay();return true;
    }
    private bool ReleaseRevisionCloud(Point at)
    {
        if(cloudSource is null || !IsMouseCaptured)return false;
        MoveRevisionCloud(at);ReleaseMouseCapture();if(cloudMode==RevisionCloudMode.Polygon && !cloudDragged)return true;
        try{FinishRevisionCloud(cloudPreview??throw new ArgumentException("Draw a closed outline with at least three distinct points."));}catch(Exception ex)when(MainWindow.IsUserError(ex)){cloudPoints.Clear();cloudPreview=null;Report(ex.Message);}InvalidateVisual();return true;
    }
    private void FinishRevisionCloud(DrawingAnnotation item)
    {
        var source=cloudSource!;var mode=cloudMode;DetailChanged?.Invoke(this,new(source,item,null));if(annotationProject?.Annotations.Any(a=>a.Id==item.Id)==true)BeginRevisionCloud(mode);
    }
    private void DrawRevisionCloud(DrawingContext dc)
    {
        if(cloudPreview is {} item && cloudSource is {} p)DrawAnnotation(dc,item,item.Geometry(p),SelectionBrush,false);
        else if(cloudPoints.Count>0){var pen=new Pen(SelectionBrush,1);for(var i=1;i<cloudPoints.Count;i++)dc.DrawLine(pen,Map(World(cloudPoints[i-1])),Map(World(cloudPoints[i])));if(cloudHover is {} at)dc.DrawLine(pen,Map(World(cloudPoints[^1])),Map(World(at)));}
    }
    internal void ReviewCloudPointer(PlanPoint at,string action){EnsureView();var p=Map(World(at));if(action=="pick")PickRevisionCloud(p,1);else if(action=="double")PickRevisionCloud(p,2);else if(action=="move")MoveRevisionCloud(p);else if(action=="release")ReleaseRevisionCloud(p);else throw new ArgumentException("Unknown review action.");}
}
public partial class MainWindow
{
    private void StartRevisionCloud(object sender,RoutedEventArgs e)=>TryAction(()=>GridPreview.BeginRevisionCloud(Enum.Parse<RevisionCloudMode>((string)((FrameworkElement)sender).Tag)));
    private void EditCloudPreferences(object sender,RoutedEventArgs e)=>new RevisionCloudDialog(workspace,null,()=>Refresh("Revision cloud preferences saved.")){Owner=this}.ShowDialog();
}
