using System.Collections.Immutable;
using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public partial class MainWindow
{
    private void OnDeckEdgeRequested(object? sender,DeckEdgeEventArgs e)=>TryAction(()=>
    {
        var source=workspace.Project;var zone=source.Annotations.Single(a=>a.Id==e.ZoneId);var data=zone.DeckZone!;
        if(!e.Offset){EditDeckSymbol(DeckDrafting.CreateZoneEdge(source,zone.Id,e.EdgeIndex,e.StationFraction));return;}
        var current=data.EdgeOffsets.IsEmpty?data.Preferences.ZoneOffset:data.EdgeOffsets[e.EdgeIndex];var dialog=new DeckEdgeOffsetDialog(current,data.Preferences.OffsetStep){Owner=this};
        if(dialog.ShowDialog()!=true)return;
        var preview=workspace.PreviewDeckEdgeOffset(source,zone.Id,e.EdgeIndex,dialog.Offset,dialog.Step,dialog.CreateDimension,e.StationFraction);
        workspace.ApplyDetailing(preview);Refresh("Deck edge extension and linked dimension saved. One Undo restores the complete change.");
    });
    private void StartDeckBundles(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        SelectViewportTool(sender,e);var zone=workspace.Project.Annotations.FirstOrDefault(a=>a.Id==GridPreview.SelectedAnnotationId&&a.DeckZone is not null)??throw new ArgumentException("Select a deck zone first.");
        OnDeckBundleRequested(this,new(zone.Id,[]));
    });
    private void OnDeckBundleRequested(object? sender,DeckBundleEventArgs e)=>TryAction(()=>
    {
        var source=workspace.Project;var zone=source.Annotations.Single(a=>a.Id==e.ZoneId&&a.DeckZone is not null);
        void Open(ImmutableArray<string> keys,DeckZoneData? pending=null)
        {
            TryAction(()=>
            {
                if(!workspace.IsCurrent(source))throw new ArgumentException("The deck zone changed. Start the bundle selection again.");
                var dialog=new DeckBundleDialog(source,zone,keys,pending){Owner=this};if(dialog.ShowDialog()!=true||dialog.Result is not {} result)return;
                if(dialog.AddSheetsRequested){GridPreview.BeginDeckBundleSelection(zone with {DeckZone=result},more=>Open(more,result),keys);return;}
                workspace.ApplyDetailing(workspace.PreviewDeckZone(source,zone with {DeckZone=result}));Refresh("Selected sheets assigned to the deck bundle. One Undo restores their prior assignment and properties.");
            });
        }
        if(e.SheetKeys.IsEmpty)GridPreview.BeginDeckBundleSelection(zone,keys=>Open(keys));else Open(e.SheetKeys);
    });
}
