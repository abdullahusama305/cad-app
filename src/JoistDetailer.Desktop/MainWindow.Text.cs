using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void MatchSample2Colors(object sender,RoutedEventArgs e)=>TryAction(()=>{workspace.ReplaceSettings(workspace.Settings.WithSample2Colors());Refresh("Sample 2 colors applied. Undo restores the previous colors.");});
    private void AddDrawingText(object sender,RoutedEventArgs e)=>TryAction(()=>{
        SelectViewportTool(sender,e);
        var item=DrawingClipboard.PlainText("",CanvasPlanPicker.SelectedItem as string ?? "plan_1");
        var dialog=new DrawingTextDialog(workspace.Project,item){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} result)GridPreview.BeginDrawingPaste(result);
    });
    private void EditDrawingText(DrawingAnnotation item)
    {
        var dialog=new DrawingTextDialog(workspace.Project,item){Owner=this};
        if(dialog.ShowDialog()==true && dialog.Result is {} result)TryAction(()=>{workspace.ReplaceAnnotation(result);Refresh("Text updated. Undo restores the previous text and style.");GridPreview.SelectDetail(item.Id);});
    }
    private void CopyDrawingItem(object sender,RoutedEventArgs e)=>TryClipboard(()=>{
        var ids=GridPreview.SelectedDrawingIds.ToArray();
        var item=ids.Length==1?workspace.Project.Annotations.FirstOrDefault(a=>a.Id==ids[0]):null;
        if(item?.DeckLabel is {} deck)item=item with {DeckLabel=DeckLabels.Resolve(workspace.Project,deck) with {BundleId=null}};
        if(item is not null && DrawingClipboard.CanCopy(item))
        {
            var data=new DataObject();data.SetData(DrawingClipboard.Format,DrawingClipboard.Encode(item));
            if(item.Kind==AnnotationKind.Note)data.SetData(DataFormats.UnicodeText,item.Text);
            Clipboard.SetDataObject(data,true);Status.Text=item.DeckLabel is not null?"Deck label copied as fixed displayed values. Bundle quantities are not copied. Ctrl+V, then click to place.":"Drawing item copied. Ctrl+V, then click to place a copy.";return;
        }
        var packet=SelectionClipboard.Capture(workspace.Project,ids,CanvasPlanPicker.SelectedItem as string??"plan_1");
        WriteSelectionClipboard(packet);Status.Text="Copied: "+packet.Summary+" Ctrl+V previews placement.";
    });
    private static void WriteSelectionClipboard(SelectionClipboardPacket packet)
    {
        var data=new DataObject();data.SetData(SelectionClipboard.Format,SelectionClipboard.Encode(packet));
        try{Clipboard.SetDataObject(data,true);}catch(System.Runtime.InteropServices.ExternalException ex){throw new ArgumentException("The clipboard is busy. Nothing was cut; try again.",ex);}
    }
    private void CutDrawingItems(object sender,RoutedEventArgs e)=>TryClipboard(()=>{
        var ids=GridPreview.SelectedDrawingIds.ToArray();var plan=CanvasPlanPicker.SelectedItem as string??"plan_1";
        var preview=workspace.PreviewClipboardCut(ids,plan);
        new ClipboardCutDialog(preview,()=>{
            if(!workspace.IsCurrent(preview.Deletion.Source))throw new InvalidOperationException("The drawing changed. Preview Cut again.");
            WriteSelectionClipboard(preview.Packet);workspace.ApplyDetailing(preview.Deletion);GridPreview.ClearSelection();Refresh("Drawing group cut. Ctrl+V previews its placement; Undo restores the original group.");
        }){Owner=this}.ShowDialog();
    });
    private void PasteDrawingItem(object sender,RoutedEventArgs e)=>TryClipboard(()=>{
        var plan=CanvasPlanPicker.SelectedItem as string ?? "plan_1";
        var data=Clipboard.GetDataObject() ?? throw new ArgumentException("The clipboard is empty.");
        if(data.GetDataPresent(SelectionClipboard.Format,false) && data.GetData(SelectionClipboard.Format,false) is string groupJson)
        {
            var packet=SelectionClipboard.Decode(groupJson);
            new ClipboardPasteDialog(workspace,packet,plan,p=>{
                Refresh("Drawing selection pasted. Review copied marks and engineering status; Undo removes this paste.");
                var firstSystem=p.Result.ReferenceSystems.FirstOrDefault(s=>p.NewIds.Contains(s.Id));
                if(firstSystem is not null)ReferenceSystemPicker.SelectedItem=firstSystem;
                var drawingIds=DrawingSelection.Find(workspace.Project,new(){IncludeHidden=true}).Select(x=>x.Id).ToHashSet();
                GridPreview.SelectDrawingItems(p.NewIds.Where(drawingIds.Contains));SynchronizeModelSelectionToTables();GridPreview.ZoomExtents();
            }){Owner=this}.ShowDialog();return;
        }
        DrawingAnnotation item;
        if(data.GetDataPresent(DrawingClipboard.Format,false) && data.GetData(DrawingClipboard.Format,false) is string json)item=DrawingClipboard.Decode(json);
        else if(data.GetDataPresent(DataFormats.UnicodeText,false) && data.GetData(DataFormats.UnicodeText,false) is string text)item=DrawingClipboard.PlainText(text,plan);
        else throw new ArgumentException("Copy text or a drawing selection first.");
        SelectViewportTool(sender,e);GridPreview.BeginDrawingPaste(item);
    });
    private void TryClipboard(Action action)
    {try{TryAction(action);}catch(System.Runtime.InteropServices.ExternalException){Status.Text="The clipboard is busy. Try copying or pasting again.";}}
    private void LoadTextBarsDemo(object sender,RoutedEventArgs e)=>TryAction(()=>{
        var candidate=ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","text-bars-demo.joist.json")));
        if(!ConfirmSave())return;AdoptWorkspace(candidate);ActivatePlan("Text and bars");
        Status.Text="V29: double-click text to edit, Ctrl+C / Ctrl+V to copy, or drag the square grip. Try Tools → Depth or Designation.";
    });
}
