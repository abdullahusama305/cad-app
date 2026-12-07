using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class PlacementDialog : Window
{
    private readonly JoistInstance joist;
    private readonly ImmutableArray<SupportElement> supports;
    private readonly PlacementDraft draft;
    private readonly Action<PlacementDraft> commit;

    public PlacementDialog(JoistInstance joist, ImmutableArray<SupportElement> supports,
        PlacementDraft draft, Action<PlacementDraft> commit)
    {
        this.joist = joist; this.supports = supports; this.draft = draft; this.commit = commit;
        InitializeComponent();
        var choices = supports.Select(s => new SupportChoice(s.Id,
            $"{s.Name} · {s.Kind} · {s.DivisionId}")).ToArray();
        StartSupportPicker.ItemsSource = choices;
        EndSupportPicker.ItemsSource = choices;
        Heading.Text = $"Place {joist.PieceMark} on {joist.PlanId}";
        DataContext = draft;
    }

    private void DialogLoaded(object sender, RoutedEventArgs e) => RefreshPreview();
    private void InputChanged(object sender, EventArgs e) { if (IsLoaded) RefreshPreview(); }

    private void RefreshPreview()
    {
        try
        {
            var placement = draft.ToPlacement();
            var points = PlacementOperations.Resolve(placement, supports, joist.PlanId);
            var length = PlacementOperations.DeriveReferenceLength(placement, supports, joist.PlanId);
            Preview.Text = $"{length.ToArchitecturalExact()} · "
                + $"({points.Start.X.ToArchitecturalExact()}, {points.Start.Y.ToArchitecturalExact()}) to "
                + $"({points.End.X.ToArchitecturalExact()}, {points.End.Y.ToArchitecturalExact()})";
            var skew=JoistGeometry.DeriveSkew(placement,supports,joist.PlanId,true);
            Preview.Text += $"\nEnd skew ratios: {skew?.LeftRatio?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "unknown"} / {skew?.RightRatio?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "unknown"}";
            Error.Text = "";
        }
        catch (Exception ex) when (MainWindow.IsUserError(ex))
        {
            Preview.Text = ex.Message;
        }
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        try { commit(draft); DialogResult = true; }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
    }

    private sealed record SupportChoice(Guid Id, string Label);
}
