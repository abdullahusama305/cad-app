using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class BridgingMaterialLibraryDialog:OperationDialog
{
    public BridgingMaterialLibrary? Result {get;private set;}
    public BridgingMaterialLibraryDialog(ProjectSnapshot p):base("Bridging Material Library",1000,650)
    {
        var draft=BridgingMaterialLibraryDraft.From(p);
        Message("Project material marks, descriptions, stock length and extra percentage. Changes apply to future selections; existing bridging rows retain their entered values.");
        var columns=new Grid();columns.ColumnDefinitions.Add(new(){Width=new GridLength(260)});columns.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});Fields.Children.Add(columns);
        var plant=new StackPanel{Margin=new Thickness(0,0,12,0)};columns.Children.Add(plant);plant.Children.Add(new TextBlock{Text="Plant Material",FontWeight=FontWeights.Bold});
        var filter=new TextBox{Margin=new Thickness(0,5,0,5),ToolTip="Filter observed materials and bundled AISC angles"};plant.Children.Add(filter);
        var available=new ListBox{ItemsSource=BridgingMaterials.PlantMaterials,Height=330,SelectionMode=SelectionMode.Extended};plant.Children.Add(available);
        filter.TextChanged+=(_,_)=>available.ItemsSource=BridgingMaterials.PlantMaterials.Where(m=>m.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)).ToArray();
        var project=new StackPanel();Grid.SetColumn(project,1);columns.Children.Add(project);project.Children.Add(new TextBlock{Text="Material List",FontWeight=FontWeights.Bold});
        var grid=new DataGrid{ItemsSource=draft.Materials,AutoGenerateColumns=false,CanUserAddRows=false,CanUserDeleteRows=false,Height=365,SelectionMode=DataGridSelectionMode.Extended,Margin=new Thickness(0,5,0,0)};
        foreach(var (title,path,width) in new[]{("Mark","Mark",65d),("Material","Material",130d),("Description","Description",170d),("Length","StockLength",100d),("Extra (%)","ExtraPercent",65d)})grid.Columns.Add(new DataGridTextColumn{Header=title,Binding=new Binding(path){UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged},Width=width});project.Children.Add(grid);
        var actions=new WrapPanel{Margin=new Thickness(0,8,0,0)};Fields.Children.Add(actions);
        void Button(string title,Action action){var b=new Button{Content=title,MinWidth=90,Margin=new Thickness(0,0,6,4)};actions.Children.Add(b);b.Click+=(_,_)=>{try{grid.CommitEdit();grid.CommitEdit(DataGridEditingUnit.Row,true);action();}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};}
        void Add(IEnumerable<string> values){foreach(var value in values.ToArray())if(!draft.Materials.Any(m=>m.Material==value))draft.Add(value);}
        Button("Add →",()=>Add(available.SelectedItems.Cast<string>()));Button("← Remove",()=>{foreach(var row in grid.SelectedItems.Cast<BridgingMaterialDraft>().ToArray())draft.Materials.Remove(row);});
        Button("Add All",()=>Add(available.Items.Cast<string>()));Button("Remove All",()=>draft.Materials.Clear());Button("Custom material",()=>{grid.SelectedItem=draft.Add("Custom angle");grid.ScrollIntoView(grid.SelectedItem);});
        Message("Available choices include the five recorded H2–H6 materials and bundled published AISC angles. This is not a complete US/Canada plant inventory. New entries start at the observed 25 ft stock length and 4% extra; edit them for your project. No capacity or automatic material selection is calculated.");
        RegisterName("BridgingMaterialGrid",grid);Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{grid.CommitEdit();grid.CommitEdit(DataGridEditingUnit.Row,true);Result=draft.ToLibrary();});
    }
}
public sealed class BridgingMaterialPickerDialog:OperationDialog
{
    public BridgingMaterialDefinition? Result {get;private set;}
    public BridgingMaterialPickerDialog(ProjectSnapshot p):base("Select Bridging Material",710,400)
    {
        var grid=new DataGrid{ItemsSource=BridgingMaterials.For(p).Materials,AutoGenerateColumns=false,IsReadOnly=true,Height=240,SelectionMode=DataGridSelectionMode.Single};
        foreach(var (title,path,width) in new[]{("Mark","Mark",65d),("Material","Material",140d),("Description","Description",200d),("Stock inches","StockLength.Inches",100d),("Extra (%)","ExtraPercent",80d)})grid.Columns.Add(new DataGridTextColumn{Header=title,Binding=new Binding(path),Width=width});Fields.Children.Add(grid);
        Message("Selection copies this material's recorded stock length and extra percentage to the row. Edit the reusable list through Libraries → Bridging Material Library.");
        Accept.Content="Select";Accept.IsEnabled=false;grid.SelectionChanged+=(_,_)=>Accept.IsEnabled=grid.SelectedItem is BridgingMaterialDefinition;
        void Select(){if(grid.SelectedItem is BridgingMaterialDefinition material){Result=material;DialogResult=true;}}
        Accept.Click+=(_,_)=>Select();grid.MouseDoubleClick+=(_,_)=>Select();
    }
}
