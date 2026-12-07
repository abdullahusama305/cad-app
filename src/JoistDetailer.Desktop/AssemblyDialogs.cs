using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public sealed class AssemblyTransformDialog : DetailingOperationDialog
{
    public AssemblyTransformDialog(ProjectWorkspace w,Guid[] ids,Action<ImmutableArray<Guid>> changed):base("Rotate / mirror framing assembly",820,850)
    {
        Message($"{ids.Length} selected members. Rotation is counterclockwise around the pivot. Mirror axes pass through the pivot. Translation is applied last. Connected bearings, columns and linked annotations transform together. Free text, schedules and grids stay in place.");
        var operation=Choice("Transform",["Rotate 90°","Rotate 180°","Rotate 270°","Mirror across vertical axis","Mirror across horizontal axis","Rotate by entered angle"]);
        var angle=TextField("Angle (degrees, −360 to 360)","30");angle.IsEnabled=false;operation.SelectionChanged+=(_,_)=>angle.IsEnabled=operation.SelectedIndex==(int)AssemblyTransform.RotateArbitrary;
        Message("Entered-angle rotation rounds world coordinates to six decimal inches. Member stations and entered end dimensions are retained. Columns still require destination grid/construction intersections; use reference-system rotation to turn their grid together.");
        var copy=Check("Create a copy with temporary piece marks",true);
        var px=TextField("Pivot X","0\""); var py=TextField("Pivot Y","0\"");
        var dx=TextField("Translation X after transform","0\""); var dy=TextField("Translation Y after transform","0\"");
        var connected=Check("Include all connected members and linked dimensions / bridging",true);
        var detach=Check("Detach grid links on transformed members; keep the grids in place");
        PreviewOperation(()=>w.PreviewAssemblyTransform(ids,new((AssemblyTransform)operation.SelectedIndex,new(Length.Parse(px.Text),Length.Parse(py.Text)),new(Length.Parse(dx.Text),Length.Parse(dy.Text)),operation.SelectedIndex==(int)AssemblyTransform.RotateArbitrary?decimal.Parse(angle.Text,CultureInfo.InvariantCulture):0),copy.IsChecked==true,connected.IsChecked==true,detach.IsChecked==true),
            p=> {w.ApplyDetailing(p); changed(p.NewIds);});
    }
}
public sealed class ReverseEndsDialog : DetailingOperationDialog
{
    public ReverseEndsDialog(ProjectWorkspace w,ImmutableArray<Guid> ids,Action changed):base("Reverse joist start / end",800,530)
    {
        Message("Reverse the direction of selected placed joists while retaining their physical end conditions. Left/right values, template revisions and follow policies swap. Bridging and labels stay at the same physical positions. Review and re-mark asymmetric definitions after applying.");
        PreviewOperation(()=>w.PreviewReverseJoistEnds(ids),p=> {w.ApplyDetailing(p); changed();});
    }
}
public sealed class BridgingRowsDialog : DetailingOperationDialog
{
    public BridgingRowsDialog(ProjectWorkspace w,ImmutableArray<Guid> ids,Action changed):base("Place linked bridging rows",800,850)
    {
        var reference=w.Project.Joists.FirstOrDefault(j=>!ids.IsEmpty && j.Id==ids[0]);
        Message($"{ids.Length} selected joists. Enter run stations from {reference?.PieceMark ?? "the first selected joist"}'s start bearing. Individual stations account for reversed joists. Material, top/bottom plane and scheduled quantity are entered explicitly; this tool does not choose structural spacing or sizes.");
        var kinds=new[] {AnnotationKind.HorizontalBridging,AnnotationKind.CrossBridging,AnnotationKind.UpliftBridging};
        var kind=Choice("Category",kinds.Cast<object>().ToArray()); var plane=Choice("Plane",Enum.GetValues<BridgingPlane>().Cast<object>().ToArray());
        var tag=TextField("Tag / prefix","BR"); var material=TextField("Material / specification",""); var division=TextField("Division","01");
        var qty=TextField("Scheduled quantity per row","1"); var first=TextField("First station from joist start","10'");
        var spacing=TextField("Row spacing","10'"); var count=TextField("Number of rows","1");
        PreviewOperation(()=>w.PreviewBridgingRows(ids,(AnnotationKind)kind.SelectedItem,(BridgingPlane)plane.SelectedItem,tag.Text,material.Text,division.Text,
            int.Parse(qty.Text,CultureInfo.InvariantCulture),Length.Parse(first.Text),Length.Parse(spacing.Text),int.Parse(count.Text,CultureInfo.InvariantCulture)),p=> {w.ApplyDetailing(p); changed();});
    }
}
public sealed class LinkedBridgingDialog : DetailingOperationDialog
{
    public LinkedBridgingDialog(ProjectWorkspace w,DrawingAnnotation row,Action changed):base("Edit linked bridging row",800,850)
    {
        Message("Each station is measured from that joist's current start bearing. Geometry updates with the joists. Changing category, plane or material preserves the anchors. Detach converts the current row to a free drafting line.");
        var kinds=new[] {AnnotationKind.HorizontalBridging,AnnotationKind.CrossBridging,AnnotationKind.UpliftBridging};
        var kind=Choice("Category",kinds.Cast<object>().ToArray(),Array.IndexOf(kinds,row.Kind));
        kind.IsEnabled=row.BridgingStyle is null;
        var plane=Choice("Plane",Enum.GetValues<BridgingPlane>().Cast<object>().ToArray(),(int)row.BridgingPlane);
        var tag=TextField("Tag",row.Text); var material=TextField("Material",row.Material); var division=TextField("Division",row.Division);
        var qty=TextField("Scheduled quantity",row.Quantity.ToString(CultureInfo.InvariantCulture));
        var stations=row.Members.Select((id,i)=>TextField(w.Project.Joists.Single(j=>j.Id==id).PieceMark+" — station from start",row.BridgingStations[i].ToArchitecturalExact())).ToArray();
        var detach=Check("Detach member links and retain the current row as a free line");
        PreviewOperation(()=>
        {
            if(!w.Project.Annotations.Contains(row)) throw new ArgumentException("The row changed. Reopen its editor.");
            var next=row with {Kind=(AnnotationKind)kind.SelectedItem,BridgingPlane=(BridgingPlane)plane.SelectedItem,Text=tag.Text.Trim(),Material=material.Text.Trim(),Division=division.Text.Trim(),Quantity=int.Parse(qty.Text,CultureInfo.InvariantCulture),BridgingStations=stations.Select(s=>Length.Parse(s.Text)).ToImmutableArray()};
            var points=BridgingDrawing.DirectedPoints(w.Project,next);
            if(detach.IsChecked==true) next=next with {Members=[],BridgingStations=[],Start=points[0],End=points[^1],BridgingStyle=next.BridgingStyle is {} style?style with {AffectsPieceMarks=false}:null};
            var result=w.Project with {Annotations=w.Project.Annotations.Replace(row,next)}; result.Validate();
            return new(w.Project,result,$"Update {row.Text}: {next.Quantity} scheduled items; {(next.IsLinkedBridging?"keep member links":"detach to free drafting line")}. No structural validation is performed.",[]);
        },p=> {w.ApplyDetailing(p); changed();});
    }
}
