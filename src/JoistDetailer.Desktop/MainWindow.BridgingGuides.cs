using System.Windows;
using System.Windows.Controls;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void ToggleBridgingReferencePoints(object sender,RoutedEventArgs e)
    {
        GridPreview.ShowBridgingReferencePoints=sender is MenuItem item?item.IsChecked:!GridPreview.ShowBridgingReferencePoints;
        GridPreview.InvalidateVisual();Status.Text=GridPreview.ShowBridgingReferencePoints?JoistDetailer.Core.BridgingGuides.Scope:"Bridging reference points hidden.";
    }
}
