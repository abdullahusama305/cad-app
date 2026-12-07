using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class BeamSlopeDialog : OperationDialog
{
    public BeamSlopeDialog(ProjectWorkspace workspace,IEnumerable<Guid> selection):base("Joist bearing elevations",740,590)
    {
        var ids=selection.ToArray();var source=workspace.Project;
        Message($"{ids.Length} selected joists. Interpolate each beam datum at the attached bearing station, add the entered vertical offset, then calculate right minus left rise. Offsets must describe the intended joist bearing datum. Seat sizes and connection design stay explicitly entered.");
        var mode=Choice("Slope source",["Follow beam elevations","Detach and retain numeric rise"]);
        var left=TextField("Left / start vertical offset from beam datum","0\"");var right=TextField("Right / end vertical offset from beam datum","0\"");
        var table=new DataGrid {Height=200,AutoGenerateColumns=false,IsReadOnly=true};
        foreach(var (label,path,width) in new[]{("Mark","Mark",75d),("Before rise","Before",115d),("Left elevation","Left",140d),("Right elevation","Right",140d),("After rise","After",115d)})table.Columns.Add(new DataGridTextColumn {Header=label,Binding=new Binding(path),Width=width});Fields.Children.Add(table);
        var button=new Button {Content="Preview elevations"};Fields.Children.Add(button);DetailingPreview? preview=null;Accept.IsEnabled=false;
        void Invalidate(){preview=null;Accept.IsEnabled=false;table.ItemsSource=null;Error.Text="";left.IsEnabled=right.IsEnabled=mode.SelectedIndex==0;}
        mode.SelectionChanged+=(_,_)=>Invalidate();left.TextChanged+=(_,_)=>Invalidate();right.TextChanged+=(_,_)=>Invalidate();
        button.Click+=(_,_)=>{
            try {
                if(!workspace.IsCurrent(source))throw new InvalidOperationException("The drawing changed. Reopen bearing elevations.");
                preview=workspace.PreviewBeamSlopeLinks(ids,mode.SelectedIndex==0?new(Length.Parse(left.Text),Length.Parse(right.Text)):null);
                table.ItemsSource=preview.Result.Joists.Where(j=>ids.Contains(j.Id)).Select(j=>{
                    var ends=j.BeamSlopeLink is null?((Length Left,Length Right)?)null:BeamSlopeLinks.Bearings(preview.Result,j);
                    return new {Mark=j.PieceMark,Before=source.Joists.Single(o=>o.Id==j.Id).Definition.SlopeGeometry?.Rise.ToArchitecturalExact()??"Unknown",Left=ends?.Left.ToArchitecturalExact()??"Detached",Right=ends?.Right.ToArchitecturalExact()??"Detached",After=j.Definition.SlopeGeometry?.Rise.ToArchitecturalExact()??"Unknown"};
                }).ToArray();Accept.IsEnabled=true;Error.Text="";
            }catch(Exception ex)when(MainWindow.IsUserError(ex)){Invalidate();Error.Text=ex.Message;}
        };
        Accept.Click+=(_,_)=>Commit(()=>workspace.ApplyDetailing(preview??throw new ArgumentException("Preview elevations first.")));
    }
}
