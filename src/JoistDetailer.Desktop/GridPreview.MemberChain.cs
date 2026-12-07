using System.Windows;
using System.Windows.Media;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed partial class GridPreview
{
    private Guid? firstDimensionMember;
    private Point? memberChainHover;
    private bool groupMemberChain;
    private bool pieceMarkMemberChain;
    public void BeginMemberChain(bool group,bool pieceMarks=false)
    {
        CancelTransientInteraction();LabelEditingEnabled=false;ClearSelection();groupMemberChain=group;pieceMarkMemberChain=pieceMarks;
        InteractionMode=GridViewportMode.MemberChain;Focus();
    }
    private Guid? HitDimensionMember(Point at)=>annotationProject is {} p && modelPlan is {} plan ? MemberDimensionChain.Members(p,plan)
        .Select(m=>(m.Id,Distance:DistanceToSegment(at,Map(World(m.Start)),Map(World(m.End)))))
        .Where(m=>m.Distance<=8).OrderBy(m=>m.Distance).Select(m=>(Guid?)m.Id).FirstOrDefault():null;
    private DrawingAnnotation? MemberChainPreview(Point at)
    {
        if(firstDimensionMember is not {} first || HitDimensionMember(at) is not {} last || first==last || annotationProject is not {} p || modelPlan is not {} plan)return null;
        return MemberDimensionChain.Create(p,plan,first,last,PickDrawingPoint(at),groupMemberChain,pieceMarkMemberChain,groupEqualSpacing:!groupMemberChain);
    }
    private void HandleMemberChain(Point at)
    {
        if(firstDimensionMember is null)
        {
            firstDimensionMember=HitDimensionMember(at);
            if(firstDimensionMember is not null)CaptureMouse();
            Report(firstDimensionMember is null?"Click directly on a beam or joist.":"Drag to the last parallel beam or joist, then release. A second click also works; Esc cancels.");return;
        }
        try
        {
            if(MemberChainPreview(at) is not {} item)return;
            var p=annotationProject!;firstDimensionMember=null;memberChainHover=null;
            if(IsMouseCaptured)ReleaseMouseCapture();DetailChanged?.Invoke(this,new(p,item,null));BeginMemberChain(groupMemberChain,pieceMarkMemberChain);
        }
        catch(Exception ex)when(MainWindow.IsUserError(ex)){Report(ex.Message);}
        InvalidateVisual();
    }
    private void DrawMemberChainPreview(DrawingContext dc)
    {
        if(InteractionMode!=GridViewportMode.MemberChain || memberChainHover is not {} at)return;
        try{if(MemberChainPreview(at) is {} item)DrawAnnotation(dc,item,item.Geometry(annotationProject!),SelectionBrush,false);}catch(ArgumentException){}
    }
}
public partial class MainWindow
{
    private void StartMemberDimensionChain(object sender,RoutedEventArgs e)=>GridPreview.BeginMemberChain(false);
    private void StartMemberGroupBar(object sender,RoutedEventArgs e)=>GridPreview.BeginMemberChain(true);
    private void StartMemberPieceMarkBar(object sender,RoutedEventArgs e)=>GridPreview.BeginMemberChain(true,true);
}
