using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private Guid[] SelectedModelIds()=>GridPreview.SelectedObjectIds.Where(id=>workspace.Supports.Any(s=>s.Id==id)||workspace.Project.Joists.Any(j=>j.Id==id)).ToArray();
    private void TransformMembers(object sender,RoutedEventArgs e)
    {
        var ids=SelectedModelIds(); if(ids.Length==0) { Status.Text="Select model members first (Ctrl-click or drag a selection box)."; return; }
        new ModelTransformDialog(workspace,ids,added=> { Refresh("Move / copy applied. Undo restores the entire operation."); RestoreModelSelection(added.IsEmpty?ids:added.ToArray()); }) { Owner=this }.ShowDialog();
    }
    private void ConvertBeamToJoists(object sender,RoutedEventArgs e)
    {
        var beam=workspace.Supports.FirstOrDefault(s=>s.Id==GridPreview.SelectedObjectId && s.Kind==SupportKind.Beam);
        if(beam is null) { Status.Text="Select a source beam first."; return; }
        new BeamConversionDialog(workspace,beam,ids=> { Refresh("Joist run created from beam geometry. Review properties and assign piece marks."); RestoreModelSelection(ids.ToArray()); }) { Owner=this }.ShowDialog();
    }
    private void OpenSmartSectionGallery(object sender,RoutedEventArgs e)=>new SmartSectionGallery(workspace,SelectedJoistIds(),()=>Refresh("Smart-section assignments updated. Review pending piece marks.")) { Owner=this }.ShowDialog();
    private void EditMemberLabels(object sender,RoutedEventArgs e)
    {
        var ids=SelectedModelIds(); if(ids.Length==0) { Status.Text="Select supports or joists to edit their labels."; return; }
        new MemberLabelDialog(workspace,ids,()=>Refresh("Member label settings updated.")) { Owner=this }.ShowDialog();
    }
    private void ToggleMemberLabelEditing(object sender,RoutedEventArgs e)
    {
        var enabled=!GridPreview.LabelEditingEnabled; SelectViewportTool(sender,e); GridPreview.LabelEditingEnabled=enabled; GridPreview.Focus();
        Status.Text=enabled?"Label editing: drag a member or dimension label. Repeat the assigned shortcut or press Esc to exit.":"Selection tool.";
    }
    private void OnMemberLabelMoved(object? sender,MemberLabelMovedEventArgs e)=>TryAction(()=> { workspace.MoveMemberLabel(e.Id,e.Delta); Refresh("Member label moved. Label editing remains active."); });
    private void AttachToColumn(object sender,RoutedEventArgs e)
    {
        var s=workspace.Supports.FirstOrDefault(s=>s.Id==GridPreview.SelectedObjectId && s.Kind!=SupportKind.Column);
        if(s is null) { Status.Text="Select a beam, wall or girder first."; return; }
        new ColumnAttachmentDialog(workspace,s,()=>Refresh("Column attachment updated; connected joists recalculated.")) { Owner=this }.ShowDialog();
    }
    private void LoadDetailingDemo(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","detailing-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); Refresh("Synthetic V13 detailing demo: condition templates, column-linked beams, member label settings and beam dimensions."); GridPreview.ZoomExtents();
    });
}
