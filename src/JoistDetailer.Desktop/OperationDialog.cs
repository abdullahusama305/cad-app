using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JoistDetailer.Desktop;

/// <summary>Compact scrollable tool dialog; errors keep its edits available for correction.</summary>
public class OperationDialog : Window
{
    protected StackPanel Fields { get; } = new();
    protected Button Accept { get; } = new() { Content = "Apply", IsDefault = true, MinWidth = 85 };
    protected StackPanel Buttons { get; } = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
    protected Button Cancel { get; } = new() { Content = "Cancel", IsCancel = true, MinWidth = 75 };
    protected TextBlock Error { get; } = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };

    public OperationDialog(string title,double width = 610,double height = 630)
    {
        Title = title; Width = width; Height = height; MinWidth = 460; MinHeight = 320;
        Height = Math.Min(height,Math.Max(MinHeight,SystemParameters.WorkArea.Height-50));
        Width = Math.Min(width,Math.Max(MinWidth,SystemParameters.WorkArea.Width-50));
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        var root = new DockPanel { Margin = new Thickness(12) };
        var footer = new StackPanel { Margin = new Thickness(0,8,0,0) };
        DockPanel.SetDock(footer,Dock.Bottom); root.Children.Add(footer);
        footer.Children.Add(Error);
        Buttons.Children.Add(Cancel); Buttons.Children.Add(Accept); footer.Children.Add(Buttons);
        root.Children.Add(new ScrollViewer { Content = Fields, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = root;
    }
    protected void Commit(Action action)
    {
        try { action(); DialogResult = true; }
        catch (Exception ex) when (MainWindow.IsUserError(ex)) { Error.Text = ex.Message; }
    }
    protected TextBlock Message(string text)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,8,10) };
        Fields.Children.Add(block); return block;
    }
    protected TextBox TextField(string label,string value)
    {
        Fields.Children.Add(new TextBlock { Text = label });
        var box = new TextBox { Text = value }; Fields.Children.Add(box); return box;
    }
    protected ComboBox Choice(string label,object[] items,int selected = 0)
    {
        Fields.Children.Add(new TextBlock { Text = label });
        var box = new ComboBox { ItemsSource = items, SelectedIndex = items.Length > 0 ? selected : -1,
            Margin = new Thickness(0,3,8,9), MinHeight = 25 };
        Fields.Children.Add(box); return box;
    }
    protected (CheckBox Check,TextBox Box) OptionalText(string label,string value = "")
    {
        var row = new DockPanel { Margin = new Thickness(0,3,8,3) };
        var check = new CheckBox { Content = label, Width = 230, VerticalAlignment = VerticalAlignment.Center };
        var box = new TextBox { Text = value, IsEnabled = false, Margin = new Thickness(0) };
        check.Checked += (_,_) => box.IsEnabled = true; check.Unchecked += (_,_) => box.IsEnabled = false;
        row.Children.Add(check); row.Children.Add(box); Fields.Children.Add(row); return (check,box);
    }
    protected void Heading(string text) => Fields.Children.Add(new TextBlock
        { Text = text, FontWeight = FontWeights.Bold, Margin = new Thickness(0,12,0,6) });
}
