using System.Globalization;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;

public sealed class ArcRadiusDialog : OperationDialog
{
    public CircularArc? Result {get;private set;}
    public ArcRadiusDialog(PlanPoint first,PlanPoint last):base("Arc creation",430,400)
    {
        var radius=TextField("Radius",(JoistGeometry.Distance(first,last)*.5m).ToArchitecturalExact());
        var direction=Choice("Direction",new object[]{"Counterclockwise","Clockwise"});var sweep=Choice("Sweep",new object[]{"Minor arc","Major arc"});
        Message("The radius must be at least half the endpoint distance. Direction and sweep make the otherwise ambiguous choice explicit.");
        Accept.Click+=(_,_)=>Commit(()=>Result=CircularArc.FromRadius(first,last,Length.Parse(radius.Text),direction.SelectedIndex==1,sweep.SelectedIndex==1));
    }
}

public sealed class ArcPointDialog : OperationDialog
{
    public PlanPoint? Result {get;private set;}
    public ArcPointDialog(ProjectSnapshot p,PlanPoint initial):base("Convert To Arc — Point on Arc",450,430)
    {
        var reference=Choice("Reference System",new object[]{"Global"}.Concat(p.ReferenceSystems.Select(r=>(object)r.Name)).ToArray());var frame=PlanTransform.Identity;
        var x=TextField("X",initial.X.ToArchitecturalExact());var y=TextField("Y",initial.Y.ToArchitecturalExact());
        reference.SelectionChanged+=(_,_)=>{try{var world=frame.Apply(new(Length.Parse(x.Text),Length.Parse(y.Text)));var next=reference.SelectedIndex==0?PlanTransform.Identity:DraftShapes.CoordinateFrame(p.ReferenceSystems[reference.SelectedIndex-1]);var local=GridGeometry.Round(next.Inverse(world));frame=next;x.Text=local.X.ToArchitecturalExact();y.Text=local.Y.ToArchitecturalExact();Error.Text="";}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};
        Message("Enter a point on the desired arc, away from the straight chord. The existing endpoints are retained.");
        Accept.Click+=(_,_)=>Commit(()=>Result=GridGeometry.Round(frame.Apply(new(Length.Parse(x.Text),Length.Parse(y.Text)))));
    }
}

public sealed class ArcPropertiesDialog : OperationDialog
{
    public CircularArc? Result {get;private set;}
    public string? ResultLayer {get;private set;}
    public ArcPropertiesDialog(ProjectSnapshot p,CircularArc arc,string? initialLayer=null):base("Arc",480,600)
    {
        Heading("Center Point");var reference=Choice("Reference System",new object[]{"Global"}.Concat(p.ReferenceSystems.Select(r=>(object)r.Name)).ToArray());var frame=PlanTransform.Identity;
        var x=TextField("X",arc.Center.X.ToArchitecturalExact());var y=TextField("Y",arc.Center.Y.ToArchitecturalExact());
        reference.SelectionChanged+=(_,_)=>{try{var world=frame.Apply(new(Length.Parse(x.Text),Length.Parse(y.Text)));var next=reference.SelectedIndex==0?PlanTransform.Identity:DraftShapes.CoordinateFrame(p.ReferenceSystems[reference.SelectedIndex-1]);var local=GridGeometry.Round(next.Inverse(world));frame=next;x.Text=local.X.ToArchitecturalExact();y.Text=local.Y.ToArchitecturalExact();Error.Text="";}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};
        var radius=TextField("Ray / Radius",arc.Radius.ToArchitecturalExact());var start=TextField("Start Angle",arc.StartAngleDegrees.ToString(CultureInfo.InvariantCulture));var end=TextField("End Angle",PlanTransform.Normalize(arc.StartAngleDegrees+arc.SweepDegrees).ToString(CultureInfo.InvariantCulture));
        var direction=Choice("Direction",new object[]{"Counterclockwise","Clockwise"},arc.SweepDegrees<0?1:0);
        var layer=initialLayer is null?null:Choice("Layer",p.Settings.Layers.Select(l=>(object)l.Name).ToArray());if(layer is not null)layer.SelectedItem=initialLayer;
        Message("Angles are world directions in degrees. Equal start/end angles create a full circle. Editing geometry preserves object identity and is undoable.");
        Accept.Click+=(_,_)=>Commit(()=>{var a=decimal.Parse(start.Text,CultureInfo.InvariantCulture);var b=decimal.Parse(end.Text,CultureInfo.InvariantCulture);if(a is <-360 or >360 || b is <-360 or >360)throw new ArgumentException("Use angles from -360 through 360 degrees.");a=PlanTransform.Normalize(a);b=PlanTransform.Normalize(b);var span=direction.SelectedIndex==1?-PlanTransform.Normalize(a-b):PlanTransform.Normalize(b-a);if(span==0)span=direction.SelectedIndex==1?-360:360;var result=new CircularArc(GridGeometry.Round(frame.Apply(new(Length.Parse(x.Text),Length.Parse(y.Text)))),Length.Parse(radius.Text),a,span);result.Validate();Result=result;ResultLayer=layer?.SelectedItem as string;});
    }
}
