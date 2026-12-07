using System.Windows;
using System.Windows.Controls;

namespace JoistDetailer.Desktop;

public sealed class ProjectNameDialog : Window
{
    private readonly TextBox name = new() { Text = "Untitled project" };
    public string ProjectName => name.Text.Trim();

    public ProjectNameDialog(string initialName = "Untitled project")
    {
        name.Text = initialName;
        Title = "New project";
        Width = 430;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = "Project name" });
        panel.Children.Add(name);
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(new Button { Content = "Cancel", IsCancel = true });
        var create = new Button { Content = "Create", IsDefault = true };
        create.Click += (_, _) =>
        {
            if (ProjectName.Length == 0) { error.Text = "Enter a project name."; return; }
            DialogResult = true;
        };
        actions.Children.Add(create);
        panel.Children.Add(actions);
        Content = panel;
        Loaded += (_, _) => { name.Focus(); name.SelectAll(); };
    }
}
