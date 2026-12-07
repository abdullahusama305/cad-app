using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public sealed class EngineeringReviewDialog:OperationDialog
{
    public EngineeringReviewDialog(ProjectWorkspace w,Action changed):base("Drawing engineering review",1150,780)
    {
        var summary=Message("");
        Message("Checks use the current drawing geometry and catalog. Retaining an exception never changes a failed check into a pass. No declines retention without changing the project; Undo last project edit restores the last complete edit, including its geometry and marks.");
        var grid=new DataGrid{IsReadOnly=true,AutoGenerateColumns=false,Height=290,SelectionMode=DataGridSelectionMode.Extended};Fields.Children.Add(grid);
        foreach(var (label,path,width) in new[]{("Mark","Mark",70d),("Plan","Plan",100d),("Designation","Designation",110d),("Load/span check","State",145d),("Catalog name","ReferenceStatus",100d),("Exception","Acknowledgement",150d),("Reason","Check.Reason",420d)})
            grid.Columns.Add(new DataGridTextColumn{Header=label,Binding=new System.Windows.Data.Binding(path),Width=width});
        var detail=Message("Select a row to read its complete reason.");
        grid.SelectionChanged+=(_,_)=>detail.Text=grid.SelectedItem is EngineeringReviewRow r?r.Check.Reason+(r.ExpiredSelection?" Previous candidate selection was based on different inputs.":""):"Select a row.";
        var reviewer=TextField("Reviewer for retained exceptions","");var reason=TextField("Reason for retained exceptions","");
        var undo=new Button{Content="Undo last project edit",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(undo);
        void Populate(){grid.ItemsSource=w.EngineeringStatus;summary.Text=EngineeringReview.Summary(w.EngineeringStatus);undo.IsEnabled=w.CanUndo;}
        var keep=new Button{Content="Keep selected failed/unsupported designations…",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(keep);
        keep.Click+=(_,_)=>
        {
            try
            {
                var ids=grid.SelectedItems.Cast<EngineeringReviewRow>().Select(r=>r.Id).ToArray();
                if(ids.Length==0)throw new ArgumentException("Select the failed or unsupported rows to retain.");
                if(MessageBox.Show(this,$"Keep {ids.Length} selected designation(s) as explicitly nonstandard?\n\nYes records the reviewer and reason for the current inputs. No leaves them unresolved and makes no project change. Use Undo last project edit to revert the last edit.","Non-Standard Designation",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                w.RetainEngineeringIssues(ids,reviewer.Text,reason.Text);changed();Populate();Error.Text="";
            }
            catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}
        };
        undo.Click+=(_,_)=>{if(w.Undo()){changed();Populate();Error.Text="Last project edit undone.";}};
        var inputs=new Button{Content="Open loads, candidate selection and reference inputs…",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(inputs);
        inputs.Click+=(_,_)=>{new EngineeringDialog(w,()=>{changed();Populate();}){Owner=this}.ShowDialog();Populate();};
        Accept.Content="Close";Accept.Click+=(_,_)=>DialogResult=true;Cancel.Visibility=Visibility.Collapsed;Populate();
    }
}
