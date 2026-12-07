using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class ProjectSettingsDialog : Window
{
    private readonly Action<ProjectSettings> apply;
    private List<CadLayerDraft> layers = [];
    private RevisionCloudDefaults? cloudPreferences;

    public ProjectSettingsDialog(ProjectSettings initial, Action<ProjectSettings> apply)
    {
        InitializeComponent();
        this.apply = apply;
        UnitsPicker.ItemsSource = Enum.GetValues<DrawingUnitSystem>();
        SheetSizePicker.ItemsSource = Enum.GetValues<SheetSize>();
        OrientationPicker.ItemsSource = Enum.GetValues<SheetOrientation>();
        Load(ProjectSettingsDraft.From(initial.WithFixedDrawingStyle()));
    }

    private void Load(ProjectSettingsDraft draft)
    {
        cloudPreferences = draft.CloudPreferences;
        UnitsPicker.SelectedItem = draft.UnitSystem;
        ScaleDenominator.Text = draft.DrawingScaleDenominator;
        SheetSizePicker.SelectedItem = draft.SheetSize;
        OrientationPicker.SelectedItem = draft.SheetOrientation;
        MinorGrid.Text = draft.MinorGrid;
        MajorGrid.Text = draft.MajorGrid;
        DimensionDenominator.Text = draft.DimensionPrecisionDenominator;
        SnapEnabled.IsChecked = draft.SnapEnabled;
        ObjectSnapEnabled.IsChecked = draft.ObjectSnapEnabled;
        OrthoEnabled.IsChecked = draft.OrthoEnabled;
        PolarEnabled.IsChecked = draft.PolarTrackingEnabled;
        MonochromePlot.IsChecked = draft.MonochromePlot;
        CenterDrawing.IsChecked = draft.CenterDrawing;
        layers = draft.Layers;
        LayersGrid.ItemsSource = layers;
        UpdateScaleDescription();
    }

    private ProjectSettingsDraft Read() => new()
    {
        CloudPreferences = cloudPreferences,
        UnitSystem = (DrawingUnitSystem)UnitsPicker.SelectedItem,
        DrawingScaleDenominator = ScaleDenominator.Text,
        SheetSize = (SheetSize)SheetSizePicker.SelectedItem,
        SheetOrientation = (SheetOrientation)OrientationPicker.SelectedItem,
        WorkspaceBackgroundHex = FixedDrawingStyle.Background,
        MinorGrid = MinorGrid.Text,
        MajorGrid = MajorGrid.Text,
        DimensionPrecisionDenominator = DimensionDenominator.Text,
        SnapEnabled = SnapEnabled.IsChecked == true,
        ObjectSnapEnabled = ObjectSnapEnabled.IsChecked == true,
        OrthoEnabled = OrthoEnabled.IsChecked == true,
        PolarTrackingEnabled = PolarEnabled.IsChecked == true,
        PlotLineweights = true,
        MonochromePlot = MonochromePlot.IsChecked == true,
        CenterDrawing = CenterDrawing.IsChecked == true,
        Layers = layers
    };

    private void Apply(object sender, RoutedEventArgs e)
    {
        try
        {
            LayersGrid.CommitEdit();
            LayersGrid.CommitEdit();
            apply(Read().ToSettings().WithFixedDrawingStyle());
            DialogResult = true;
        }
        catch (Exception ex) when (MainWindow.IsUserError(ex))
        {
            MessageBox.Show(this, ex.Message, "Invalid project settings", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RestoreDefaults(object sender, RoutedEventArgs e) =>
        Load(ProjectSettingsDraft.From(ProjectSettings.ProposedDefaults.WithFixedDrawingStyle()));

    private void UpdateScaleDescription()
    {
        if (int.TryParse(ScaleDenominator.Text, out var denominator) && denominator > 0)
        {
            var value = ProjectSettings.ProposedDefaults with { DrawingScaleDenominator = denominator };
            ScaleDescription.Text = value.DrawingScaleLabel;
        }
        else ScaleDescription.Text = "";
    }

    private void ScaleChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (ScaleDescription is not null) UpdateScaleDescription();
    }
}
