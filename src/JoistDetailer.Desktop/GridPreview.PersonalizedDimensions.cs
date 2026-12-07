using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private PersonalizedOffsetData lastPersonalizedOffset=new("","",new(12),true);
    private void PickPersonalizedDimension(Point at)
    {
        if(linkedDimensionSource is not {} p || modelPlan is not {} plan || HitLinkedDimension(at) is not {} hit){Report("Click directly on the line for the personalized offset.");return;}
        var item=PersonalizedDimensions.Create(p,plan,hit,PickDrawingPoint(at),lastPersonalizedOffset);var dialog=new PersonalizedDimensionDialog(p,item){Owner=Window.GetWindow(this)};
        if(dialog.ShowDialog()!=true || dialog.Result is not {} result)return;
        lastPersonalizedOffset=result.PersonalizedOffset!;CancelLinkedDimension();DetailChanged?.Invoke(this,new(p,result,null));BeginLinkedDimension(AnnotationKind.PersonalizedOffset);
    }
}
public partial class MainWindow
{
    private void StartPersonalizedOffset(object sender,RoutedEventArgs e)=>TryAction(()=>{SelectViewportTool(sender,e);GridPreview.BeginLinkedDimension(AnnotationKind.PersonalizedOffset);});
    private void EditPersonalizedOffset(DrawingAnnotation a)
    {
        var source=workspace.Project;var dialog=new PersonalizedDimensionDialog(source,a){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} result)TryAction(()=>{workspace.ApplyDetailing(workspace.PreviewCanvasDetail(source,result));Refresh("Personalized dimension updated.");GridPreview.SelectDetail(a.Id);});
    }
}
