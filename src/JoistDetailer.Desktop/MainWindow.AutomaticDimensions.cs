using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void AddDimensionsBetweenAxes(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var system=SelectedReferenceSystem??throw new ArgumentException("Select a reference system first.");
        new AutomaticDimensionsDialog(workspace,system.Id,()=>Refresh("Dimensions between axes added.")){Owner=this}.ShowDialog();
    });
}
public sealed class AutomaticDimensionsDialog:OperationDialog
{
    public AutomaticDimensionsDialog(ProjectWorkspace w,Guid system,Action changed):base("Add dimensions between axes",620,380)
    {
        var clearance=new TextBox{Text="2'"};Fields.Children.Add(new TextBlock{Text="Clearance before axis extension ends"});Fields.Children.Add(clearance);
        var hidden=new CheckBox{Content="Include hidden / invisible axes"};Fields.Children.Add(hidden);var details=Message("");DetailingPreview? preview=null;
        void Update(){try{preview=w.PreviewAutomaticGridDimensions(system,Length.Parse(clearance.Text),hidden.IsChecked==true);details.Text=preview.Description;Error.Text="";Accept.IsEnabled=preview.NewIds.Length>0;}catch(Exception ex)when(MainWindow.IsUserError(ex)){preview=null;Error.Text=ex.Message;Accept.IsEnabled=false;}}
        clearance.TextChanged+=(_,_)=>Update();hidden.Checked+=(_,_)=>Update();hidden.Unchecked+=(_,_)=>Update();Accept.Click+=(_,_)=>Commit(()=>{w.ApplyDetailing(preview??throw new ArgumentException("Preview the dimensions first."));changed();});Update();
    }
}
