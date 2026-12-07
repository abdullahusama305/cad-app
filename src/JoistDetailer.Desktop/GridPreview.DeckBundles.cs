using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;

public sealed class DeckEdgeEventArgs(Guid zoneId,int edgeIndex,decimal stationFraction,bool offset):EventArgs
{public Guid ZoneId {get;}=zoneId;public int EdgeIndex {get;}=edgeIndex;public decimal StationFraction {get;}=stationFraction;public bool Offset {get;}=offset;}
public sealed class DeckBundleEventArgs(Guid zoneId,ImmutableArray<string> sheetKeys):EventArgs
{public Guid ZoneId {get;}=zoneId;public ImmutableArray<string> SheetKeys {get;}=sheetKeys;}
public sealed partial class GridPreview
{
    public event EventHandler<DeckEdgeEventArgs>? DeckEdgeRequested;
    public event EventHandler<DeckBundleEventArgs>? DeckBundleRequested;
    private DrawingAnnotation? deckBundleZone;
    private Action<ImmutableArray<string>>? deckBundleDone;
    private readonly HashSet<string> deckSheetKeys=[];
    private Point? deckSheetDrag;
    private Point? deckSheetHover;
    private bool deckSheetAdd;

    public void BeginDeckBundleSelection(DrawingAnnotation zone,Action<ImmutableArray<string>> complete,IEnumerable<string>? selected=null)
    {
        CancelTransientInteraction();if(zone.DeckZone is null)throw new ArgumentException("Select a deck zone.");
        deckBundleZone=zone;deckBundleDone=complete;deckSheetKeys.UnionWith(selected??[]);Cursor=Cursors.Cross;Focus();InvalidateVisual();
        Report("Steel Deck bundle: drag across sheets, or Shift-click to add/remove individual sheets. Enter opens the bundle dialog; Esc cancels.");
    }
    private void CancelDeckBundles(){deckBundleZone=null;deckBundleDone=null;deckSheetKeys.Clear();deckSheetDrag=deckSheetHover=null;}
    private bool PickDeckBundle(Point at)
    {if(deckBundleZone is null)return false;deckSheetDrag=deckSheetHover=at;deckSheetAdd=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);CaptureMouse();return true;}
    private bool MoveDeckBundle(Point at)
    {if(deckBundleZone is null||panning)return false;deckSheetHover=at;InvalidateOverlay();return true;}
    private bool ReleaseDeckBundle(Point at)
    {
        if(deckBundleZone?.DeckZone is not {} zone||deckSheetDrag is not {} start)return false;
        ReleaseMouseCapture();deckSheetDrag=null;
        if(!deckSheetAdd)deckSheetKeys.Clear();
        if(Distance(start,at)<4)
        {
            var hit=DeckZones.Layout(zone).Sheets.LastOrDefault(s=>DeckZoneInteractions.Contains(s,DrawingAt(at)));
            if(hit is not null){if(deckSheetAdd&&!deckSheetKeys.Add(hit.Key))deckSheetKeys.Remove(hit.Key);else deckSheetKeys.Add(hit.Key);}
        }
        else deckSheetKeys.UnionWith(DeckZoneInteractions.InRectangle(zone,DrawingAt(start),DrawingAt(at),true));
        InvalidateVisual();Report($"{deckSheetKeys.Count} sheets selected. Shift-click or drag to add sheets; Enter opens the bundle dialog. Esc cancels.");
        if(!deckSheetAdd&&deckSheetKeys.Count>0)TryCompleteDeckBundle();return true;
    }
    private PlanPoint DrawingAt(Point at){var q=Unmap(at);return new(new((decimal)q.X),new((decimal)q.Y));}
    private bool TryCompleteDeckBundle()
    {
        if(deckBundleZone is null)return false;
        if(deckSheetKeys.Count==0){Report("Select at least one deck sheet first.");return true;}
        var keys=deckSheetKeys.Order(StringComparer.Ordinal).ToImmutableArray();var complete=deckBundleDone!;CancelTransientInteraction();complete(keys);return true;
    }
    private void DrawDeckBundleSelection(DrawingContext dc)
    {
        if(deckBundleZone?.DeckZone is not {} data)return;
        foreach(var sheet in DeckZones.Layout(data).Sheets.Where(s=>deckSheetKeys.Contains(s.Key)))
        {var geometry=new StreamGeometry();using(var context=geometry.Open()){context.BeginFigure(Map(World(sheet.Corners[0])),true,true);context.PolyLineTo(sheet.Corners.Skip(1).Select(p=>Map(World(p))).ToArray(),true,false);}dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(55,40,220,100)),new Pen(Brushes.LimeGreen,1.7),geometry);}
        if(deckSheetDrag is {} start&&deckSheetHover is {} end)dc.DrawRectangle(null,new Pen(Brushes.LimeGreen,1),new Rect(start,end));
    }
    private (DrawingAnnotation Zone,int Index,decimal Fraction)? DeckEdgeAt(Point at,DrawingAnnotation? only=null)
    {
        if(annotationProject is null)return null;
        var hits=(only is null?annotationProject.Annotations.Where(a=>a.Plan==modelPlan&&a.DeckZone is not null):[only]).SelectMany(z=>DeckZones.Layout(z.DeckZone!).Edges.Select((edge,index)=>(Zone:z,Edge:edge,Index:index,Distance:DistanceToSegment(at,Map(World(edge.Start)),Map(World(edge.End)))))).Where(x=>x.Distance<=14).OrderBy(x=>x.Distance).ToArray();
        if(hits.Length==0)return null;var hit=hits[0];var data=hit.Zone.DeckZone!;var first=data.Boundary[hit.Index];var last=data.Boundary[(hit.Index+1)%data.Boundary.Length];var point=DrawingAt(at);var(x,y)=DimensionGeometry.Unit(first,last);var f=decimal.Clamp(((point.X-first.X).Inches*x+(point.Y-first.Y).Inches*y)/JoistGeometry.Distance(first,last).Inches,0,1);
        return(hit.Zone,hit.Index,f);
    }
    private bool OpenDeckContext(Point at)
    {
        var edge=DeckEdgeAt(at,deckEdgeZone);var zone=edge?.Zone??annotationProject?.Annotations.LastOrDefault(a=>a.Plan==modelPlan&&a.DeckZone is {} z&&DeckZones.Layout(z).Sheets.Any(s=>DeckZoneInteractions.Contains(s,DrawingAt(at))));
        if(zone is null||deckEdgeZone is null&&SelectedAnnotationId!=zone.Id&&OtherItemAtDeckPoint(at,zone.Id))return false;CancelTransientInteraction();SelectDetail(zone.Id);var menu=new ContextMenu{Cursor=System.Windows.Input.Cursors.Arrow};
        void Add(string title,Action action){var item=new MenuItem{Header=title};item.Click+=(_,_)=>action();menu.Items.Add(item);}
        if(edge is {} picked){Add("Offset…",()=>DeckEdgeRequested?.Invoke(this,new(zone.Id,picked.Index,picked.Fraction,true)));Add("End of deck dimension…",()=>DeckEdgeRequested?.Invoke(this,new(zone.Id,picked.Index,picked.Fraction,false)));}
        Add("Steel Deck bundle / Add sheets…",()=>DeckBundleRequested?.Invoke(this,new(zone.Id,[])));
        var hit=DeckZones.Layout(zone.DeckZone!).Sheets.LastOrDefault(s=>DeckZoneInteractions.Contains(s,DrawingAt(at)));
        if(hit is not null)Add("Edit bundle "+hit.BundleNumber+"…",()=>DeckBundleRequested?.Invoke(this,new(zone.Id,DeckZones.Layout(zone.DeckZone!).Sheets.Where(s=>s.BundleNumber==hit.BundleNumber).Select(s=>s.Key).ToImmutableArray())));
        Add("Creation preferences / zone properties…",()=>DetailEditRequested?.Invoke(this,EventArgs.Empty));
        Add("Delete zone…",()=>DetailDeleteRequested?.Invoke(this,EventArgs.Empty));menu.PlacementTarget=this;menu.IsOpen=true;return true;
    }
    private bool EditDeckBundleAt(Point at,int clicks)
    {
        if(clicks<2||InteractionMode!=GridViewportMode.Select||deckZoneDone is not null||deckBundleZone is not null||DeckEdgeAt(at) is not null)return false;
        var zone=annotationProject?.Annotations.LastOrDefault(a=>a.Plan==modelPlan&&a.DeckZone is {} z&&DeckZones.Layout(z).Sheets.Any(s=>DeckZoneInteractions.Contains(s,DrawingAt(at))));if(zone?.DeckZone is not {} data||OtherItemAtDeckPoint(at,zone.Id))return false;
        var hit=DeckZones.Layout(data).Sheets.Last(s=>DeckZoneInteractions.Contains(s,DrawingAt(at)));DeckBundleRequested?.Invoke(this,new(zone.Id,DeckZones.Layout(data).Sheets.Where(s=>s.BundleNumber==hit.BundleNumber).Select(s=>s.Key).ToImmutableArray()));return true;
    }
    private bool OtherItemAtDeckPoint(Point at,Guid zoneId)
        =>ModelSupports().Any(s=>SupportScreenDistance(s,at)<=7)||ModelJoists().Any(j=>{var e=PlacementOperations.Resolve(j.Placement!,modelSupports,j.PlanId);return DistanceToSegment(at,Map(World(e.Start)),Map(World(e.End)))<=7;})||HitAxis(at) is not null||HitConstruction(at) is not null||HitDimension(at) is not null||HitDetail(at) is {} detail&&detail!=zoneId;
    // Windows review drives the same production pointer paths; no project edits occur until its callback applies a preview.
    internal bool ReviewDeckBundlePending=>deckBundleZone is not null;
    internal ImmutableArray<string> ReviewDeckSheetKeys=>deckSheetKeys.Order(StringComparer.Ordinal).ToImmutableArray();
    internal void ReviewDeckBundlePointer(PlanPoint point,bool press,bool release,bool shift=false)
    {EnsureView();var at=Map(World(point));if(press){PickDeckBundle(at);deckSheetAdd=shift;}else MoveDeckBundle(at);if(release)ReleaseDeckBundle(at);}
    internal bool ReviewCompleteDeckBundle()=>TryCompleteDeckBundle();
    internal void ReviewDeckPerimeterPick(PlanPoint point){EnsureView();PickDeckZone(Map(World(point)),1);}
}
