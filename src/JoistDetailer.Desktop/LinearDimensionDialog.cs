using System.Globalization;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class LinearDimensionDialog:OperationDialog
{
    public LinearDimensionDialog(ProjectWorkspace w,DrawingAnnotation item,Action changed):base("Continued dimension",460,450)
    {
        var source=w.Project;Message("This measurement follows its referenced elements. Blank text displays the measured distance.");
        var x=TextField("Dimension line X",item.Start.X.ToArchitecturalExact());var y=TextField("Dimension line Y",item.Start.Y.ToArchitecturalExact());var angle=TextField("Tracking angle",item.LinearDimensionAngleDegrees?.ToString(CultureInfo.InvariantCulture)??"0");var text=TextField("Custom dimension text",item.DimensionTextOverride??"");
        Accept.Click+=(_,_)=>Commit(()=>{var next=item with {Start=new(Length.Parse(x.Text),Length.Parse(y.Text)),LinearDimensionAngleDegrees=decimal.Parse(angle.Text,CultureInfo.InvariantCulture),DimensionTextOverride=string.IsNullOrWhiteSpace(text.Text)?null:text.Text};w.ApplyDetailing(w.PreviewCanvasDetail(source,next));changed();});
    }
}
