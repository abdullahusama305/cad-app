using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public sealed class DrawingTextDialog : OperationDialog
{
    public DrawingAnnotation? Result {get;private set;}
    public DrawingTextDialog(ProjectSnapshot project,DrawingAnnotation item) : base("Text Editor",510,445)
    {
        var style=item.TextStyle ?? new DrawingTextStyle();
        var text=new TextBox {Text=item.Text,AcceptsReturn=true,AcceptsTab=true,Height=65,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Fields.Children.Add(new GroupBox {Header="Text",Content=text});
        var styleGrid=new Grid();styleGrid.ColumnDefinitions.Add(new());styleGrid.ColumnDefinitions.Add(new(){Width=new GridLength(100)});
        var values=new StackPanel();styleGrid.Children.Add(values);
        var font=new ComboBox {ItemsSource=DrawingTextStyle.Fonts,SelectedItem=style.Font,MinHeight=24};
        var height=new TextBox {Text=style.Height.ToArchitecturalExact()};
        Row(values,"Font",font);Row(values,"Height",height);
        var toggles=new StackPanel {Margin=new Thickness(12,0,0,0)};Grid.SetColumn(toggles,1);styleGrid.Children.Add(toggles);
        var italic=new CheckBox {Content="Italic",IsChecked=style.Italic,Margin=new Thickness(0,1,0,5)};
        var bold=new CheckBox {Content="Bold",IsChecked=style.Bold,Margin=new Thickness(0,1,0,5)};
        var underline=new CheckBox {Content="Underline",IsChecked=style.Underline};
        toggles.Children.Add(italic);toggles.Children.Add(bold);toggles.Children.Add(underline);
        Fields.Children.Add(new GroupBox {Header="Style",Content=styleGrid});
        var justification=new StackPanel();
        var align=new ComboBox {ItemsSource=Enum.GetValues<TextJustification>().Select(j=>new {Value=j,Name=System.Text.RegularExpressions.Regex.Replace(j.ToString(),"([a-z])([A-Z])","$1 $2")}),DisplayMemberPath="Name",SelectedValuePath="Value",SelectedValue=style.Justification,MinHeight=24};
        var rotation=new TextBox {Text=item.TextRotationDegrees.ToString("0.0000",CultureInfo.InvariantCulture)};
        Row(justification,"Justify",align);Row(justification,"Rotation",rotation);Fields.Children.Add(new GroupBox {Header="Justification",Content=justification});
        var properties=new StackPanel();var layer=new ComboBox {ItemsSource=project.Settings.Layers.Select(l=>l.Name),SelectedItem=style.Layer,MinHeight=24};
        Row(properties,"Layer",layer);Fields.Children.Add(new GroupBox {Header="Properties",Content=properties});
        Buttons.Children.Clear();Accept.Content="OK";Buttons.Children.Add(Accept);Buttons.Children.Add(Cancel);
        Accept.Click+=(_,_)=>Commit(()=>{
            var result=item with {Text=text.Text.Replace("\r\n","\n").Replace('\r','\n'),TextRotationDegrees=decimal.Parse(rotation.Text,CultureInfo.InvariantCulture),
                TextStyle=new() {Font=(string)font.SelectedItem,Height=Length.Parse(height.Text),Bold=bold.IsChecked==true,Italic=italic.IsChecked==true,Underline=underline.IsChecked==true,Justification=(TextJustification)align.SelectedValue,Layer=(string)layer.SelectedItem}};
            var original=project.Annotations.FirstOrDefault(a=>a.Id==item.Id);
            (project with {Annotations=original is null?project.Annotations.Add(result):project.Annotations.Replace(original,result)}).Validate();Result=result;
        });
        Loaded+=(_,_)=>{text.Focus();text.SelectAll();};
    }
    private static void Row(Panel panel,string label,FrameworkElement field)
    {var row=new DockPanel {Margin=new Thickness(0,1,0,2)};row.Children.Add(new TextBlock {Text=label,Width=72,VerticalAlignment=VerticalAlignment.Center});row.Children.Add(field);panel.Children.Add(row);}
}

public sealed class DesignationBarDialog : OperationDialog
{
    public DesignationBarDialog(JoistDetailer.Workspace.ProjectWorkspace workspace,DrawingAnnotation item,Action changed):base("Depth or Designation",500,460)
    {
        Title=item.UsePieceMarkBars?"Joists mark":"Depth or Designation";
        Message("Labels follow the linked members. Adjacent matching labels share a bar; unknown depths stay separate. Drag a run's label grip to move only that run; the chain-origin grip moves all runs.");
        var mode=Choice("Labels",["Quantity and designation","Quantity and numeric depth","Piece marks"],item.UseDesignationBars?(item.UsePieceMarkBars?2:item.UseNumericDepth?1:0):2);
        var x=TextField("Bar location X",item.Start.X.ToArchitecturalExact());var y=TextField("Bar location Y",item.Start.Y.ToArchitecturalExact());
        var height=TextField("Text height",(item.TextStyle?.Height ?? new Length(12)).ToArchitecturalExact());
        var reset=new System.Windows.Controls.CheckBox {Content="Reset individual bar positions",Margin=new Thickness(0,5,0,5)};Fields.Children.Add(reset);
        Message(string.Join("\n",item.Geometry(workspace.Project).Labels.Select(l=>l.Text)));
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{workspace.ReplaceAnnotation(item with {Start=new(Length.Parse(x.Text),Length.Parse(y.Text)),UseDesignationBars=true,UsePieceMarkBars=mode.SelectedIndex==2,UseNumericDepth=mode.SelectedIndex==1,TextStyle=(item.TextStyle??new()) with {Height=Length.Parse(height.Text)},GroupBarOffsets=reset.IsChecked==true?[]:item.GroupBarOffsets});changed();});
    }
}
