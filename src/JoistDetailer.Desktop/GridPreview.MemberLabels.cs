using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed class MemberLabelMovedEventArgs(Guid id,PlanPoint delta) : EventArgs
{ public Guid Id { get; } = id; public PlanPoint Delta { get; } = delta; }
public sealed partial class GridPreview
{
    private bool labelEditingEnabled;
    public bool LabelEditingEnabled {get=>labelEditingEnabled;set{if(labelEditingEnabled==value)return;labelEditingEnabled=value;InvalidateVisual();}}
    public event EventHandler<MemberLabelMovedEventArgs>? MemberLabelMoved;
    private readonly Dictionary<Guid,Rect> supportLabelRects = [];
    private Guid? draggedMemberLabel;
    private PlanPoint memberLabelStart,memberLabelDelta;
    private PlanPoint DraggedLabelOffset(Guid id) => draggedMemberLabel == id ? memberLabelDelta : default;
    private Rect DrawMemberLabel(DrawingContext dc,string value,Point at,Brush brush,double size,decimal angle,bool centered,bool selected,int boldPrefix=0)
    {
        var text = CachedText(value,brush,size,boldPrefix); var origin = centered ? new Point(at.X-text.Width/2,at.Y-text.Height/2) : at;
        var rect = new Rect(origin.X-4,origin.Y-2,text.Width+8,text.Height+4); var rotation = new RotateTransform(-(double)angle,at.X,at.Y);
        dc.PushTransform(rotation);
        if (centered) dc.DrawRectangle(BackgroundBrush,selected ? new Pen(SelectionBrush,1) : null,rect);
        dc.DrawText(text,origin); dc.Pop(); return rotation.TransformBounds(rect);
    }
    private bool BeginMemberLabelDrag(Point at)
    {
        if (!LabelEditingEnabled) return false;
        var hit = joistLabelRects.Concat(supportLabelRects).FirstOrDefault(p => p.Value.Contains(at));
        if (hit.Key == Guid.Empty) return false;
        draggedMemberLabel = hit.Key; memberLabelStart = PickDrawingPoint(at); memberLabelDelta = default; CaptureMouse();
        Report("Move the label; geometry stays fixed. Release to save, Esc cancels."); return true;
    }
    private bool MoveMemberLabelDrag(Point at)
    {
        if (draggedMemberLabel is null) return false;
        var point = PickDrawingPoint(at); memberLabelDelta = new(point.X-memberLabelStart.X,point.Y-memberLabelStart.Y);
        InvalidateVisual(); return true;
    }
    private bool FinishMemberLabelDrag()
    {
        if (draggedMemberLabel is not { } id) return false;
        var delta = memberLabelDelta; draggedMemberLabel = null; memberLabelDelta = default; ReleaseMouseCapture();
        if (delta != default) MemberLabelMoved?.Invoke(this,new(id,delta)); InvalidateVisual(); return true;
    }
    private bool BeginGridDimensionLabelDrag(Point at,bool edit)
    {
        var label=labelRects.FirstOrDefault(pair=>pair.Value.Contains(at));if(label.Key==Guid.Empty)return false;
        SelectDimension(label.Key);if(edit){EditRequested?.Invoke(this,EventArgs.Empty);return true;}
        draggedDimensionId=label.Key;var dim=Dimensions.First(d=>d.Id==label.Key);
        draggedLabelOffset=dim.LabelOffset;draggedNormalOffset=dim.LabelNormalOffset;
        dimensionDragStart=at;dragDimensionFreely=LabelEditingEnabled;CaptureMouse();return true;
    }
    // Uses rendered hit bounds and the same label handlers as OnMouseDown; no fake labels are inserted.
    internal bool ReviewF2DimensionLabelFallthrough()
    {
        if(!LabelEditingEnabled)return false;
        foreach(var label in labelRects)
        {
            var at=new Point(label.Value.Left+label.Value.Width/2,label.Value.Top+label.Value.Height/2);
            if(joistLabelRects.Concat(supportLabelRects).Any(p=>p.Value.Contains(at)))continue;
            if(BeginMemberLabelDrag(at))return false;
            return BeginGridDimensionLabelDrag(at,false) && draggedDimensionId==label.Key && dragDimensionFreely;
        }
        return false;
    }
}
