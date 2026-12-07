using System.Windows;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class PrimitiveDialog : OperationDialog
{
    public PrimitiveDialog(ProjectWorkspace w,DrawingAnnotation item,Action changed):base(DraftPrimitives.Name(item.Kind),420,item.Kind==AnnotationKind.DraftPoint?420:510)
    {
        MinWidth=360;Width=420;
        if(item.Kind==AnnotationKind.DraftEllipse){BuildEllipse(w,item,changed);return;}
        if(item.Kind==AnnotationKind.DraftRectangle)Height=650;
        var corners=item.Kind==AnnotationKind.DraftRectangle?DraftShapes.RectangleCorners(item):[item.Start,item.End];var first=corners[0];var opposite=corners[item.Kind==AnnotationKind.DraftRectangle?2:1];
        Message(item.Kind==AnnotationKind.DraftPoint?"Reference point (dot)":"Exact endpoints / opposite corners");
        var x=TextField("X",first.X.ToArchitecturalExact());var y=TextField("Y",first.Y.ToArchitecturalExact());
        var ex=item.Kind!=AnnotationKind.DraftPoint?TextField("End X",opposite.X.ToArchitecturalExact()):null;
        var ey=item.Kind!=AnnotationKind.DraftPoint?TextField("End Y",opposite.Y.ToArchitecturalExact()):null;
        var diameter=item.Kind==AnnotationKind.DraftPoint?TextField("Dot diameter",item.PointDiameter.ToArchitecturalExact()):null;
        var closed=new System.Windows.Controls.CheckBox{Content="Closed",IsChecked=item.DraftClosed,IsEnabled=item.Kind==AnnotationKind.DraftLine&&!item.DraftIntermediatePoints.IsEmpty};if(item.Kind==AnnotationKind.DraftLine)Fields.Children.Add(closed);
        var pivot=item.Kind==AnnotationKind.DraftRectangle?Choice("Rotation — Point",new object[]{"Center","First corner","Opposite corner"}):null;
        var angle=item.Kind==AnnotationKind.DraftRectangle?TextField("Angle (degrees)",item.DraftRotationDegrees.ToString(System.Globalization.CultureInfo.InvariantCulture)):null;
        var layer=Choice("Layer",w.Project.Settings.Layers.Select(l=>(object)l.Name).ToArray());layer.SelectedItem=item.Layer;
        Message("Drawing geometry only. Select its center grip to move, or an endpoint/corner grip to resize.");
        Accept.Click+=(_,_)=>Commit(()=>
        {
            var start=new PlanPoint(Length.Parse(x.Text),Length.Parse(y.Text));
            var next=item with {Start=start,End=ex is null?start:new(Length.Parse(ex.Text),Length.Parse(ey!.Text)),PointDiameter=diameter is null?item.PointDiameter:Length.Parse(diameter.Text),DraftClosed=closed.IsChecked==true,DraftLayer=(string?)layer.SelectedItem??item.Layer};
            if(item.Kind==AnnotationKind.DraftRectangle){next=DraftShapes.RectangleFromCorners(item,next.Start,next.End) with {DraftLayer=next.DraftLayer};var points=DraftShapes.RectangleCorners(next);var about=pivot!.SelectedIndex switch {1=>points[0],2=>points[2],_=>DraftShapes.Center(next)};var degrees=decimal.Parse(angle!.Text,System.Globalization.CultureInfo.InvariantCulture);if(degrees is <-360 or >360)throw new ArgumentException("Use an angle from -360 to 360 degrees.");next=DraftShapes.RotateRectangle(next,PlanTransform.Normalize(degrees)-next.DraftRotationDegrees,about);}
            w.ApplyDraftPrimitive(w.Project,next);changed();
        });
    }
    private sealed record CoordinateChoice(string Name,ReferenceSystem? System)
    { public PlanTransform Frame=>System is null?PlanTransform.Identity:DraftShapes.CoordinateFrame(System);public override string ToString()=>Name; }
    private void BuildEllipse(ProjectWorkspace w,DrawingAnnotation item,Action changed)
    {
        Title="Ellipse";Height=610;var source=w.Project;var ellipse=DraftPrimitives.Geometry(item).Ellipses.Single();
        var layer=Choice("Layer",source.Settings.Layers.Select(l=>(object)l.Name).ToArray());layer.SelectedItem=item.Layer;
        Heading("Center point");var choices=new[]{new CoordinateChoice("Global",null)}.Concat(source.ReferenceSystems.Select(r=>new CoordinateChoice(r.Name,r))).ToArray();
        var reference=Choice("Reference System",choices.Cast<object>().ToArray());var frame=PlanTransform.Identity;
        var x=TextField("X",ellipse.Center.X.ToArchitecturalExact());var y=TextField("Y",ellipse.Center.Y.ToArchitecturalExact());
        reference.SelectionChanged+=(_,_)=>{try{var global=frame.Apply(new(Length.Parse(x.Text),Length.Parse(y.Text)));var next=((CoordinateChoice)reference.SelectedItem).Frame;var local=GridGeometry.Round(next.Inverse(global));frame=next;x.Text=local.X.ToArchitecturalExact();y.Text=local.Y.ToArchitecturalExact();Error.Text="";}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};
        Heading("Ray / radius");var vertical=TextField("Vertical",ellipse.RadiusY.ToArchitecturalExact());var horizontal=TextField("Horizontal",ellipse.RadiusX.ToArchitecturalExact());
        Message("Hold Shift while placing the second corner to make a circle. Center coordinates can be entered in a common reference-system frame; geometry stays independent of framing.");
        Accept.Click+=(_,_)=>Commit(()=>{var selected=((CoordinateChoice)reference.SelectedItem).Frame;var center=GridGeometry.Round(selected.Apply(new(Length.Parse(x.Text),Length.Parse(y.Text))));var next=DraftShapes.Ellipse(item,center,Length.Parse(horizontal.Text),Length.Parse(vertical.Text)) with {DraftLayer=(string?)layer.SelectedItem??item.Layer};w.ApplyDraftPrimitive(source,next);changed();});
    }
}
public partial class MainWindow
{
    private void StartPrimitive(object sender,RoutedEventArgs e)=>TryAction(()=>
    {var kind=Enum.Parse<AnnotationKind>((string)((System.Windows.FrameworkElement)sender).Tag);SelectViewportTool(sender,e);GridPreview.BeginPrimitive(kind);});
    private void OnPrimitivePlaced(object? sender,DraftPrimitiveEventArgs e)
    {
        var success=false;
        TryAction(()=>{workspace.ApplyDraftPrimitive(e.Source,e.Item);Refresh(DraftPrimitives.Name(e.Item.Kind)+" placed. Esc finishes; Undo removes the last segment/item.");GridPreview.BeginPrimitive(e.Repeat,e.Item.Kind==AnnotationKind.DraftLine?workspace.Project.Annotations.Single(a=>a.Id==e.Item.Id):null);success=true;});
        if(!success)GridPreview.CancelTransientInteraction();
    }
    private void CopyPrimitive()
    {
        if(GridPreview.SelectedAnnotationId is not {} id)return;
        new AnnotationCopyDialog(workspace,id,()=>Refresh("Drawing item copied. Undo removes the copy.")){Owner=this}.ShowDialog();
    }
    private void LoadDraftingStudy(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        if(!ConfirmSave())return;
        AdoptWorkspace(ProjectWorkspace.FromSample(ProjectStorage.Load(System.IO.Path.Combine(AppContext.BaseDirectory,"Samples","alignment-drafting-demo.joist.json"))));
        ActivatePlan("Drafting");Refresh("Drafting study: Ctrl+Shift+click grids or dimensions, reference last; choose an alignment. Drafting tools are in Tools and the second toolbar.");GridPreview.ZoomExtents();
    });
}
