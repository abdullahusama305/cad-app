using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class ProjectInformationDialog : Window
{
    public ProjectInformationDialog(ProjectInformationDraft draft,Action<ProjectInformationDraft> commit)
    {
        Title = "General Info"; Width = 735; SizeToContent = SizeToContent.Height; MaxHeight = 740;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false; DataContext = draft;
        var root = new StackPanel { Margin = new Thickness(10) };
        var project = TwoColumns(out var left,out var right);
        AddText(left,"Project Name:",nameof(draft.ProjectName)); AddText(left,"Location:",nameof(draft.Location));
        AddText(left,"Customer:",nameof(draft.Customer)); AddText(left,"Architect:",nameof(draft.Architect));
        AddText(left,"Engineer:",nameof(draft.Engineer)); AddText(left,"Project No.:",nameof(draft.ProjectNumber));
        AddText(right,"Detailing Office:",nameof(draft.DetailingOffice)); AddText(right,"Detailer:",nameof(draft.Detailer));
        AddText(right,"Checker:",nameof(draft.Checker));
        AddText(right,"Office Address:",nameof(draft.OfficeAddress));
        AddRow(right,"Project Starting Date:",new TextBlock {Text=draft.StartingDate?.ToString("yyyy-MM-dd")??"Unknown",VerticalAlignment=VerticalAlignment.Center,ToolTip="Recorded automatically when the project is created. Imported dates are retained; missing legacy dates remain unknown."}); AddDate(right,"Checking Date:",nameof(draft.CheckingDate));
        AddDate(right,"Date Sent for Use:",nameof(draft.SentForUseDate)); AddDate(right,"Date Sent for Approval:",nameof(draft.SentForApprovalDate));
        root.Children.Add(new GroupBox { Header = "Project",Content = project });
        var lower = TwoColumns(out left,out right);
        var joists = new StackPanel();
        AddText(joists,"Fabrication Plant:",nameof(draft.FabricationPlant)); AddText(joists,"Grade:",nameof(draft.Grade));
        AddText(joists,"Paint:",nameof(draft.Paint));
        var accuracy=new ComboBox {ItemsSource=new[]{new AccuracyChoice(null,"Exact"),new AccuracyChoice(1,"1 inch"),new AccuracyChoice(2,"1/2 inch"),new AccuracyChoice(4,"1/4 inch"),new AccuracyChoice(8,"1/8 inch"),new AccuracyChoice(16,"1/16 inch"),new AccuracyChoice(32,"1/32 inch"),new AccuracyChoice(64,"1/64 inch")},DisplayMemberPath="Label",SelectedValuePath="Denominator"};
        accuracy.SetBinding(ComboBox.SelectedValueProperty,new Binding(nameof(draft.JoistLengthAccuracyDenominator)){Mode=BindingMode.TwoWay});AddRow(joists,"Length accuracy:",accuracy);
        joists.Children.Add(new TextBlock {Text="Display/list rounding to nearest increment; midpoint away from zero. Exact geometry stays saved.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray});
        var marks=new ComboBox {ItemsSource=Enum.GetValues<ProjectMarkDisplay>()};marks.SetBinding(ComboBox.SelectedItemProperty,new Binding(nameof(draft.MarkDisplay)){Mode=BindingMode.TwoWay});AddRow(joists,"Mark to display:",marks);
        var basis = new ComboBox { ItemsSource = Enum.GetValues<ProjectLoadBasis>(), Margin = new Thickness(0,2,0,6) };
        basis.SetBinding(ComboBox.SelectedItemProperty,new Binding(nameof(draft.LoadBasis)) { Mode = BindingMode.TwoWay });
        AddRow(joists,"Loading basis:",basis);
        AddRow(joists,"Detailing Method:",new TextBlock { Text = "U.S. · Imperial",VerticalAlignment = VerticalAlignment.Center });
        left.Children.Add(new GroupBox { Header = "Joists",Content = joists });
        var lists=new StackPanel();var units=new ComboBox {ItemsSource=Enum.GetValues<ProjectListUnits>()};units.SetBinding(ComboBox.SelectedItemProperty,new Binding(nameof(draft.ListUnits)){Mode=BindingMode.TwoWay});AddRow(lists,"Exported unit system:",units);
        void Check(string label,string property){var check=new CheckBox {Content=label,Margin=new Thickness(2,4,0,2)};check.SetBinding(CheckBox.IsCheckedProperty,new Binding(property){Mode=BindingMode.TwoWay});lists.Children.Add(check);}
        Check("List by Division",nameof(draft.ListByDivision));Check("Allow note library export",nameof(draft.IncludeListNotes));
        lists.Children.Add(new TextBlock {Text="Defaults for File → Export → Selected joist lists. Complete project audit workbooks retain all records.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray});
        right.Children.Add(new GroupBox {Header="Transfer of Lists",Content=lists});
        var cad = new StackPanel();
        AddText(cad,"Additional Title Boxes:",nameof(draft.AdditionalTitleBoxes));
        cad.Children.Add(new TextBlock {Text="0–100 extra TB pages in CAD software transfer. Edit each page's title and template in the transfer table.",TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DimGray});
        right.Children.Add(new GroupBox {Header="AutoCAD Transfer",Content=cad});
        root.Children.Add(lower);
        root.Children.Add(new TextBlock { Text = "Project inputs are recorded for drawings and schedules; they do not establish an engineered design.",
            TextWrapping = TextWrapping.Wrap,Foreground = Brushes.DimGray,Margin = new Thickness(5,6,5,8) });
        var error = new TextBlock { Foreground = Brushes.Firebrick,TextWrapping = TextWrapping.Wrap }; root.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal,HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new Button { Content = "OK",IsDefault = true,MinWidth = 75 };
        ok.Click += (_,_) => { try { if(HasErrors(root)) throw new ArgumentException("Correct the highlighted fields before saving."); commit(draft); DialogResult = true; } catch (Exception ex) when (MainWindow.IsUserError(ex)) { error.Text = ex.Message; } };
        buttons.Children.Add(ok); buttons.Children.Add(new Button { Content = "Cancel",IsCancel = true,MinWidth = 75 });
        root.Children.Remove(error);
        var layout=new DockPanel();var footer=new StackPanel {Margin=new Thickness(10)};DockPanel.SetDock(footer,Dock.Bottom);footer.Children.Add(error);footer.Children.Add(buttons);layout.Children.Add(footer);
        layout.Children.Add(new ScrollViewer {Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});Content=layout;
        MaxHeight=Math.Max(320,Math.Min(780,SystemParameters.WorkArea.Height-50));Width=Math.Min(800,Math.Max(460,SystemParameters.WorkArea.Width-50));
    }
    private sealed record AccuracyChoice(int? Denominator,string Label);
    private static bool HasErrors(DependencyObject parent)
    {
        if(Validation.GetHasError(parent)) return true;
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++) if(HasErrors(VisualTreeHelper.GetChild(parent,i))) return true;
        return false;
    }
    private static Grid TwoColumns(out StackPanel left,out StackPanel right)
    {
        var grid = new Grid(); grid.ColumnDefinitions.Add(new()); grid.ColumnDefinitions.Add(new() { Width = new GridLength(12) }); grid.ColumnDefinitions.Add(new());
        left = new(); right = new(); Grid.SetColumn(right,2); grid.Children.Add(left); grid.Children.Add(right); return grid;
    }
    private static void AddText(Panel panel,string label,string property)
    {
        var text = new TextBox(); text.SetBinding(TextBox.TextProperty,new Binding(property) { ValidatesOnExceptions=true, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        AddRow(panel,label,text);
    }
    private static void AddDate(Panel panel,string label,string property)
    {
        var picker = new DatePicker { Margin = new Thickness(0,2,0,6) };
        picker.SetBinding(DatePicker.SelectedDateProperty,new Binding(property) { Mode = BindingMode.TwoWay }); AddRow(panel,label,picker);
    }
    private static void AddRow(Panel panel,string label,FrameworkElement input)
    {
        var row = new Grid(); row.ColumnDefinitions.Add(new() { Width = new GridLength(135) }); row.ColumnDefinitions.Add(new());
        row.Children.Add(new TextBlock { Text = label,VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(input,1); row.Children.Add(input); panel.Children.Add(row);
    }
}
