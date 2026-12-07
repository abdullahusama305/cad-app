using System.Globalization;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;
public sealed class SeatConnectionDraft
{
    public string Length {get;set;}="";
    public string Width {get;set;}="";
    public string Thickness {get;set;}="";
    public string BearingLength {get;set;}="";
    public string DetailReference {get;set;}="";
    public string Notes {get;set;}="";
    public bool HasBolts {get;set;}
    public string Rows {get;set;}="1";
    public string Columns {get;set;}="2";
    public string FirstX {get;set;}="";
    public string FirstY {get;set;}="";
    public string Pitch {get;set;}="0\"";
    public string Gauge {get;set;}="";
    public string BoltDiameter {get;set;}="";
    public string HoleWidth {get;set;}="";
    public string HoleLength {get;set;}="";
    public ConnectionHoleShape Shape {get;set;}
    public string BoltGrade {get;set;}="";
    public InstallationLocation BoltInstallation {get;set;}=InstallationLocation.Field;
    public bool HasWeld {get;set;}
    public string WeldLeg {get;set;}="";
    public string WeldLength {get;set;}="";
    public FilletWeldSides WeldSides {get;set;}=FilletWeldSides.Both;
    public string Electrode {get;set;}="";
    public InstallationLocation WeldInstallation {get;set;}=InstallationLocation.Field;
    public static SeatConnectionDraft From(SeatConnection? c)
    {
        if(c is null) return new();
        string L(Length? n)=>n?.ToArchitecturalExact() ?? "";
        var d=new SeatConnectionDraft {Length=L(c.Length),Width=L(c.Width),Thickness=L(c.Thickness),BearingLength=L(c.BearingLength),DetailReference=c.DetailReference,Notes=c.Notes};
        if(c.Bolts is {} b) {d.HasBolts=true; d.Rows=b.Rows.ToString(CultureInfo.InvariantCulture); d.Columns=b.Columns.ToString(CultureInfo.InvariantCulture); d.FirstX=L(b.FirstX); d.FirstY=L(b.FirstY); d.Pitch=L(b.Pitch); d.Gauge=L(b.Gauge); d.BoltDiameter=L(b.BoltDiameter); d.HoleWidth=L(b.HoleWidth); d.HoleLength=L(b.HoleLength); d.Shape=b.Shape; d.BoltGrade=b.BoltGrade; d.BoltInstallation=b.Installation;}
        if(c.Weld is {} w) {d.HasWeld=true; d.WeldLeg=L(w.Leg); d.WeldLength=L(w.LengthPerSide); d.WeldSides=w.Sides; d.Electrode=w.Electrode; d.WeldInstallation=w.Installation;}
        return d;
    }
    public SeatConnection ToConnection()
    {
        Length L(string text)=>Core.Length.Parse(text);
        Length? Optional(string text)=>string.IsNullOrWhiteSpace(text)?null:L(text);
        int Count(string text)=>int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out var count)?count:throw new FormatException("Bolt row/column counts must be whole numbers.");
        var c=new SeatConnection(L(Length),L(Width),Optional(Thickness),Optional(BearingLength),
            HasBolts?new(Count(Rows),Count(Columns),L(FirstX),L(FirstY),L(Pitch),L(Gauge),L(BoltDiameter),L(HoleWidth),Shape==ConnectionHoleShape.Round?L(HoleWidth):L(HoleLength),Shape,BoltGrade.Trim(),BoltInstallation):null,
            HasWeld?new(L(WeldLeg),L(WeldLength),WeldSides,Electrode.Trim(),WeldInstallation):null,DetailReference.Trim(),Notes.Trim());
        c.Validate(); return c;
    }
}
