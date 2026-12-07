using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private LeaderPathSession? leaderPathSession;
    private DrawingAnnotation? leaderPathPreview;
    public void BeginLeaderPath()
    {
        if(annotationProject is null || modelPlan is null)throw new ArgumentException("Choose a drawing plan first.");
        CancelTransientInteraction();ClearSelection();LabelEditingEnabled=false;InteractionMode=GridViewportMode.DetailPoints;leaderPathSession=new(annotationProject,modelPlan);Cursor=Cursors.Cross;Focus();
        Report("Leader: click the arrow tip, then each corner and the text endpoint. Enter opens Text Editor; Esc cancels; Cancel in that editor keeps the bare leader.");
    }
    private void CancelLeaderPath(){leaderPathSession?.Cancel();leaderPathSession=null;leaderPathPreview=null;}
    private PlanPoint LeaderPathPoint(Point at)
    {
        var p=PickDrawingPoint(at);if(leaderPathSession is {Points.IsEmpty:false} s && settings.OrthoEnabled){var last=s.Points[^1];p=decimal.Abs((p.X-last.X).Inches)>=decimal.Abs((p.Y-last.Y).Inches)?p with {Y=last.Y}:p with {X=last.X};}return p;
    }
    private void PickLeaderPath(Point at)
    {
        try{leaderPathSession!.Pick(LeaderPathPoint(at));leaderPathPreview=leaderPathSession.Preview();Report($"Leader: {leaderPathSession.Points.Length} points. Continue clicking; Enter finishes and opens Text Editor; Esc cancels.");}catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}InvalidateVisual();
    }
    private bool MoveLeaderPath(Point at)
    {
        if(panning || leaderPathSession is null)return false;
        try{leaderPathPreview=leaderPathSession.Preview(LeaderPathPoint(at));}catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}InvalidateOverlay();return true;
    }
    private void DrawLeaderPath(DrawingContext dc)
    {
        if(leaderPathSession is not {} s)return;
        if(leaderPathPreview is {} a)DrawAnnotation(dc,a,a.Geometry(s.Source),SelectionBrush,false);
        foreach(var point in s.Points)dc.DrawEllipse(null,new Pen(SelectionBrush,1),Map(World(point)),3,3);
    }
    public bool TryFinishLeaderPath()
    {
        if(leaderPathSession is not {} session)return false;
        try
        {
            var item=session.Finish();CancelLeaderPath();InteractionMode=GridViewportMode.Select;Cursor=Cursors.Arrow;InvalidateVisual();
            if(item is null){Report("Leader cancelled: fewer than two points.");return true;}
            var editor=new DrawingTextDialog(session.Source,item){Owner=Window.GetWindow(this)};
            var result=editor.ShowDialog()==true?editor.Result??item:item;DetailChanged?.Invoke(this,new(session.Source,result,null));
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){CancelLeaderPath();Report(ex.Message);}
        return true;
    }
    private static IEnumerable<(int Index,PlanPoint Point)> LeaderPathGrips(DrawingAnnotation a)=>a.LeaderPoints.Take(a.LeaderPoints.Length-1).Select((p,i)=>(Index:i,Point:p)).Prepend((Index:-1,Point:a.Start));
    internal void ReviewLeaderPathPointer(PlanPoint at,string action){EnsureView();var p=Map(World(at));if(action=="pick")PickLeaderPath(p);else if(action=="move")MoveLeaderPath(p);else throw new ArgumentException("Unknown review action.");}
}
public partial class MainWindow
{
    private void StartContinuousLeader(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginLeaderPath();});
}
