using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void StartQuickTrim(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var item=SelectedArcItem();
        if(item.Kind=="axis")throw new ArgumentException("Choose a drawing line, arc or construction line. Edit axis extents in Properties.");
        var source=workspace.Project;
        GridPreview.BeginArcPoint(keep=>
        {
            var keepStart=JoistGeometry.Distance(keep,item.Start).Inches<=JoistGeometry.Distance(keep,item.End).Inches;
            GridPreview.BeginArcPoint(cut=>TryAction(()=>
            {
                if(!workspace.IsCurrent(source))throw new ArgumentException("The drawing changed. Start Trim again.");
                var preview=item.Kind=="construction"?workspace.PreviewTrimConstruction(item.Id,cut,keepStart):item.Curve is null?workspace.PreviewTrimLine(item.Id,cut,keepStart):workspace.PreviewTrimArc(item.Id,cut,keepStart);
                workspace.ApplyDetailing(preview);Refresh("Trimmed. Ctrl+Z restores the original line.");
            }),"Trim: pick the cut point. Esc cancels without changing the line.");
        },"Trim: pick near the endpoint to KEEP, then pick the cut point. Esc cancels.");
    });
    private void StartQuickExtend(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var item=SelectedArcItem();
        if(item.Kind=="axis" || item.Curve is not null)throw new ArgumentException("Choose a straight drawing or construction line. Use Properties for axis extents or arc angles.");
        var source=workspace.Project;
        GridPreview.BeginArcPoint(point=>TryAction(()=>
        {
            if(!workspace.IsCurrent(source))throw new ArgumentException("The drawing changed. Start Extend again.");
            workspace.ApplyDetailing(workspace.PreviewExtendLine(item.Id,point,item.Kind=="construction"));Refresh("Extended. Ctrl+Z restores the original line.");
        }),"Extend: pick beyond either endpoint along the desired extent. Esc cancels.");
    });
}
