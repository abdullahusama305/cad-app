using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class GridOffsetDialog : Window
{
    private readonly GridOffsetDraft draft;
    private readonly Action<GridOffsetDraft> commit;

    public GridOffsetDialog(string referenceName, GridOffsetDraft draft, Action<GridOffsetDraft> commit)
    {
        this.draft = draft; this.commit = commit;
        InitializeComponent();
        ConstructionTarget.IsChecked=draft.ToConstructionLine;
        ReferenceLabel.Text = $"Reference axis: {referenceName}";
        CountInput.Text = draft.Count; SpacingInput.Text = draft.Spacing;
        PrefixInput.Text = draft.AdditionalPrefix; AutoMarkInput.Text = draft.AutoMark;
        SuffixInput.Text = draft.Suffix; Ascending.IsChecked = draft.NumberIncrement == 1;
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        try
        {
            draft.ToConstructionLine=ConstructionTarget.IsChecked==true;
            draft.Count = CountInput.Text; draft.Spacing = SpacingInput.Text;
            draft.AdditionalPrefix = PrefixInput.Text; draft.AutoMark = AutoMarkInput.Text;
            draft.Suffix = SuffixInput.Text; draft.NumberIncrement = Ascending.IsChecked == true ? 1 : -1;
            commit(draft); DialogResult = true;
        }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
    }

    private void UpdateTotal(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (TotalLength is null || CountInput is null || SpacingInput is null) return;
        try { TotalLength.Text = (Length.Parse(SpacingInput.Text) * int.Parse(CountInput.Text)).ToArchitecturalExact(); }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { TotalLength.Text = ""; }
    }
}
