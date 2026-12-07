using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private CanvasDetailOptions lastCanvasDetail=new(AnnotationKind.LeaderNote) {Text="Review end condition"};
    private void StartCanvasDetail(object sender,RoutedEventArgs e)
    {
        SelectViewportTool(sender,e);
        var dialog=new CanvasDetailDialog(lastCanvasDetail) {Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} options)
            TryAction(()=> {lastCanvasDetail=options; GridPreview.BeginCanvasDetail(options);});
    }
    private void OnCanvasDetailChanged(object? sender,CanvasDetailChangedEventArgs e)
    {
        var applied=false;
        TryAction(()=>
        {
            if(e.Item.BridgingStyle is not null)workspace.ApplyDetailing(workspace.PreviewBridgingDrawing(e.Source,e.Item));
            else if(e.Item.IsDraftPrimitive) workspace.ApplyDraftPrimitive(e.Source,e.Item);
            else workspace.ApplyDetailing(workspace.PreviewCanvasDetail(e.Source,e.Item));
            applied=true;
            Refresh("Detail saved. Undo restores this operation."); GridPreview.SelectDetail(e.Item.Id);
            if(e.Repeat is {} repeat) GridPreview.BeginCanvasDetail(repeat);
        });
        if(!applied) GridPreview.CancelTransientInteraction();
    }
    private void EditSelectedDetail()
    {
        if(workspace.Project.Annotations.FirstOrDefault(a=>a.Id==GridPreview.SelectedAnnotationId) is not {} item) return;
        SelectViewportTool(this,new RoutedEventArgs());
        if(item.DraftArc is not null){GridPreview.SelectDetail(item.Id);EditArcProperties(this,EventArgs.Empty);return;}
        if(item.Kind==AnnotationKind.RevisionCloud){new RevisionCloudDialog(workspace,item,()=>{Refresh("Revision cloud updated.");GridPreview.SelectDetail(item.Id);}){Owner=this}.ShowDialog();return;}
        if(item.Kind==AnnotationKind.LinkedLinearDimension){new LinearDimensionDialog(workspace,item,()=>{Refresh("Continued dimension updated.");GridPreview.SelectDetail(item.Id);}){Owner=this}.ShowDialog();return;}
        if(item.Kind==AnnotationKind.DeckZone){EditDeckZone(item);return;}
        if(item.Kind is AnnotationKind.StartDeck or AnnotationKind.EdgeOfDeck){EditDeckSymbol(item);return;}
        if(item.Kind==AnnotationKind.ManualDeckLabel){EditManualDeckLabel(item);return;}
        if(item.Kind==AnnotationKind.PersonalizedOffset){EditPersonalizedOffset(item);return;}
        if(item.IsLinkedDimension){new LinkedDimensionDialog(workspace,item,()=>{Refresh("Linked dimension updated.");GridPreview.SelectDetail(item.Id);}){Owner=this}.ShowDialog();return;}
        if(item.IsBridging){EditBridging(item);return;}
        if(item.Kind==AnnotationKind.Note || item.IsLeaderPath){EditDrawingText(item);return;}
        if(item.Kind==AnnotationKind.GroupMark){new DesignationBarDialog(workspace,item,()=>{Refresh("Designation bar updated.");GridPreview.SelectDetail(item.Id);}){Owner=this}.ShowDialog();return;}
        if(item.IsDraftPrimitive){new PrimitiveDialog(workspace,item,()=>{Refresh("Drawing item updated.");GridPreview.SelectDetail(item.Id);}){Owner=this}.ShowDialog();return;}
        if(!item.IsDetailMarkup){new AnnotationDialog(workspace,item.Plan,item.Members,item,()=>{Refresh("Annotation updated.");GridPreview.SelectDetail(item.Id);}){Owner=this}.ShowDialog();return;}
        new DetailMarkupDialog(workspace,item.Plan,[],item,item.Kind,()=> {Refresh("Detail updated."); GridPreview.SelectDetail(item.Id);}) {Owner=this}.ShowDialog();
    }
    private void DeleteSelectedDetail()
    {
        if(GridPreview.SelectedAnnotationId is not {} id) return;
        DeleteDrawingItems([id]);
    }
    private void DetachSelectedDetail()
    {
        if(GridPreview.SelectedAnnotationId is not {} id) return;
        SelectViewportTool(this,new RoutedEventArgs());
        new DetachMarkupDialog(workspace,id,()=> {Refresh("Detail links detached."); GridPreview.SelectDetail(id);}) {Owner=this}.ShowDialog();
    }
    private void LoadCanvasDetailDemo(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","canvas-detail-workflow-demo.joist.json")));
        if(!ConfirmSave()) return; AdoptWorkspace(candidate); ActivatePlan("Canvas details");
        Status.Text="V18 synthetic demo: select details and drag grips, or use Tools → Detail annotations → Place on drawing.";
    });
}
