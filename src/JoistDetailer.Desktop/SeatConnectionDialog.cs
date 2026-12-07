using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public sealed class SeatConnectionDialog : OperationDialog
{
    public SeatConnectionDialog(SeatConnection? original,Action<SeatConnection?> apply) : base("Seat and connection details",800,900)
    {
        var draft=SeatConnectionDraft.From(original);
        Message("Enter the specified connection. Dimensions are local: X from the outer seat end into the member; Y from the near side across its width. This editor checks drawing geometry, not bolt/weld strength, code edge distances or support compatibility. The legacy SH field remains separate.");
        var clear=new CheckBox {Content="Clear this connection record",Margin=new(0,4,0,10)}; Fields.Children.Add(clear);
        var length=TextField("Seat / plate length (X)",draft.Length); var width=TextField("Width (Y)",draft.Width);
        var thickness=TextField("Thickness (blank = unknown)",draft.Thickness); var bearing=TextField("Actual bearing length (optional)",draft.BearingLength);
        var reference=TextField("Detail / drawing reference",draft.DetailReference);
        Heading("Bolt pattern"); var bolts=new CheckBox {Content="Specify bolts and holes",IsChecked=draft.HasBolts}; Fields.Children.Add(bolts);
        var rows=TextField("Rows along X (1–20)",draft.Rows); var columns=TextField("Columns across Y (1–20; maximum 100 bolts)",draft.Columns);
        var x=TextField("First hole center X from outer end",draft.FirstX); var y=TextField("First hole center Y from near side",draft.FirstY);
        var pitch=TextField("Pitch between rows (0 for one row)",draft.Pitch); var gauge=TextField("Gauge between columns (0 for one column)",draft.Gauge);
        var diameter=TextField("Bolt diameter",draft.BoltDiameter); var grade=TextField("Bolt grade / specification",draft.BoltGrade);
        var shape=Choice("Hole shape",Enum.GetValues<ConnectionHoleShape>().Cast<object>().ToArray(),(int)draft.Shape);
        var holeWidth=TextField("Hole diameter / slot width",draft.HoleWidth); var holeLength=TextField("Overall slot length (round holes use diameter)",draft.HoleLength);
        var boltLocation=Choice("Bolt installation",Enum.GetValues<InstallationLocation>().Cast<object>().ToArray(),(int)draft.BoltInstallation);
        Heading("Longitudinal fillet welds"); var weld=new CheckBox {Content="Specify fillet welds",IsChecked=draft.HasWeld}; Fields.Children.Add(weld);
        var leg=TextField("Fillet leg",draft.WeldLeg); var weldLength=TextField("Length on each selected side (centered along X)",draft.WeldLength);
        var sides=Choice("Side(s)",Enum.GetValues<FilletWeldSides>().Cast<object>().ToArray(),(int)draft.WeldSides);
        var electrode=TextField("Electrode / specification",draft.Electrode);
        var weldLocation=Choice("Weld installation",Enum.GetValues<InstallationLocation>().Cast<object>().ToArray(),(int)draft.WeldInstallation);
        var notes=TextField("Connection notes",draft.Notes); notes.AcceptsReturn=true; notes.Height=65;
        var preview=Message("");
        void Enabled()
        {
            foreach(var box in new Control[] {rows,columns,x,y,pitch,gauge,diameter,grade,shape,holeWidth,holeLength,boltLocation}) box.IsEnabled=bolts.IsChecked==true;
            holeLength.IsEnabled=bolts.IsChecked==true && shape.SelectedIndex!=0;
            foreach(var box in new Control[] {leg,weldLength,sides,electrode,weldLocation}) box.IsEnabled=weld.IsChecked==true;
        }
        SeatConnection? Read()
        {
            if(clear.IsChecked==true) return null;
            draft.Length=length.Text; draft.Width=width.Text; draft.Thickness=thickness.Text; draft.BearingLength=bearing.Text; draft.DetailReference=reference.Text; draft.Notes=notes.Text;
            draft.HasBolts=bolts.IsChecked==true; draft.Rows=rows.Text; draft.Columns=columns.Text; draft.FirstX=x.Text; draft.FirstY=y.Text; draft.Pitch=pitch.Text; draft.Gauge=gauge.Text;
            draft.BoltDiameter=diameter.Text; draft.BoltGrade=grade.Text; draft.Shape=(ConnectionHoleShape)shape.SelectedItem; draft.HoleWidth=holeWidth.Text; draft.HoleLength=holeLength.Text; draft.BoltInstallation=(InstallationLocation)boltLocation.SelectedItem;
            draft.HasWeld=weld.IsChecked==true; draft.WeldLeg=leg.Text; draft.WeldLength=weldLength.Text; draft.WeldSides=(FilletWeldSides)sides.SelectedItem; draft.Electrode=electrode.Text; draft.WeldInstallation=(InstallationLocation)weldLocation.SelectedItem;
            return draft.ToConnection();
        }
        var check=new Button {Content="Check geometry and quantities",HorizontalAlignment=HorizontalAlignment.Left}; Fields.Children.Add(check);
        check.Click+=(_,_)=> {try {var c=Read(); preview.Text=c is null?"Connection will be cleared.":SeatConnections.Summary(c)+"\nHole centers: "+string.Join("; ",c.Bolts?.Centers().Select(p=>$"({p.X.ToArchitecturalExact()}, {p.Y.ToArchitecturalExact()})") ?? []);} catch(Exception e) when(MainWindow.IsUserError(e)) {preview.Text=e.Message;}};
        bolts.Checked+=(_,_)=>Enabled(); bolts.Unchecked+=(_,_)=>Enabled(); weld.Checked+=(_,_)=>Enabled(); weld.Unchecked+=(_,_)=>Enabled(); shape.SelectionChanged+=(_,_)=>Enabled(); Enabled();
        Accept.Click+=(_,_)=>Commit(()=>apply(Read()));
    }
}
public sealed class ConnectionBatchDialog : DetailingOperationDialog
{
    public ConnectionBatchDialog(ProjectWorkspace w,Guid[] ids,Action changed) : base("Update seat / connection details",820,650)
    {
        Message($"Update {ids.Length} selected members. A complete connection record is copied to the chosen ends; other end values remain. Joist ends detach from templates. Use the template library to keep following a revisioned detail.");
        var left=Check("Start ends",true); var right=Check("End ends",false); var clear=Check("Clear selected connection records",false);
        SeatConnection? record=SeatConnections.Ends(w.Project).FirstOrDefault(e=>ids.Contains(e.Id) && e.Left).End?.Connection;
        var summary=Message(record is null?"Define a connection before applying.":SeatConnections.Summary(record));
        var editor=new Button {Content="Edit connection to apply…",HorizontalAlignment=HorizontalAlignment.Left}; Fields.Children.Add(editor);
        editor.Click+=(_,_)=>new SeatConnectionDialog(record,c=> {record=c; summary.Text=c is null?"Connection cleared in editor. Check Clear to apply removal.":SeatConnections.Summary(c);}) {Owner=this}.ShowDialog();
        PreviewOperation(()=>w.PreviewConnections(ids,left.IsChecked==true,right.IsChecked==true,clear.IsChecked==true?null:record ?? throw new ArgumentException("Define a connection or choose Clear.")),p=> {w.ApplyDetailing(p);changed();});
    }
}
public sealed class SeatDepthReferenceDialog : DetailingOperationDialog
{
    public SeatDepthReferenceDialog(ProjectWorkspace w,Guid[] ids,Action changed) : base("Published seat-depth reference",850,720)
    {
        Message("Uses SJI 2020 references with explicit limits. Enter numeric rise first, including 0 for level. A reference depth does not verify the actual seat, bolt/weld design, support fit or clearances. The preview lists the source for every changed end.");
        var rule=Choice("Reference condition",new object[] {"Special reaction position — Table 5.4-3","K-Series sloped standard nonextended ends — Table 2.2-2"});
        var rp=TextField("RP from wall face / leading support edge to reaction location (special-reaction rule)","");
        var confirm=Check("I have specified the standard 4-inch K end condition without top-chord extensions",false);
        var left=Check("Start ends",true); var right=Check("End ends",true); var replace=Check("Replace existing bearing depths",false);
        Message("Special-reaction equations exclude the high end of a sloped member. The K sloped preview covers 3/8–6 in/ft, zero recorded extensions and no skew. Combined conditions require a supplied manufacturer detail. Applied references become stale when relevant geometry changes.");
        void Update() {rp.IsEnabled=rule.SelectedIndex==0;confirm.IsEnabled=rule.SelectedIndex==1;} rule.SelectionChanged+=(_,_)=>Update();Update();
        PreviewOperation(()=>w.PreviewSeatDepthReferences(ids,left.IsChecked==true,right.IsChecked==true,new((SeatDepthRule)rule.SelectedIndex,rule.SelectedIndex==0?Length.Parse(rp.Text):null,confirm.IsChecked==true),replace.IsChecked==true),p=> {w.ApplyDetailing(p);changed();});
    }
}
