using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private async Task ReviewQuickEditing(Func<Window,string,Task> capture,Action<bool,string> check)
    {
        var before=workspace.Project;var plan=CanvasPlanPicker.SelectedItem as string??before.Joists[0].PlanId;
        var line=new DrawingAnnotation(Guid.NewGuid(),plan,AnnotationKind.DraftLine,new(new(10),new(10)),new(new(100),new(10)),"","",1,null,[]);
        workspace.AddAnnotation(line);Refresh("Direct Delete review");
        var withLine=workspace.Project;DeleteDrawingItems([line.Id]);
        check(!workspace.Project.Annotations.Any(a=>a.Id==line.Id),"V42 production Delete handler removes a small selection directly without opening a dialog");
        workspace.Undo();check(ReferenceEquals(withLine,workspace.Project),"V42 direct deletion restores original identity in one Undo");
        workspace.Undo();check(ReferenceEquals(before,workspace.Project),"V42 direct Delete review restores source project");Refresh("Copy module review");
        var joist=before.Joists.First(j=>j.Placement is not null&&j.PlanId==plan);
        GridPreview.SelectObject(joist.Id,CanvasObjectKind.Joist);UpdateSelectionProperties();
        check(SelectionPropertiesText.Text.Contains(joist.PieceMark)&&SelectionPropertiesText.Text.Contains("Nearest spacing")&&SelectionPropertiesText.Text.Contains("Bearing"),"V42 selection immediately displays mark span spacing and bearings");
        var copy=new ItemOffsetDialog(before,joist.Id,3,new Length(48),false){Owner=this};
        try{copy.Show();await capture(copy,"v42-copy-joist-item-offset");}finally{copy.Close();}
        var search=new CommandSearchDialog([new("copy","Copy Joist…","Edit","C","repeat offset",true)]){Owner=this};
        try{search.Show();await capture(search,"v42-command-search");}finally{search.Close();}
        check(ReferenceEquals(before,workspace.Project),"V42 closing copy and command search without accepting leaves the model unchanged");
    }
}
