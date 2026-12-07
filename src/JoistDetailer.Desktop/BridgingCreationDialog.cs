using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed class BridgingCreationDialog : OperationDialog
{
    public DrawingAnnotation? Result {get;private set;}
    public BridgingCreationDialog(ProjectSnapshot project,DrawingAnnotation row,bool editing=false,bool? linkJoists=null):base(editing?"Bridging Properties":"Bridging Creation",300,490)
    {
        MinWidth=280;Width=300;MinHeight=360;FontSize=11;
        var style=row.BridgingStyle ?? new BridgingDrawingStyle {TypeCode="",ShowLabel=row.Kind!=AnnotationKind.CrossBridging};
        var general=Group("General");var division=new ComboBox {IsEditable=true,ItemsSource=project.Supports.Select(s=>s.DivisionId).Concat(project.Annotations.Where(a=>a.IsBridging).Select(a=>a.Division)).Append("01").Distinct().ToArray(),Text=row.Division};Row(general,"Division:",division);
        var categories=new[]{AnnotationKind.HorizontalBridging,AnnotationKind.UpliftBridging,AnnotationKind.CrossBridging,AnnotationKind.HorizontalBridging};var category=new ComboBox();
        foreach(var name in new[]{"Horizontal","Uplift","X","H"})category.Items.Add(new ComboBoxItem {Content=name});
        category.SelectedIndex=style.SymbolPattern==BridgingSymbolPattern.H?3:Array.IndexOf(categories,row.Kind);Row(general,"Category:",category);
        var typeGroup=Group("Type");var typeRow=new DockPanel();var browse=new Button {Content="…",Width=25,Padding=new Thickness(1),Margin=new Thickness(4,0,0,0)};DockPanel.SetDock(browse,Dock.Right);typeRow.Children.Add(browse);
        var type=new ComboBox {ItemsSource=BridgingTypes.All.Select(t=>t.Code),SelectedItem=style.TypeCode};typeRow.Children.Add(type);Row(typeGroup,"Type:",typeRow);
        var subtype=new ComboBox();Row(typeGroup,"Subtype:",subtype);
        var materialGroup=Group("Material");var materialRow=new DockPanel();var materialButton=new Button {Content="…",Width=25,Padding=new Thickness(1),Margin=new Thickness(4,0,0,0)};DockPanel.SetDock(materialButton,Dock.Right);materialRow.Children.Add(materialButton);
        BridgingMaterialDefinition? selectedMaterial=null;
        var material=new ComboBox {IsEditable=true,ItemsSource=BridgingMaterials.For(project).Materials.Select(m=>m.Description).Concat(BridgingTypes.Materials).Concat(project.Annotations.Where(a=>a.IsBridging).Select(a=>a.Material)).Where(m=>m.Length>0).Distinct().ToArray(),Text=row.Material};materialRow.Children.Add(material);Row(materialGroup,"Material:",materialRow,62);
        var verticalChoice=style.VerticalOrientation;var orientation=Group("Orientation");var icons=new StackPanel {Orientation=Orientation.Horizontal};
        var cornerButtons=new List<ToggleButton>();
        var symbolPreview=new Canvas {Width=190,Height=54,Background=Brushes.Black,Margin=new Thickness(2,3,2,2)};
        var symbolHint=new TextBlock {TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,1,0,3),Foreground=Brushes.DimGray};
        var orientationNames=new[]{"Top line; diagonal from first/top to last/bottom","Top line; diagonal from first/bottom to last/top","Bottom line; diagonal from first/bottom to last/top","Bottom line; diagonal from first/top to last/bottom"};
        for(var i=0;i<4;i++)
        {
            var top=i<2;var falling=i is 0 or 3;var glyph=new Canvas {Width=22,Height=22};
            glyph.Children.Add(new System.Windows.Shapes.Path {Data=System.Windows.Media.Geometry.Parse("M3,2 L3,20 M19,2 L19,20"),Stroke=Brushes.IndianRed,StrokeThickness=1});
            glyph.Children.Add(new System.Windows.Shapes.Path {Data=System.Windows.Media.Geometry.Parse($"M3,{(top?2:20)} L19,{(top?2:20)} M3,{(falling?2:20)} L19,{(falling?20:2)}"),Stroke=Brushes.SeaGreen,StrokeThickness=1});
            var index=i;var button=new ToggleButton {Content=glyph,Padding=new Thickness(1),Margin=new Thickness(2),ToolTip=orientationNames[i]+". Schematic, not a designed connection."};
            cornerButtons.Add(button);icons.Children.Add(button);
            button.Click+=(_,_)=>{verticalChoice=(BridgingVerticalOrientation)(index+1);subtype.SelectedIndex=1;RefreshSymbol();};
        }
        Row(orientation,"V Bridging:",icons,75);
        orientation.Children.Add(symbolPreview);orientation.Children.Add(symbolHint);
        var options=new StackPanel();var advanced=new Expander {Header="Drawing and links",Content=options,Margin=new Thickness(0,4,0,0)};Fields.Children.Add(advanced);
        var tag=new TextBox {Text=row.Text};Row(options,"Tag:",tag);var quantity=new TextBox {Text=row.Quantity.ToString(CultureInfo.InvariantCulture)};Row(options,"Quantity:",quantity);
        var height=new TextBox {Text=style.TextHeight.ToArchitecturalExact()};Row(options,"Text height:",height);var symbol=new TextBox {Text=style.SymbolHalfHeight.ToArchitecturalExact()};Row(options,"Symbol half-height:",symbol);
        var show=new CheckBox {Content="Show tag",IsChecked=style.ShowLabel,Margin=new Thickness(0,4,0,4)};options.Children.Add(show);
        var link=new CheckBox {Content="Link intervening joists",IsChecked=linkJoists ?? row.IsLinkedBridging,Margin=new Thickness(0,4,0,4),ToolTip="Both row ends must be exactly on parallel joists. Linked row stations follow member changes."};options.Children.Add(link);
        var affect=new CheckBox {Content="Include linked attachments in piece marking",IsChecked=style.AffectsPieceMarks,Margin=new Thickness(0,4,0,4),ToolTip="Station, side, bay, category, plane, type, material and quantity distinguish pieces. Tags and display settings do not."};options.Children.Add(affect);
        void LinkChanged(){affect.IsEnabled=link.IsChecked==true;if(!affect.IsEnabled)affect.IsChecked=false;}
        link.Checked+=(_,_)=>LinkChanged();link.Unchecked+=(_,_)=>LinkChanged();LinkChanged();
        options.Children.Add(new TextBlock {Text="Material and row positions are entered; no structural size or row count is selected.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,5)});
        options.Children.Add(new TextBlock {Text="V symbols follow the first-to-last endpoint direction. Linked rows follow the first-to-last joist listed in Linked stations. Top/bottom refer to the schematic chord lines; actual chord elevations and connections are not calculated.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,5)});
        var updating=false;
        void RefreshSymbol()
        {
            var cross=category.SelectedIndex==2;var h=category.SelectedIndex==3;
            for(var i=0;i<cornerButtons.Count;i++){cornerButtons[i].IsEnabled=cross;cornerButtons[i].IsChecked=cross && verticalChoice==(BridgingVerticalOrientation)(i+1);}
            var sample=row with {Kind=categories[Math.Clamp(category.SelectedIndex,0,3)],Start=new(new(0),new(0)),End=new(new(80),new(0)),Members=[],BridgingStations=[],BridgingPlane=h?BridgingPlane.Both:row.BridgingPlane,
                BridgingStyle=style with {SymbolPattern=h?BridgingSymbolPattern.H:BridgingSymbolPattern.Standard,VerticalOrientation=cross?verticalChoice:BridgingVerticalOrientation.Regular,ShowLabel=false,SymbolHalfHeight=new(10)}};
            symbolPreview.Children.Clear();
            foreach(var line in sample.Geometry(project).Lines)symbolPreview.Children.Add(new System.Windows.Shapes.Line {X1=15+(double)line.Start.X.Inches*2,Y1=27-(double)line.Start.Y.Inches*2,X2=15+(double)line.End.X.Inches*2,Y2=27-(double)line.End.Y.Inches*2,Stroke=Brushes.LimeGreen,StrokeThickness=1});
            symbolHint.Text=h?"H drafting symbol — explicit end legs and center bar.":cross && verticalChoice!=BridgingVerticalOrientation.Regular?"First → last; "+orientationNames[(int)verticalChoice-1]+".":"Schematic preview; entered material and quantity retained.";
        }
        void UpdateCategory(bool changed)
        {
            updating=true;var kind=categories[Math.Clamp(category.SelectedIndex,0,3)];var cross=kind==AnnotationKind.CrossBridging;var h=category.SelectedIndex==3;
            typeRow.IsEnabled=cross;subtype.IsEnabled=!h && kind!=AnnotationKind.UpliftBridging;symbol.IsEnabled=cross || h;
            subtype.ItemsSource=h?new[]{"Top/Bottom"}:cross?new[]{"Regular","V corner"}:kind==AnnotationKind.UpliftBridging?new[]{"Bottom"}:new[]{"Top/Bottom","Top","Bottom"};
            subtype.SelectedIndex=h?0:cross?(verticalChoice==BridgingVerticalOrientation.Regular?0:1):kind==AnnotationKind.HorizontalBridging?(row.BridgingPlane==BridgingPlane.Top?1:row.BridgingPlane==BridgingPlane.Bottom?2:0):0;
            updating=false;RefreshSymbol();
            if(changed)show.IsChecked=!cross;
        }
        subtype.SelectionChanged+=(_,_)=>{if(updating || category.SelectedIndex!=2)return;verticalChoice=subtype.SelectedIndex==0?BridgingVerticalOrientation.Regular:verticalChoice==BridgingVerticalOrientation.Regular?BridgingVerticalOrientation.TopFalling:verticalChoice;RefreshSymbol();};
        category.SelectionChanged+=(_,_)=>UpdateCategory(true);UpdateCategory(false);
        browse.Click+=(_,_)=>{var dialog=new BridgingTypeDialog(type.SelectedItem as string){Owner=this};if(dialog.ShowDialog()==true)type.SelectedItem=dialog.Result;};
        material.SelectionChanged+=(_,_)=>{if(material.SelectedItem is string description)selectedMaterial=BridgingMaterials.For(project).Materials.FirstOrDefault(m=>m.Description==description);};
        materialButton.Click+=(_,_)=>{var dialog=new BridgingMaterialPickerDialog(project){Owner=this};if(dialog.ShowDialog()==true){material.Text=dialog.Result!.Description;selectedMaterial=dialog.Result;}};
        advanced.Expanded+=(_,_)=>Height=Math.Min(790,SystemParameters.WorkArea.Height-50);advanced.Collapsed+=(_,_)=>Height=Math.Min(490,SystemParameters.WorkArea.Height-50);
        Buttons.Children.Clear();Accept.Content="OK";Buttons.Children.Add(Accept);Buttons.Children.Add(Cancel);
        Accept.Click+=(_,_)=>Commit(()=>{
            var kind=categories[category.SelectedIndex];var points=BridgingDrawing.DirectedPoints(project,row);
            var candidate=row with {Kind=kind,Material=material.Text.Trim(),Division=division.Text.Trim(),Text=tag.Text.Trim(),Quantity=int.Parse(quantity.Text,CultureInfo.InvariantCulture),
                BridgingPlane=category.SelectedIndex==3?BridgingPlane.Both:kind==AnnotationKind.CrossBridging?BridgingPlane.Unspecified:kind==AnnotationKind.UpliftBridging?BridgingPlane.Bottom:subtype.SelectedIndex switch{1=>BridgingPlane.Top,2=>BridgingPlane.Bottom,_=>BridgingPlane.Both},
                BridgingStyle=style with {SymbolPattern=category.SelectedIndex==3?BridgingSymbolPattern.H:BridgingSymbolPattern.Standard,VerticalOrientation=kind==AnnotationKind.CrossBridging?verticalChoice:BridgingVerticalOrientation.Regular,AffectsPieceMarks=affect.IsChecked==true,TypeCode=kind==AnnotationKind.CrossBridging?type.SelectedItem as string ?? "":"",TextHeight=Length.Parse(height.Text),SymbolHalfHeight=Length.Parse(symbol.Text),ShowLabel=show.IsChecked==true}};
            if(selectedMaterial is {} chosen && chosen.Description==candidate.Material)candidate=BridgingMaterials.Apply(candidate,chosen);
            else if(candidate.Material!=row.Material && candidate.BridgingDetail is {} detail)candidate=candidate with {BridgingDetail=detail with {MaterialLibraryMark="",MaterialLibrarySection=""}};
            if(link.IsChecked!=true)candidate=candidate with {Members=[],BridgingStations=[],Start=points[0],End=points[^1]};
            else if(!candidate.IsLinkedBridging)candidate=BridgingDrawing.Link(project,candidate);
            var old=project.Annotations.FirstOrDefault(a=>a.Id==candidate.Id);(project with {Annotations=old is null?project.Annotations.Add(candidate):project.Annotations.Replace(old,candidate)}).Validate();Result=candidate;
        });
    }
    private StackPanel Group(string name){var content=new StackPanel();Fields.Children.Add(new GroupBox {Header=name,Content=content,Padding=new Thickness(6,3,6,4),Margin=new Thickness(0,2,0,3)});return content;}
    private static void Row(Panel parent,string label,FrameworkElement content,double labelWidth=112)
    {var row=new DockPanel {Margin=new Thickness(0,2,0,2)};row.Children.Add(new TextBlock {Text=label,Width=labelWidth,VerticalAlignment=VerticalAlignment.Center});content.MinHeight=20;row.Children.Add(content);parent.Children.Add(row);}
}
public sealed class BridgingTypeDialog : OperationDialog
{
    public string? Result {get;private set;}
    public BridgingTypeDialog(string? selected):base("Select Bridging Type",660,370)
    {
        var grid=new DataGrid {ItemsSource=BridgingTypes.All,SelectedItem=BridgingTypes.All.FirstOrDefault(t=>t.Code==selected),Height=250,AutoGenerateColumns=false,RowHeight=16,ColumnHeaderHeight=20,FontSize=11};
        foreach(var (header,path,width) in new[]{("Code","Code",48d),("Description","Description",200d),("Model","Model",48d),("Attachment type","Attachment",260d)})grid.Columns.Add(new DataGridTextColumn {Header=header,Binding=new Binding(path),Width=width});Fields.Children.Add(grid);
        Fields.Children.Add(new CheckBox {Content="Display all types",IsEnabled=false,ToolTip="Only the nine recorded X types are available.",Margin=new Thickness(0,8,0,0)});
        Buttons.Children.Clear();Buttons.Children.Add(Accept);Buttons.Children.Add(Cancel);
        Accept.Content="Select";Accept.IsEnabled=grid.SelectedItem is BridgingType;grid.SelectionChanged+=(_,_)=>Accept.IsEnabled=grid.SelectedItem is BridgingType;
        void Select(){if(grid.SelectedItem is BridgingType value){Result=value.Code;DialogResult=true;}}
        Accept.Click+=(_,_)=>Select();grid.MouseDoubleClick+=(_,_)=>Select();
    }
}
public sealed class BridgingMaterialDialog : OperationDialog
{
    public string Result {get;private set;}="";
    public BridgingMaterialDialog(string initial):base("Bridging material",470,330)
    {var material=TextField("Material / stock description",initial);Message("Enter the specified material. This field does not check connection or member capacity.");Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{ArgumentException.ThrowIfNullOrWhiteSpace(material.Text);if(material.Text.Length>250)throw new ArgumentException("Use at most 250 characters.");Result=material.Text.Trim();});}
}
