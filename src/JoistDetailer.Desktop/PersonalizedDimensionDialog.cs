using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed class PersonalizedDimensionDialog:OperationDialog
{
    public DrawingAnnotation? Result {get;private set;}
    public PersonalizedDimensionDialog(ProjectSnapshot p,DrawingAnnotation item):base("Personalised dimension",480,440)
    {
        var d=item.PersonalizedOffset??new("","",new(12),true);
        Message("Attached to: "+LinkedDimensions.Resolve(p,item.Plan,item.DimensionLineReferences.Single()).Name);
        var top=TextField("Top text:",d.TopText);var bottom=TextField("Bot text:",d.BottomText);var distance=TextField("Distance:",d.Distance.ToArchitecturalExact());
        Heading("Orientation");var panel=new StackPanel{Orientation=Orientation.Horizontal};var left=new RadioButton{Content="Left",GroupName="OffsetSide",IsChecked=!d.Right,Margin=new(12,4,35,8)};var right=new RadioButton{Content="Right",GroupName="OffsetSide",IsChecked=d.Right,Margin=new(12,4,0,8)};panel.Children.Add(left);panel.Children.Add(right);Fields.Children.Add(panel);
        Message("Distance is the entered separation between the two ticks. Right is clockwise from the linked line's stored start → end direction. Text is shown as entered. Drag the drawing grip to change the station.");
        RegisterName("PersonalizedTopText",top);RegisterName("PersonalizedBottomText",bottom);RegisterName("PersonalizedDistance",distance);
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{var next=item with {PersonalizedOffset=new(top.Text,bottom.Text,Length.Parse(distance.Text),right.IsChecked==true)};PersonalizedDimensions.Validate(p,next);Result=next;});
    }
}
