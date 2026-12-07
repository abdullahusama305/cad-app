using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void AddDetailMarkup(AnnotationKind kind)=>new DetailMarkupDialog(workspace,CanvasPlanPicker.SelectedItem as string ?? "plan_1",SelectedModelIds(),null,kind,()=> {Refresh("Detail annotation added."); GridPreview.ZoomExtents();}) {Owner=this}.ShowDialog();
    private void AddLeaderNote(object sender,RoutedEventArgs e)=>AddDetailMarkup(AnnotationKind.LeaderNote);
    private void AddDetailCallout(object sender,RoutedEventArgs e)=>AddDetailMarkup(AnnotationKind.DetailCallout);
    private void AddPointDimension(object sender,RoutedEventArgs e)=>AddDetailMarkup(AnnotationKind.PointDimension);
    private void AddConnectionDiagram(object sender,RoutedEventArgs e)=>AddDetailMarkup(AnnotationKind.SeatConnectionDiagram);
    private void EditSeatConnections(object sender,RoutedEventArgs e)=>TryAction(()=>new ConnectionBatchDialog(workspace,SelectedModelIds(),()=>Refresh("Connection details updated.")) {Owner=this}.ShowDialog());
    private void AddJoistEndDiagram(object sender,RoutedEventArgs e)=>AddDetailMarkup(AnnotationKind.JoistEndDiagram);
    private void LoadMarkupDemo(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","markup-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Detail study");
        Status.Text="V17 synthetic demo: linked leaders, detail callouts, point dimensions and recorded joist end diagrams.";
    });
}
