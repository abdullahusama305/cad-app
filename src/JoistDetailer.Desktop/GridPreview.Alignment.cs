using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    public OrderedGridSelection GridSelection {get;}=new();
    private bool pickingGrid;
    private static readonly Brush ReferenceSelectionBrush=Brushes.Cyan;
    private bool PickAlignmentItem(Point at)
    {
        if(InteractionMode!=GridViewportMode.Select || Keyboard.Modifiers!=(ModifierKeys.Control|ModifierKeys.Shift))return false;
        var label=labelRects.FirstOrDefault(p=>p.Value.Contains(at));
        var dimension=label.Key!=Guid.Empty?(Guid?)label.Key:HitDimension(at);
        if(dimension is {} id){SelectDimension(id,true);return true;}
        if(BeginAxisDrag(at))return true;
        if(HitAxis(at) is {} axis){SelectAxis(axis.Id,true);return true;}
        return false;
    }
    public void RestoreGridSelection(GridSelectionKind kind,IEnumerable<Guid> ids)
    {
        GridSelection.Clear();foreach(var id in ids)GridSelection.Pick(kind,id,true);
        if(GridSelection.Reference is {} last){if(kind==GridSelectionKind.Axis)SelectAxis(last,true);else SelectDimension(last,true);}
        InvalidateVisual();
    }
    private bool SelectGridBox(Rect rect,bool crossing,bool additive)
    {
        bool Hit(Point a,Point b)=>crossing?SegmentIntersects(rect,a,b):rect.Contains(a)&&rect.Contains(b);
        var dims=Dimensions.Where(d=>dimensionLines.TryGetValue(d.Id,out var l) && Hit(l.Start,l.End) || labelRects.TryGetValue(d.Id,out var r) && (crossing?rect.IntersectsWith(r):rect.Contains(r))).Select(d=>d.Id).ToArray();
        var axes=VisibleAxes().Where(a=>{if(GridGeometry.Curve(a) is {} curve){var points=Enumerable.Range(0,73).Select(i=>Map(World(curve.Point(i/72m)))).ToArray();return crossing?points.Zip(points.Skip(1),(u,v)=>Hit(u,v)).Any(v=>v):points.All(rect.Contains);}var e=Endpoints(a);return Hit(Map(e.Start),Map(e.End));}).Select(a=>a.Id).ToArray();
        var kind=dims.Length>0?GridSelectionKind.Dimension:GridSelectionKind.Axis;var ids=dims.Length>0?dims:axes;
        if(ids.Length==0)return false;
        var previous=additive && GridSelection.Kind==kind?GridSelection.Ids:[];
        RestoreGridSelection(kind,previous.Concat(ids).Distinct());
        Report($"{GridSelection.Ids.Count} selected. Ctrl+Shift+click the intended reference last, then choose Align.");return true;
    }
}
public partial class MainWindow
{
    private void AlignSelectedDrawing(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var selected=GridPreview.GridSelection;
        if(selected.Ids.Count<2)throw new ArgumentException("Ctrl+Shift+click at least two axes or dimensions; select the reference last.");
        var tag=(string)((FrameworkElement)sender).Tag;
        if(tag=="Dimensions" && selected.Kind!=GridSelectionKind.Dimension)throw new ArgumentException("Select dimension lines or labels first.");
        if(tag!="Dimensions" && selected.Kind!=GridSelectionKind.Axis)throw new ArgumentException("Select axes first.");
        var kind=selected.Kind;var ids=selected.Ids.ToArray();
        var side=tag=="Dimensions"?(GridAlignmentSide?)null:Enum.Parse<GridAlignmentSide>(tag);
        // Mirrors the source's alignment confirmation; selection defines its scope.
        if(MessageBox.Show(this,"Apply the alignment to the selected items using the last selected reference?","Alignment",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        workspace.AlignSelectedGrid(selected,SelectedReferenceSystem?.Id??throw new ArgumentException("Choose a reference system."),side);
        Refresh("Alignment applied. Coordinates and measured distances retained; Undo restores the presentation.");
        GridPreview.RestoreGridSelection(kind,ids);
    });
}
