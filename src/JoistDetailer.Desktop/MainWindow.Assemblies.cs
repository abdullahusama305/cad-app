using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void TransformAssembly(object sender,RoutedEventArgs e)
    {
        var ids=SelectedModelIds(); if(ids.Length==0) {Status.Text="Select framing members before rotating or mirroring an assembly."; return;}
        new AssemblyTransformDialog(workspace,ids,added=> {Refresh("Assembly transformed. Review marks and linked annotations."); RestoreModelSelection(added.IsEmpty?ids:added.ToArray()); GridPreview.ZoomExtents();}) {Owner=this}.ShowDialog();
    }
    private void ReverseJoistEnds(object sender,RoutedEventArgs e)
    {
        var ids=SelectedJoistIds(); if(ids.IsEmpty) {Status.Text="Select placed joists to reverse their start and end."; return;}
        new ReverseEndsDialog(workspace,ids,()=>Refresh("Joist ends reversed. Review pending marks.")) {Owner=this}.ShowDialog();
    }
    private void PlaceBridgingRows(object sender,RoutedEventArgs e)
    {
        var ids=SelectedJoistIds(); if(ids.Length<2) {Status.Text="Select at least two parallel joists for linked bridging rows."; return;}
        new BridgingRowsDialog(workspace,ids,()=>Refresh("Linked bridging rows added. Review material and scheduled quantity.")) {Owner=this}.ShowDialog();
    }
    private void LoadAssemblyDemo(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","assembly-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Assembly study");
        Status.Text="V15 synthetic demo: rotated framing, linked bridging rows and reversed joist ends.";
    });
}
