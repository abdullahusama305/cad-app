using System.Collections.Immutable;
using System.Windows;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private ProjectSnapshot? lastEngineeringSnapshot;
    private ImmutableArray<EngineeringReviewRow> lastEngineeringRows=[];
    private int changedEngineeringIssues;
    private void RefreshEngineeringReview()
    {
        if(!ReferenceEquals(lastEngineeringSnapshot,workspace.Project))
        {
            var rows=workspace.EngineeringStatus;
            changedEngineeringIssues=EngineeringReview.ChangedIssues(lastEngineeringRows,rows).Length;
            lastEngineeringRows=rows;lastEngineeringSnapshot=workspace.Project;
        }
        EngineeringBanner.Visibility=lastEngineeringRows.Any(r=>r.NeedsAttention || r.RetainedNonstandard)?Visibility.Visible:Visibility.Collapsed;
        EngineeringBannerText.Text=EngineeringReview.Summary(lastEngineeringRows)
            +(changedEngineeringIssues>0?$" {changedEngineeringIssues} new or changed since the previous drawing state.":"");
        EngineeringUndo.IsEnabled=workspace.CanUndo;
    }
    private void ReviewEngineeringStatus(object sender,RoutedEventArgs e)=>
        new EngineeringReviewDialog(workspace,()=>Refresh("Engineering review updated.")){Owner=this}.ShowDialog();
    private void UndoEngineeringEdit(object sender,RoutedEventArgs e)
    {
        if(workspace.Undo())Refresh("Last project edit undone; geometry, marks and reference status restored together.");
    }
}
