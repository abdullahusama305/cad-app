using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class GridAxisDialog : Window
{
    private readonly GridAxisDraft draft;
    private readonly Action<GridAxisDraft> commit;

    public GridAxisDialog(GridAxisDraft draft, Action<GridAxisDraft> commit)
    {
        this.draft = draft; this.commit = commit;
        InitializeComponent();
        FamilyPicker.ItemsSource = Enum.GetValues<GridAxisFamily>();
        BubblePicker.ItemsSource = Enum.GetValues<GridBubblePlacement>();
        StatePicker.ItemsSource = Enum.GetValues<GridAxisDisplayState>();
        DataContext = draft;
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        try { commit(draft); DialogResult = true; }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
    }
}
