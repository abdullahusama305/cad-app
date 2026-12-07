using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed class DrawingSelectionDialog:OperationDialog
{
    private sealed record Option(Guid? Id,string Name);
    public DrawingSelectionQuery? Query {get;private set;}
    public bool AddToSelection {get;private set;}
    public DrawingSelectionDialog(ProjectSnapshot p,string plan):base("Group Selection",740,730)
    {
        FontSize=11;
        var columns=new Grid();columns.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});columns.ColumnDefinitions.Add(new(){Width=new GridLength(1.3,GridUnitType.Star)});Fields.Children.Add(columns);
        StackPanel Panel(string title,int col){var stack=new StackPanel();var box=new GroupBox{Header=title,Content=stack,Margin=new Thickness(4),Padding=new Thickness(8)};Grid.SetColumn(box,col);columns.Children.Add(box);return stack;}
        var general=Panel("General",0);var member=Panel("Joist / Girder",1);
        TextBox Text(Panel parent,string title){var t=new TextBox();Row(parent,title,t);return t;}
        CheckBox Flag(Panel parent,string title){var c=new CheckBox{Content=title,Margin=new Thickness(0,5,0,3)};parent.Children.Add(c);return c;}
        ComboBox Pick(Panel parent,string title,object[] values){var c=new ComboBox{ItemsSource=values,SelectedIndex=0};Row(parent,title,c);return c;}
        var refs=new[]{new Option(null,"All")}.Concat(p.ReferenceSystems.Select(s=>new Option(s.Id,s.Name))).ToArray();var reference=Pick(general,"Reference System:",refs);reference.DisplayMemberPath="Name";
        var level=Text(general,"Level:");var division=Text(general,"Division:");
        var categories=Enum.GetValues<DrawingCategory>();var category=Pick(general,"Item Category:",categories.Select(DrawingSelection.CategoryLabel).Cast<object>().ToArray());
        var system=Text(general,"System Mark:");var missingSection=Flag(general,"Select items without section");var section=Text(general,"Section:");
        var missingErection=Flag(general,"Select items without erection mark");var erection=Text(general,"Erection Mark:");
        var missingDesignation=Flag(member,"Select items without designation");var designation=Text(member,"Designation:");
        var missingDesign=Flag(member,"Select items without design mark");var design=Text(member,"Design Mark:");
        var missingRise=Flag(member,"Select items without level diff.");var rise=Text(member,"Level Diff.:");
        var missingSmart=Flag(member,"Select items without smart sections");var left=Text(member,"Smart Section Left:");var right=Text(member,"Smart Section Right:");var notes=Text(member,"Notes:");
        var bearings=new[]{new Option(null,"All")}.Concat(p.Supports.Where(s=>s.PlanId==plan).Select(s=>new Option(s.Id,s.Name))).ToArray();var attached=Pick(member,"Attached to:",bearings);attached.DisplayMemberPath="Name";
        var missingType=Flag(member,"Select bridging without type");var bridgeType=Text(member,"Bridging type:");
        var material=Text(member,"Bridging material:");var paint=Text(member,"Bridging paint:");
        var add=Flag(Fields,"Add to current selection");var hidden=Flag(Fields,"Include hidden items");
        Message("Current plan: "+plan+". Blank filters match all. Text uses exact case-insensitive matching; * and ? are wildcards. Missing smart sections means either end is unassigned. Selection does not alter geometry.");
        var found=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4)};Fields.Children.Add(found);
        DrawingSelectionQuery Read()=>new(){Plan=plan,Category=categories[category.SelectedIndex],ReferenceSystem=((Option)reference.SelectedItem).Id,Level=Parse(level),Division=division.Text.Trim(),SystemMark=system.Text.Trim(),Section=section.Text.Trim(),ErectionMark=erection.Text.Trim(),Designation=designation.Text.Trim(),DesignMark=design.Text.Trim(),LeftSection=left.Text.Trim(),RightSection=right.Text.Trim(),Note=notes.Text.Trim(),BridgingType=bridgeType.Text.Trim(),Material=material.Text.Trim(),Paint=paint.Text.Trim(),AttachedTo=((Option)attached.SelectedItem).Id,LevelDifference=Parse(rise),MissingSection=missingSection.IsChecked==true,MissingErectionMark=missingErection.IsChecked==true,MissingDesignation=missingDesignation.IsChecked==true,MissingDesignMark=missingDesign.IsChecked==true,MissingLevelDifference=missingRise.IsChecked==true,MissingSmartSections=missingSmart.IsChecked==true,MissingBridgingType=missingType.IsChecked==true,IncludeHidden=hidden.IsChecked==true};
        var preview=new Button{Content="Preview matching items",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(preview);preview.Click+=(_,_)=>{try{var rows=DrawingSelection.Find(p,Read());found.Text=rows.Length+" matching items: "+string.Join(", ",rows.GroupBy(r=>r.Category).Select(g=>$"{g.Count()} {DrawingSelection.CategoryLabel(g.Key)}"));Error.Text="";}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{Query=Read();_=DrawingSelection.Find(p,Query);AddToSelection=add.IsChecked==true;});
    }
    private static Length? Parse(TextBox t)=>string.IsNullOrWhiteSpace(t.Text)?null:Length.Parse(t.Text);
    private static void Row(Panel p,string name,FrameworkElement input){var row=new DockPanel{Margin=new Thickness(0,3,0,3)};row.Children.Add(new TextBlock{Text=name,Width=120,VerticalAlignment=VerticalAlignment.Center});input.MinHeight=22;row.Children.Add(input);p.Children.Add(row);}
}
