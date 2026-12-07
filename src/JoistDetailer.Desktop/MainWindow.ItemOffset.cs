using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private int lastItemOffsetCount=1;
    private Length lastItemOffsetDistance=new(50);
    private bool lastBeamOffsetToJoists;
    private void CopySelectedJoists(object sender,RoutedEventArgs e)
    {
        var ids=GridPreview.SelectedObjectIds;
        if(ids.Count==0 || ids.Any(id=>!workspace.Project.Joists.Any(j=>j.Id==id && j.Placement is not null)))
        {Status.Text="Select one or more placed joists, then choose Copy Joist.";return;}
        OffsetSelectedItem(sender,e);
    }
    private void OffsetSelectedItem(object? sender,RoutedEventArgs e)
    {
        var route=MemberOffsets.Route(workspace.Project,GridPreview.SelectedObjectIds,GridPreview.SelectedAxisId,GridPreview.SelectedConstructionId);
        if(route==ItemOffsetRoute.Axis){OffsetAxis(sender??this,e);return;}
        if(route==ItemOffsetRoute.Construction){OffsetConstruction();return;}
        if(route is not (ItemOffsetRoute.Beam or ItemOffsetRoute.Joist)){Status.Text="Select a grid axis, construction line, beam, or parallel joists before choosing Offset.";return;}
        TryAction(()=>{
            SelectViewportTool(this,e);var source=workspace.Project;var ids=GridPreview.SelectedObjectIds.ToArray();
            var id=GridPreview.SelectedObjectId is {} selected && ids.Contains(selected)?selected:ids[0];
            var dialog=new ItemOffsetDialog(source,id,lastItemOffsetCount,lastItemOffsetDistance,lastBeamOffsetToJoists,ids.Where(x=>x!=id).ToArray()){Owner=this};
            if(dialog.ShowDialog()!=true || dialog.Result is not {} request)return;
            lastItemOffsetCount=request.Count;lastItemOffsetDistance=request.Spacing;if(route==ItemOffsetRoute.Beam)lastBeamOffsetToJoists=request.ToJoists;
            GridPreview.BeginMemberOffset(source,request);
        });
    }
    private void OnMemberOffsetSideChosen(object? sender,MemberOffsetSideEventArgs e)
    {
        try
        {
            var preview=workspace.PreviewMemberOffset(e.Source,e.Request,e.Side);workspace.ApplyDetailing(preview);e.Applied=true;
            Refresh("Offset copies placed. Undo restores the complete operation.");RestoreModelSelection(preview.NewIds,preview.NewIds.LastOrDefault());
        }
        catch(Exception ex)when(IsUserError(ex)){e.ErrorMessage=ex.Message;}
    }
}
