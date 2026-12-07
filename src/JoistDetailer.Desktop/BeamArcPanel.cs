using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

internal sealed class ReferencePointPanel : StackPanel
{
    private sealed record Choice(string Name,ReferenceSystem? Reference=null);
    private readonly ComboBox reference=new(){DisplayMemberPath="Name"};
    private readonly TextBox x=new(),y=new();
    private readonly TextBlock error=new(){TextWrapping=TextWrapping.Wrap};
    private Choice previous;private bool loading;
    public event Action? Changed;
    internal ReferencePointPanel(ProjectSnapshot project,PlanPoint point,Guid? preferredReference=null)
    {
        var choices=new[]{new Choice("Global")}.Concat(project.ReferenceSystems.Select(s=>new Choice(s.Name,s))).ToArray();previous=choices.FirstOrDefault(c=>c.Reference?.Id==preferredReference)??choices[0];
        reference.ItemsSource=choices;reference.SelectedItem=previous;var initial=FromWorld(point,previous);x.Text=initial.X.ToArchitecturalExact();y.Text=initial.Y.ToArchitecturalExact();
        BeamPropertiesDialog.Row(this,"Reference system:",reference,112);BeamPropertiesDialog.Row(this,"X:",x,112);BeamPropertiesDialog.Row(this,"Y:",y,112);Children.Add(error);
        reference.SelectionChanged+=(_,_)=>
        {
            if(loading)return;loading=true;
            try{var world=ToWorld(new(Length.Parse(x.Text),Length.Parse(y.Text)),previous);var next=(Choice)reference.SelectedItem;var at=FromWorld(world,next);x.Text=at.X.ToArchitecturalExact();y.Text=at.Y.ToArchitecturalExact();previous=next;error.Text="";}
            catch(Exception ex)when(MainWindow.IsUserError(ex)){reference.SelectedItem=previous;error.Text=ex.Message;}
            finally{loading=false;}Changed?.Invoke();
        };
        x.TextChanged+=(_,_)=>{if(!loading)Changed?.Invoke();};y.TextChanged+=(_,_)=>{if(!loading)Changed?.Invoke();};
        Children.Add(new TextBlock{Text="Reference coordinates are exact offsets from the selected origin along global X/Y.",TextWrapping=TextWrapping.Wrap,Foreground=System.Windows.Media.Brushes.DimGray});
    }
    private static PlanPoint ToWorld(PlanPoint p,Choice c)=>PositionEntry.ToWorld(p,c.Reference is null?PositionCoordinates.Global:PositionCoordinates.ReferenceSystem,c.Reference);
    private static PlanPoint FromWorld(PlanPoint p,Choice c)=>PositionEntry.FromWorld(p,c.Reference is null?PositionCoordinates.Global:PositionCoordinates.ReferenceSystem,c.Reference);
    internal PlanPoint Read()=>ToWorld(new(Length.Parse(x.Text),Length.Parse(y.Text)),(Choice)reference.SelectedItem);
}

internal sealed class BeamArcPanel : StackPanel
{
    private readonly ReferencePointPanel center;
    private readonly TextBox radius=new(),start=new(),end=new();
    private readonly ComboBox direction=new(){ItemsSource=new[]{"Counterclockwise","Clockwise"}};
    public event Action? Changed;
    internal BeamArcPanel(ProjectSnapshot project,CircularArc curve,Guid? reference=null)
    {
        center=new(project,curve.Center,reference);Children.Add(new GroupBox{Header="Center point",Content=center});
        radius.Text=curve.Radius.ToArchitecturalExact();start.Text=N(curve.StartAngleDegrees);end.Text=N(Normalize(curve.StartAngleDegrees+curve.SweepDegrees));direction.SelectedIndex=curve.SweepDegrees<0?1:0;
        BeamPropertiesDialog.Row(this,"Radius:",radius,112);BeamPropertiesDialog.Row(this,"Start angle °:",start,112);BeamPropertiesDialog.Row(this,"End angle °:",end,112);BeamPropertiesDialog.Row(this,"Direction:",direction,112);
        center.Changed+=()=>Changed?.Invoke();foreach(var field in new[]{radius,start,end})field.TextChanged+=(_,_)=>Changed?.Invoke();direction.SelectionChanged+=(_,_)=>Changed?.Invoke();
    }
    private static string N(decimal value)=>value.ToString(CultureInfo.InvariantCulture);
    private static decimal Normalize(decimal angle)=>(angle%360m+360m)%360m;
    internal CircularArc Read()
    {
        var first=Normalize(decimal.Parse(start.Text,CultureInfo.InvariantCulture));var last=Normalize(decimal.Parse(end.Text,CultureInfo.InvariantCulture));
        var sweep=direction.SelectedIndex==0?Normalize(last-first):-Normalize(first-last);
        if(sweep==0)throw new ArgumentException("An arched support needs distinct start and end angles; use separate arcs for a closed perimeter.");
        var arc=new CircularArc(center.Read(),Length.Parse(radius.Text),first,sweep);arc.Validate();return arc;
    }
}

internal sealed class BeamToArcDialog : OperationDialog
{
    public SupportElement? Result {get;private set;}
    internal BeamToArcDialog(ProjectSnapshot project,SupportElement beam,Guid? reference):base("Convert To Arc",570,500)
    {
        Message("Enter a point on the desired arc between the retained support ends. The point must not be collinear with the ends. Center, radius and sweep are derived from the three points; this is drafting geometry, not curved-member design.");
        var point=new ReferencePointPanel(project,new(new((beam.Start.X.Inches+beam.End.X.Inches)/2),new((beam.Start.Y.Inches+beam.End.Y.Inches)/2)),reference);Fields.Children.Add(new GroupBox{Header="Point on Arc",Content=point});var preview=Message("");
        SupportElement Read()=>CurvedSupports.ConvertThrough(beam,point.Read());
        void Refresh(){try{var next=Read();preview.Text=$"Radius {next.Curve!.Radius.ToArchitecturalExact()} · Sweep {next.Curve.SweepDegrees:0.######}° · Arc length {CurvedSupports.Length(next).ToArchitecturalExact()}";Error.Text="";Accept.IsEnabled=true;}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;preview.Text="Enter a noncollinear point on the arc.";Accept.IsEnabled=false;}}
        point.Changed+=Refresh;Accept.Content="Preview conversion";Accept.Click+=(_,_)=>Commit(()=>Result=Read());Refresh();
    }
}
