using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private DrawingAnnotation? lastBridging;
    private void PlanReferenceBridging(object sender,RoutedEventArgs e)
    {
        var ids=SelectedJoistIds();if(ids.Length<2){Status.Text="Select at least two parallel joists for a bridging reference layout.";return;}
        new BridgingReferenceDialog(workspace,ids,()=>Refresh("Reference bridging rows added. Review and re-mark affected members.")){Owner=this}.ShowDialog();
    }
    private void ReviewReferenceBridging(object sender,RoutedEventArgs e)=>new BridgingReferenceReviewDialog(workspace,()=>Refresh("Bridging reference run updated.")){Owner=this}.ShowDialog();
    private void LoadBridgingReferenceDemo(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","bridging-reference-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Beam study");GridPreview.ZoomExtents();
        Status.Text="V37 synthetic bridging layout: Tools → Bridging reference runs to inspect inputs and regenerate rows. Test values are not a project design.";
    });
    private void StartBridging(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginBridging();});
    private void OnBridgingPicked(object? sender,BridgingPickedEventArgs e)
    {
        var row=lastBridging is {} old?e.Row with {Kind=old.Kind,BridgingPlane=old.BridgingPlane,Division=old.Division,Material=old.Material,Text=old.Text,Quantity=old.Quantity,BridgingDetail=old.BridgingDetail,BridgingStyle=old.BridgingStyle! with {LabelOffset=default}}:e.Row with {Division="01",BridgingPlane=BridgingPlane.Both};
        var dialog=new BridgingCreationDialog(e.Source,row,linkJoists:lastBridging?.IsLinkedBridging){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} result)TryAction(()=>{
            workspace.ApplyDetailing(workspace.PreviewBridgingDrawing(e.Source,result));lastBridging=result;Refresh("Bridging placed. Settings retained for the next row; Esc ends placement.");
        });
        GridPreview.BeginBridging();
    }
    private void EditBridging(DrawingAnnotation row)
    {
        var source=workspace.Project;var dialog=new BridgingPropertiesDialog(source,row){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} result)TryAction(()=>{workspace.ApplyDetailing(workspace.PreviewBridgingDrawing(source,result));Refresh("Bridging updated. Undo restores the previous row.");GridPreview.SelectDetail(result.Id);});
    }
    private void EditBridgingStations()
    {
        if(workspace.Project.Annotations.FirstOrDefault(a=>a.Id==GridPreview.SelectedAnnotationId && a.IsLinkedBridging) is not {} row)return;
        new LinkedBridgingDialog(workspace,row,()=>{Refresh("Linked stations updated.");GridPreview.SelectDetail(row.Id);}){Owner=this}.ShowDialog();
    }
    private void LoadConditionAttachmentDemo(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","conditions-attachments-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Demo");
        Status.Text="V32 synthetic study: wall, girder and column conditions. Double-click joists to edit both supports and stations; Libraries → Smart Sections shows the expanded gallery.";
    });
    private void LoadSmartSectionDemo(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","smart-sections-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Demo");
        Status.Text="V31 synthetic study: Libraries → Smart Sections; double-click a joist for K/LH sections or a beam for both endpoint attachments.";
    });
    private void LoadBridgingDrawingDemo(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","bridging-drawing-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Text and bars");lastBridging=null;
        Status.Text="V30 bridging study: double-click a row, drag its midpoint or tag grip, or use Tools → Bridging. Materials and positions are entered explicitly.";
    });
}
