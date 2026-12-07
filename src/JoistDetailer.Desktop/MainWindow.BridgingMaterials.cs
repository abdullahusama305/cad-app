using System.Windows;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void EditBridgingMaterialLibrary(object sender,RoutedEventArgs e)
    {
        var dialog=new BridgingMaterialLibraryDialog(workspace.Project){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} result)TryAction(()=>{workspace.SetBridgingMaterialLibrary(result);Refresh("Bridging material library saved. Existing rows retain their entered values; Undo restores the library.");});
    }
}
