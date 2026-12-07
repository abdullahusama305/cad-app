using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void OpenCommandSearch(object sender,RoutedEventArgs e)
    {
        var targets=new Dictionary<string,MenuItem>();var commands=new List<SearchableCommand>();
        static string Label(MenuItem item)=>(item.Header?.ToString()??"").Replace("_","").Trim();
        void Read(ItemCollection items,string path,bool enabled)
        {
            foreach(var item in items.OfType<MenuItem>())
            {
                var title=Label(item);var available=enabled && item.IsEnabled;
                if(item.Items.Count>0){Read(item.Items,path.Length==0?title:path+" → "+title,available);continue;}
                if(title=="Find command…")continue;
                var id=commands.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);targets.Add(id,item);
                var aliases=title switch
                {
                    "Copy Joist…"=>"duplicate repeat offset joists multiple",
                    "Move selected members…"=>"translate position move joist beam column",
                    "Item Offset…"=>"repeat spacing copies beam joist",
                    "Properties of selected item…"=>"edit joist beam column wall girder properties",
                    "Selected elements…"=>"bulk batch change designation spacing properties",
                    "Re-mark joists…"=>"piece marking renumber joist",
                    "Editable Joist List…"=>"bom bill material joists table",
                    "Zoom extents"=>"fit drawing zoom all",
                    _=>""
                };
                commands.Add(new(id,title,path,item.InputGestureText,aliases,available));
            }
        }
        Read(MainMenu.Items,"",true);
        var dialog=new CommandSearchDialog(commands){Owner=this};
        if(dialog.ShowDialog()!=true || dialog.Result is not {} selected || !targets.TryGetValue(selected.Id,out var target) || !target.IsEnabled)return;
        // Invoke the actual registered menu item so command tags, validation, and Undo match menu use.
        if(target.IsCheckable)target.IsChecked=!target.IsChecked;
        target.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,target));
    }
}

public sealed class CommandSearchDialog : Window
{
    public SearchableCommand? Result {get;private set;}
    public CommandSearchDialog(IReadOnlyList<SearchableCommand> commands)
    {
        Title="Find command";Width=640;Height=460;MinWidth=420;MinHeight=300;ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var root=new DockPanel{Margin=new Thickness(12)};Content=root;
        var search=new TextBox{Name="CommandQuery",FontSize=15,Padding=new Thickness(6),Margin=new Thickness(0,0,0,8),ToolTip="Type a command, for example Copy Joist or Bridging"};
        DockPanel.SetDock(search,Dock.Top);root.Children.Add(search);
        var footer=new DockPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var run=new Button{Content="Run",IsDefault=true,MinWidth=80};DockPanel.SetDock(run,Dock.Right);footer.Children.Add(run);
        var cancel=new Button{Content="Cancel",IsCancel=true,MinWidth=75,Margin=new Thickness(6,0,0,0)};DockPanel.SetDock(cancel,Dock.Right);footer.Children.Add(cancel);
        var hint=new TextBlock{Text="↑ ↓ choose · Enter run · Esc cancel",VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.DimGray};footer.Children.Add(hint);
        var list=new ListBox{Name="CommandResults",HorizontalContentAlignment=HorizontalAlignment.Stretch};
        var template=new DataTemplate();var panel=new FrameworkElementFactory(typeof(StackPanel));panel.SetValue(FrameworkElement.MarginProperty,new Thickness(5,3,5,3));
        var title=new FrameworkElementFactory(typeof(TextBlock));title.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding(nameof(SearchableCommand.Title)));panel.AppendChild(title);
        var path=new FrameworkElementFactory(typeof(TextBlock));path.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding(nameof(SearchableCommand.Path)));path.SetValue(TextBlock.ForegroundProperty,Brushes.DimGray);path.SetValue(TextBlock.FontSizeProperty,11.0);panel.AppendChild(path);
        template.VisualTree=panel;list.ItemTemplate=template;
        var style=new Style(typeof(ListBoxItem));style.Setters.Add(new Setter(IsEnabledProperty,new System.Windows.Data.Binding(nameof(SearchableCommand.Enabled))));list.ItemContainerStyle=style;root.Children.Add(list);
        void Search(){list.ItemsSource=CommandSearch.Find(commands,search.Text,300);list.SelectedItem=list.Items.Cast<SearchableCommand>().FirstOrDefault(c=>c.Enabled);run.IsEnabled=list.SelectedItem is SearchableCommand{Enabled:true};hint.Text=list.Items.Count==0?"No matching commands":"↑ ↓ choose · Enter run · Esc cancel";}
        void Execute(){if(list.SelectedItem is not SearchableCommand{Enabled:true} command)return;Result=command;DialogResult=true;}
        search.TextChanged+=(_,_)=>Search();list.SelectionChanged+=(_,_)=>run.IsEnabled=list.SelectedItem is SearchableCommand{Enabled:true};
        search.PreviewKeyDown+=(_,e)=>{if(e.Key is not (Key.Down or Key.Up))return;var next=list.SelectedIndex+(e.Key==Key.Down?1:-1);while(next>=0 && next<list.Items.Count && !((SearchableCommand)list.Items[next]).Enabled)next+=e.Key==Key.Down?1:-1;if(next>=0 && next<list.Items.Count){list.SelectedIndex=next;list.ScrollIntoView(list.SelectedItem);}e.Handled=true;};
        run.Click+=(_,_)=>Execute();list.MouseDoubleClick+=(_,_)=>Execute();Search();Loaded+=(_,_)=>search.Focus();
    }
}
