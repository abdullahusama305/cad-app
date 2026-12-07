using System.Windows;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void SplitSelectedBeam(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var beam=SelectedBeam();var preview=workspace.PreviewSplitBeam(beam.Id);
        if(MessageBox.Show(this,preview.Description,"Split Beam",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
        workspace.ApplyDetailing(preview);Refresh("Beam split at its intermediate columns.",selectedSupport:beam.Id);
    });
}
