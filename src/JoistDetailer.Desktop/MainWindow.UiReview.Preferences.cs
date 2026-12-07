using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    // Windows-only: verifies live WPF enabled state, inherited font, menu routing and
    // cancellation. These checks are deliberately not reported as executed on macOS.
    private async Task ReviewPreferenceDialogs(Func<Window, string, Task> capture, Action<bool, string> check)
    {
        static IEnumerable<DependencyObject> Children(DependencyObject parent)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
            {
                yield return child;
                foreach (var descendant in Children(child)) yield return descendant;
            }
        }
        static string Caption(ContentControl control) => control.Content?.ToString() ?? "";
        var before = ProjectStorage.Serialize(workspace.Project);
        var general = new ApplicationPreferencesDialog(ApplicationPreferences.Defaults) { Owner = this };
        try
        {
            general.Show();
            await capture(general, "v41-general-preferences");
            var controls = Children(general).ToArray();
            var activate = controls.OfType<CheckBox>().Single(c => Caption(c) == "Activate");
            check(!controls.OfType<CheckBox>().Any(c => Caption(c) == "Confirm saving"),"V42 quiet recovery does not offer a recurring confirmation toggle");
            var minutes = controls.OfType<TextBox>().Single();
            activate.IsChecked = false;
            check(!minutes.IsEnabled, "V42 disabled Auto Save disables its interval field");
            activate.IsChecked = true;
            check(minutes.IsEnabled, "V42 Auto Save restores its interval field");
            check(controls.OfType<RadioButton>().Select(Caption).Order().SequenceEqual(new[] { "Global", "Reference System" }), "V41 General Preferences uses source position radio choices");
            check(general.Title == "General Preferences" && general.FontFamily.Source == FixedDrawingStyle.FontFamily, "V41 General Preferences uses the source title and shared Arial font");
        }
        finally { general.Close(); }
        check(general.Result is null, "V41 cancelling General Preferences does not return an edit");
        var dimensions = new DimensionPreferencesDialog(workspace, () => throw new InvalidOperationException("Cancelled dimension preferences must not commit.")) { Owner = this };
        try
        {
            dimensions.Show();
            await capture(dimensions, "v41-dimension-preferences");
            var controls = Children(dimensions).ToArray();
            var leader = controls.OfType<CheckBox>().Single(c => Caption(c) == "Automatic leader creation");
            var group = controls.OfType<GroupBox>().Single(g => ReferenceEquals(g.Header, leader));
            var fields = (FrameworkElement)group.Content;
            leader.IsChecked = false;
            check(!fields.IsEnabled, "V41 automatic leader off disables minimum-space entry");
            leader.IsChecked = true;
            check(fields.IsEnabled, "V41 automatic leader on enables minimum-space entry");
            check(dimensions.FontFamily.Source == FixedDrawingStyle.FontFamily && controls.OfType<Button>().Any(b => Caption(b) == "OK"), "V41 Dimension Preferences uses Arial and the source OK action");
        }
        finally { dimensions.Close(); }
        var settings = new ProjectSettingsDialog(workspace.Project.Settings, _ => throw new InvalidOperationException("Cancelled drawing parameters must not commit.")) { Owner = this };
        try
        {
            settings.Show();
            await capture(settings, "v41-drawing-parameters");
            var controls = Children(settings).ToArray();
            check(!controls.OfType<TextBox>().Any(t => t.Name == "BackgroundColor"), "V41 Drawing Parameters has no background color editor");
            check(controls.OfType<DataGrid>().SelectMany(g => g.Columns).All(c => c.Header?.ToString() is not "Screen color" and not "Lineweight mm"), "V41 standard color and weight columns are absent");
            check(controls.OfType<Expander>().Single().IsExpanded == false, "V41 supplementary linetypes and reset controls start collapsed");
        }
        finally { settings.Close(); }
        var menuItems = Children(MainMenu).OfType<MenuItem>().ToArray();
        check(!menuItems.Any(m => m.Header?.ToString() is "Restore video colors" or "Match Sample 2 colors"), "V41 standard color preset commands are absent from the shell");
        check(menuItems.Any(m => m.Header?.ToString() == "Sample studies") && menuItems.Any(m => m.Header?.ToString() == "Advanced tools"), "V41 sample studies and maintenance routes remain available under Help");
        check(before == ProjectStorage.Serialize(workspace.Project), "V41 preference captures and cancellations preserve the complete project");
    }
}
