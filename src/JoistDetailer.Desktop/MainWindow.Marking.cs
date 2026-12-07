using System.Windows;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void ConfigureAutomaticMarking(object sender,RoutedEventArgs e)=>new AutomaticMarkingDialog(workspace,()=>Refresh("Automatic re-marking settings applied. Undo restores settings and marks together.")){Owner=this}.ShowDialog();
    private void LoadDrawingPagesStudy(object sender,RoutedEventArgs e) => TryAction(()=>
    {
        var candidate=JoistDetailer.Workspace.ProjectWorkspace.FromSample(JoistDetailer.Core.ProjectStorage.Load(
            System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","additional-pages-demo.joist.json")));
        if(!ConfirmSave()) return;
        AdoptWorkspace(candidate);Refresh("Synthetic drawing pages study. General Info has two additional title boxes; open File → CAD software transfer to edit pages and try transfer options.");GridPreview.ZoomExtents();
    });

    private void LoadCombinedTransferStudy(object sender,RoutedEventArgs e) => TryAction(()=>
    {
        var candidate=JoistDetailer.Workspace.ProjectWorkspace.FromSample(JoistDetailer.Core.ProjectStorage.Load(
            System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","combined-marking-demo.joist.json")));
        if(!ConfirmSave()) return;
        AdoptWorkspace(candidate);Refresh("Synthetic combined marking study. Tools → Joists and girders piecemarker; File → CAD software transfer. A test DWG title block is in Samples.");GridPreview.ZoomExtents();
    });

    private void LoadMarkingDemo(object sender, RoutedEventArgs e) => TryAction(() =>
    {
        var candidate = JoistDetailer.Workspace.ProjectWorkspace.FromSample(JoistDetailer.Core.ProjectStorage.Load(
            System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","marking-workflow-demo.joist.json")));
        if (!ConfirmSave()) return;
        AdoptWorkspace(candidate); Refresh("Synthetic marking demo: 18 pieces. Use Tools → Joists and girders piecemarker. Geometry and notes are for testing only.");
        GridPreview.ZoomExtents();
    });

    private void LoadConnectedWorkflowStudy(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=JoistDetailer.Workspace.ProjectWorkspace.FromSample(JoistDetailer.Core.ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","connected-workflows-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Beam study");GridPreview.ZoomExtents();
        Refresh("Synthetic connected detailing study: depth bar, DJ1–DJ3 design labels, linked bridging and beam-driven rise. Tools → Joist bearing elevations; Tools → Joists and girders piecemarker.");
    });
    private void EditBeamSlopeLinks(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var ids=GridPreview.SelectedObjectIds.Where(id=>workspace.Project.Joists.Any(j=>j.Id==id)).ToArray();
        if(ids.Length==0)throw new ArgumentException("Select the joists whose slopes should follow their beams.");
        if(new BeamSlopeDialog(workspace,ids){Owner=this}.ShowDialog()==true){Refresh("Joist bearing elevations updated. Undo restores the previous slopes and links.");RestoreModelSelection(ids);}
    });
    private void MarkJoists(object sender, RoutedEventArgs e) => TryAction(() =>
    {
        var selection = GridPreview.SelectedObjectIds.ToArray();
        var dialog = new PieceMarkingDialog(workspace, selection, workspace.ApplyCombinedMarks) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            Refresh("Piece marks updated. Undo restores the previous marking in one step.");
            RestoreModelSelection(selection);
        }
    });
}
