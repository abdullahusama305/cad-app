using System.Windows;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void OpenNotesLibrary(object sender,RoutedEventArgs e)
    {
        var dialog=new NotesLibraryDialog(workspace){Owner=this};dialog.ShowDialog();Refresh("Note Library updated.");
    }
}
