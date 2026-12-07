using System.Windows;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class ReferenceSystemDialog : Window
{
    private readonly ReferenceSystemDraft draft;
    private readonly Action<ReferenceSystemDraft> commit;

    public ReferenceSystemDialog(ReferenceSystemDraft draft, Action<ReferenceSystemDraft> commit)
    {
        this.draft = draft; this.commit = commit;
        InitializeComponent(); DataContext = draft;
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        try { commit(draft); DialogResult = true; }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
    }
}
