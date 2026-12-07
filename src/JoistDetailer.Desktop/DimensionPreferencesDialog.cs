using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class DimensionPreferencesDialog : Window
{
    // Two-column fields and leader group follow V05-intro@0:00.
    public DimensionPreferencesDialog(ProjectWorkspace workspace, Action changed)
    {
        Title = "Dimension Preferences";
        Width = 375;
        MaxHeight = SystemParameters.WorkArea.Height - 40;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var source = workspace.Project;
        var preferences = source.DimensionCreationPreferences ?? new() { LengthDenominator = source.Settings.DimensionPrecisionDenominator };
        var lengths = new[] { 1, 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024 };
        var angles = new[] { 1m, .1m, .01m, .001m, .0001m };
        var length = new ComboBox { ItemsSource = lengths.Select(x => x == 1 ? "1\"" : $"1/{x}\"").ToArray(), SelectedIndex = Array.IndexOf(lengths, preferences.LengthDenominator) };
        var angle = new ComboBox { ItemsSource = angles.Select(x => x.ToString(CultureInfo.InvariantCulture)).ToArray(), SelectedIndex = Array.IndexOf(angles, preferences.AngleAccuracy) };
        var count = new TextBox { Text = preferences.EquidistantThreshold.ToString(CultureInfo.InvariantCulture) };
        var quantity = new CheckBox { Content = "Show quantity", IsChecked = preferences.ShowQuantity, Margin = new Thickness(0, 4, 0, 4) };
        var leader = new CheckBox { Content = "Automatic leader creation", IsChecked = preferences.AutomaticLeader };
        var space = new TextBox { Text = preferences.MinimumLeaderSpace.ToArchitecturalExact() };
        var metric = new CheckBox { Content = "Show metric values", IsChecked = preferences.ShowMetric, Margin = new Thickness(0, 8, 0, 4) };
        var panel = new StackPanel { Margin = new Thickness(12) };
        var fields = new Grid();
        fields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(205) });
        fields.ColumnDefinitions.Add(new ColumnDefinition());
        void Row(string label, FrameworkElement input)
        {
            var row = fields.RowDefinitions.Count;
            fields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var caption = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 8, 5), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(caption, row); fields.Children.Add(caption);
            Grid.SetRow(input, row); Grid.SetColumn(input, 1);
            input.Margin = new Thickness(0, 3, 0, 6); fields.Children.Add(input);
        }
        Row("Length Accuracy", length);
        Row("Angle Accuracy", angle);
        Row("Number of elements for equidistant dimensions", count);
        Row("", quantity);
        panel.Children.Add(fields);
        var leaderFields = new Grid();
        leaderFields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(195) });
        leaderFields.ColumnDefinitions.Add(new ColumnDefinition());
        leaderFields.Children.Add(new TextBlock { Text = "Minimum space required", VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(space, 1); leaderFields.Children.Add(space);
        panel.Children.Add(new GroupBox { Header = leader, Content = leaderFields });
        void UpdateLeader() => leaderFields.IsEnabled = leader.IsChecked == true;
        leader.Checked += (_, _) => UpdateLeader(); leader.Unchecked += (_, _) => UpdateLeader(); UpdateLeader();
        panel.Children.Add(metric);
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Firebrick };
        panel.Children.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var ok = new Button { Content = "OK", IsDefault = true, MinWidth = 75 };
        ok.Click += (_, _) =>
        {
            try
            {
                if (!workspace.IsCurrent(source)) throw new ArgumentException("The project changed; reopen dimension preferences.");
                workspace.SetDimensionCreationPreferences(new() { LengthDenominator = lengths[length.SelectedIndex], AngleAccuracy = angles[angle.SelectedIndex],
                    EquidistantThreshold = int.Parse(count.Text, CultureInfo.InvariantCulture), ShowQuantity = quantity.IsChecked == true,
                    AutomaticLeader = leader.IsChecked == true, MinimumLeaderSpace = Length.Parse(space.Text), ShowMetric = metric.IsChecked == true });
                changed(); DialogResult = true;
            }
            catch (Exception ex) when (MainWindow.IsUserError(ex)) { error.Text = ex.Message; }
        };
        actions.Children.Add(ok); actions.Children.Add(new Button { Content = "Cancel", IsCancel = true, MinWidth = 75 });
        panel.Children.Add(actions);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}

public partial class MainWindow
{
    private void EditDimensionCreationPreferences(object sender, RoutedEventArgs e) => TryAction(() =>
        new DimensionPreferencesDialog(workspace, () => Refresh("Dimension preferences saved for new dimensions.")) { Owner = this }.ShowDialog());
}
