using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void OnQuickCommand(object? sender,CanvasQuickCommandEventArgs e)
    {
        var args=new RoutedEventArgs();
        switch(e.Command)
        {
            case CanvasQuickCommand.Copy:
                var route=JoistDetailer.Workspace.MemberOffsets.Route(workspace.Project,GridPreview.SelectedObjectIds,GridPreview.SelectedAxisId,GridPreview.SelectedConstructionId);
                if(route is JoistDetailer.Workspace.ItemOffsetRoute.Joist or JoistDetailer.Workspace.ItemOffsetRoute.Beam)OffsetSelectedItem(this,args);
                else CopyDrawingItem(this,args);
                break;
            case CanvasQuickCommand.Move:StartQuickMove(this,args);break;
            case CanvasQuickCommand.Delete:DeleteCanvasSelection(this,args);break;
            case CanvasQuickCommand.Labels:ToggleMemberLabelEditing(this,args);break;
        }
    }
    private void DeleteDrawingItems(IEnumerable<Guid> selection)
    {
        var ids=selection.Distinct().ToArray();
        if(ids.Length==0){Status.Text="Select an item to delete.";return;}
        TryAction(()=>
        {
            var preview=workspace.PreviewDeleteDrawingSelection(ids,true);
            var impact=DrawingDeletionImpact.Between(preview.Source,preview.Result,ids);
            if(impact.RequiresConfirmation && MessageBox.Show(this,impact.Prompt,"Delete selected items",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            workspace.ApplyDetailing(preview);
            GridPreview.ClearSelection();
            Refresh($"Deleted {impact.Removed} item{(impact.Removed==1?"":"s")}. Ctrl+Z restores the deletion.");
        });
    }

    private void StartQuickMove(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var ids=SelectedModelIds();
        if(ids.Length==0){Status.Text="Select members to move.";return;}
        if(workspace.Project.Joists.Any(j=>ids.Contains(j.Id)&&j.Placement is null))
        {Status.Text="Place the selected joists on bearing supports before moving them.";return;}
        SelectViewportTool(sender,e);
        var source=workspace.Project;
        GridPreview.BeginMemberMove(source,ids,delta=>
        {
            if(!workspace.IsCurrent(source))throw new InvalidOperationException("The drawing changed. Start Move again.");
            workspace.ApplyDetailing(workspace.PreviewModelTransform(ids,delta,false,1,true));
            Refresh("Members moved. Bearing links, labels and IDs retained; Ctrl+Z restores the move.");
            RestoreModelSelection(ids);
        });
        GridPreview.Focus();Status.Text="Move: pick a base point, then a destination. Esc cancels.";
    });

    private void UpdateSelectionProperties()
    {
        var ids=GridPreview.SelectedObjectIds;
        if(ids.Count>1){SelectionPropertiesText.Text=$"{ids.Count} members selected · Ctrl+E edits the group";return;}
        if(workspace.Project.Joists.FirstOrDefault(j=>j.Id==GridPreview.SelectedObjectId) is {} joist)
        {
            var bearing=joist.Placement is {} p
                ? string.Join(" → ",new[]{p.Start.SupportId,p.End.SupportId}.Select(id=>workspace.Supports.FirstOrDefault(s=>s.Id==id)?.Name??"Unknown")) : "Unplaced";
            var spacing=JoistSelectionSummary.NearestSpacing(workspace.Project,joist);
            SelectionPropertiesText.Text=$"{joist.PieceMark} · {ApprovedDesignations.Normalize(joist.Definition.Designation)} · Span {joist.Definition.ReferenceLength.ToArchitecturalExact()} · Nearest spacing {spacing?.ToArchitecturalExact()??"—"} · Bearing {bearing}";
        }
        else if(workspace.Supports.FirstOrDefault(s=>s.Id==GridPreview.SelectedObjectId) is {} support)
            SelectionPropertiesText.Text=$"{support.Name} · {support.Kind} · {ApprovedDesignations.Normalize(support.Section??"")} · {CurvedSupports.Length(support).ToArchitecturalExact()}";
        else SelectionPropertiesText.Text="";
    }
}
