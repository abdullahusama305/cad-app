using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;

public sealed class MemberOffsetSideEventArgs(ProjectSnapshot source,MemberOffsetRequest request,OffsetDirection side):EventArgs
{
    public ProjectSnapshot Source {get;}=source;
    public MemberOffsetRequest Request {get;}=request;
    public OffsetDirection Side {get;}=side;
    public bool Applied {get;set;}
    public string ErrorMessage {get;set;}="";
}
public sealed partial class GridPreview
{
    public event EventHandler? MemberOffsetRequested;
    public event EventHandler? AngularOffsetRequested;
    public event EventHandler<MemberOffsetSideEventArgs>? MemberOffsetSideChosen;
    private (ProjectSnapshot Source,MemberOffsetRequest Request)? memberOffset;
    private OffsetDirection? memberOffsetHover;
    public void BeginMemberOffset(ProjectSnapshot source,MemberOffsetRequest request)
    {
        MemberOffsets.Validate(source,request);CancelTransientInteraction();LabelEditingEnabled=false;
        memberOffset=(source,request);InteractionMode=GridViewportMode.MemberOffsetSide;Cursor=Cursors.Cross;Focus();
        Report("Item Offset: click the side for the copies. Esc cancels; the source stays in place.");
    }
    private void CancelMemberOffset(){memberOffset=null;memberOffsetHover=null;}
    private OffsetDirection? MemberOffsetSide(Point at)
    {
        if(memberOffset is not {} active)return null;var q=Unmap(at);var distance=MemberOffsets.SideDistance(active.Source,active.Request.SourceId,new(new((decimal)q.X),new((decimal)q.Y)));
        return decimal.Abs(distance)*(decimal)pixelsPerInch<4?null:distance>0?OffsetDirection.Positive:OffsetDirection.Negative;
    }
    private bool MoveMemberOffset(Point at)
    {if(InteractionMode!=GridViewportMode.MemberOffsetSide || panning)return false;memberOffsetHover=MemberOffsetSide(at);InvalidateOverlay();return true;}
    private void PickMemberOffset(Point at)
    {
        if(memberOffset is not {} active)return;
        if(MemberOffsetSide(at) is not {} side){Report("Click farther from the reference member to choose a side.");return;}
        var args=new MemberOffsetSideEventArgs(active.Source,active.Request,side);MemberOffsetSideChosen?.Invoke(this,args);
        if(args.Applied){CancelMemberOffset();InteractionMode=GridViewportMode.Select;Report("Offset copies placed. Select another member and press O to continue.");}
        else Report(args.ErrorMessage.Length>0?args.ErrorMessage:"Offset was not applied.");
        InvalidateVisual();
    }
    private void DrawMemberOffset(DrawingContext dc)
    {
        if(memberOffset is not {} active || memberOffsetHover is not {} side)return;
        var pen=new Pen(SelectionBrush,1.2){DashStyle=DashStyles.Dash};
        foreach(var line in MemberOffsets.PreviewLines(active.Source,active.Request,side))dc.DrawLine(pen,Map(World(line.Start)),Map(World(line.End)));
    }
    // Windows review uses the production pointer handlers and their subscribed commit event.
    internal bool ReviewMemberOffsetPending=>memberOffset is not null;
    internal void ReviewMemberOffsetPointer(PlanPoint point,bool pick)
    {EnsureView();var at=Map(World(point));if(pick)PickMemberOffset(at);else MoveMemberOffset(at);}
    private bool OpenMemberOffsetContext(Point at)
    {
        var joist=ModelJoists().Select(j=>{var e=PlacementOperations.Resolve(j.Placement!,modelSupports,j.PlanId);return(Id:j.Id,Distance:DistanceToSegment(at,Map(World(e.Start)),Map(World(e.End))));}).Where(x=>x.Distance<=6).OrderBy(x=>x.Distance).FirstOrDefault();
        var beam=ModelSupports().Where(s=>s.Kind==SupportKind.Beam).Select(s=>{var e=BeamWorkflows.DrawnSegment(s);return(Id:s.Id,Distance:SupportScreenDistance(s,at));}).Where(x=>x.Distance<=6).OrderBy(x=>x.Distance).FirstOrDefault();
        if(joist.Id==Guid.Empty && beam.Id==Guid.Empty)return false;
        var isJoist=joist.Id!=Guid.Empty && (beam.Id==Guid.Empty || joist.Distance<=beam.Distance);
        CancelTransientInteraction();SelectObject(isJoist?joist.Id:beam.Id,isJoist?CanvasObjectKind.Joist:CanvasObjectKind.Support);NotifyModelSelection();
        var menu=new ContextMenu{Cursor=System.Windows.Input.Cursors.Arrow};var properties=new MenuItem {Header="Properties…"};properties.Click+=(_,_)=>EditRequested?.Invoke(this,EventArgs.Empty);menu.Items.Add(properties);
        var offset=new MenuItem {Header="Offset…",InputGestureText="O"};offset.Click+=(_,_)=>MemberOffsetRequested?.Invoke(this,EventArgs.Empty);menu.Items.Add(offset);
        if(!isJoist){var toArc=new MenuItem{Header="Convert to Arc…"};toArc.Click+=(_,_)=>BeamConvertArcRequested?.Invoke(this,EventArgs.Empty);menu.Items.Add(toArc);var toLine=new MenuItem{Header="Convert to Line"};toLine.Click+=(_,_)=>BeamConvertLineRequested?.Invoke(this,EventArgs.Empty);menu.Items.Add(toLine);var angular=new MenuItem {Header="Angular offset…"};angular.Click+=(_,_)=>AngularOffsetRequested?.Invoke(this,EventArgs.Empty);menu.Items.Add(angular);}
        menu.PlacementTarget=this;menu.IsOpen=true;return true;
    }
}
