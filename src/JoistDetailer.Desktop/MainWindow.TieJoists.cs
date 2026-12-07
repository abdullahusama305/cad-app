using System.Windows;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void EditTieJoistPreferences(object sender,RoutedEventArgs e)=>new TieJoistPreferencesDialog(workspace,()=>Refresh("Tie-joist creation preferences saved.")){Owner=this}.ShowDialog();
    private void ApplySelectedTieJoistPreferences(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var preview=workspace.PreviewTieJoistPreferences(SelectedJoistIds());
        if(MessageBox.Show(this,preview.Description,"Apply tie-joist preferences",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
        workspace.ApplyDetailing(preview);Refresh("Tie attachments updated; review affected marks and end details.");
    });
}
