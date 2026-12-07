using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public sealed class ApplicationPreferencesDialog : Window
{
    private readonly CheckBox enabled = new() { Content = "Activate", Margin = new Thickness(0, 3, 0, 5) };
    private readonly TextBox minutes = new() { Width = 65 };
    private readonly ComboBox cad = new() { ItemsSource = new[] { "AutoCAD 2013", "AutoCAD 2018" }, MinWidth = 150 };
    private readonly RadioButton global = new() { Content = "Global", GroupName = "Positions", Margin = new Thickness(0, 3, 18, 3) };
    private readonly RadioButton reference = new() { Content = "Reference System", GroupName = "Positions", Margin = new Thickness(0, 3, 0, 3) };
    public ApplicationPreferences? Result { get; private set; }

    // Grouping and captions: V07-intro@3:15 / @3:43. The supported DWG formats
    // and separate recovery-file behavior are the rebuild's existing policy.
    public ApplicationPreferencesDialog(ApplicationPreferences initial)
    {
        Title = "General Preferences";
        Width = 335;
        MaxHeight = SystemParameters.WorkArea.Height - 40;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        enabled.IsChecked = initial.AutoSaveEnabled;
        minutes.Text = initial.AutoSaveMinutes.ToString(CultureInfo.InvariantCulture);
        cad.SelectedIndex = (int)initial.CadVersion;
        global.IsChecked = initial.Positions == PositionCoordinates.Global;
        reference.IsChecked = initial.Positions == PositionCoordinates.ReferenceSystem;
        var panel = new StackPanel { Margin = new Thickness(12) };
        var plan = new StackPanel();
        plan.Children.Add(enabled);
        plan.Children.Add(new TextBlock { Text = "Quiet background recovery", Foreground = Brushes.DimGray, Margin = new Thickness(0, 3, 0, 5) });
        var interval = new StackPanel { Orientation = Orientation.Horizontal };
        interval.Children.Add(new TextBlock { Text = "Minutes:", Width = 75, VerticalAlignment = VerticalAlignment.Center });
        interval.Children.Add(minutes);
        plan.Children.Add(interval);
        var autoSave = new GroupBox { Header = "Auto Save", Content = new GroupBox { Header = "Plan", Content = plan } };
        autoSave.ToolTip = "Recovery copies are saved separately from the project file.";
        panel.Children.Add(autoSave);
        void UpdateEnabled() { interval.IsEnabled = enabled.IsChecked == true; }
        enabled.Checked += (_, _) => UpdateEnabled();
        enabled.Unchecked += (_, _) => UpdateEnabled();
        UpdateEnabled();
        var positions = new StackPanel { Orientation = Orientation.Horizontal };
        positions.Children.Add(global); positions.Children.Add(reference);
        panel.Children.Add(new GroupBox { Header = "Positions", Content = positions });
        panel.Children.Add(new GroupBox { Header = "AutoCAD Version", Content = cad });
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Firebrick, Margin = new Thickness(0, 3, 0, 3) };
        panel.Children.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        var save = new Button { Content = "OK", IsDefault = true, MinWidth = 75 };
        save.Click += (_, _) =>
        {
            if (!int.TryParse(minutes.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                error.Text = "Autosave interval must be a whole number of minutes.";
                return;
            }
            try
            {
                Result = initial with { SchemaVersion = ApplicationPreferences.CurrentSchemaVersion,
                    AutoSaveEnabled = enabled.IsChecked == true, ConfirmAutoSave = false,
                    AutoSaveMinutes = value, CadVersion = (PreferredCadVersion)cad.SelectedIndex,
                    Positions = reference.IsChecked == true ? PositionCoordinates.ReferenceSystem : PositionCoordinates.Global };
                Result.Validate();
                DialogResult = true;
            }
            catch (Exception ex) when (MainWindow.IsUserError(ex)) { error.Text = ex.Message; }
        };
        actions.Children.Add(save);
        actions.Children.Add(new Button { Content = "Cancel", IsCancel = true, MinWidth = 75 });
        panel.Children.Add(actions);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}
