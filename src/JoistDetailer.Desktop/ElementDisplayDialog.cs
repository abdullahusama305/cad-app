using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed class ElementDisplayDialog : OperationDialog
{
    public ElementDisplayDialog(ProjectSnapshot project,Guid id,Action<ImmutableArray<string>> commit):base("Display Management",470,440)
    {
        Message(DrawingVisibility.Label(project,id));Message("Checked levels will be displayed. This changes drawing visibility only; quantities and attachments are retained.");
        var applicable=DrawingVisibility.ApplicablePlans(project,id);if(applicable.IsEmpty)throw new ArgumentException("Create a plan/level before managing its element display.");
        var checks=applicable.Select(plan=>new CheckBox {Content=plan,IsChecked=DrawingVisibility.Visible(project,id,plan),Margin=new Thickness(6,4,6,4)}).ToArray();
        foreach(var check in checks)Fields.Children.Add(check);
        if(!project.ReferenceSystems.Any(r=>r.Axes.Any(a=>a.Id==id)))Message("This object belongs to one plan. Copy the plan or object to create geometry on another level.");
        var all=new Button {Content="All",MinWidth=75};all.Click+=(_,_)=>{foreach(var check in checks)check.IsChecked=true;};Buttons.Children.Insert(0,all);
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>commit(checks.Where(c=>c.IsChecked!=true).Select(c=>(string)c.Content).ToImmutableArray()));
    }
}
