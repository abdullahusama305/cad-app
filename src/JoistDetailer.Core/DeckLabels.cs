namespace JoistDetailer.Core;

public sealed record DeckLabelData(string DeckType,Length Length,int Quantity,string BundleNumber,string Mark)
{
    public bool UseAtAbbreviation {get;init;}
    public bool ShowGauge {get;init;}
    public string Gauge {get;init;}="";
    public bool Visible {get;init;}=true;
    public Guid? BundleId {get;init;}
}
/// <summary>V13-intro@1:55 manual deck-label fields. Text layout is an explicit rebuild policy.</summary>
public static class DeckLabels
{
    public static DeckLabelData Resolve(ProjectSnapshot p,DeckLabelData label)
    {
        if(label.BundleId is not {} id)return label;
        var linked=DeckSchedules.FindBundle(p,id)??throw new ArgumentException("This label references a missing deck bundle. Unlink or remove the label before deleting the bundle.");
        return label with {DeckType=linked.Page.Product,Length=linked.Bundle.Length,Quantity=linked.Bundle.Quantity,BundleNumber=linked.Bundle.BundleNumber,Mark=linked.Bundle.Mark};
    }
    public static void Validate(ProjectSnapshot p,DrawingAnnotation a)
    {
        if(a.Kind!=AnnotationKind.ManualDeckLabel || a.DeckLabel is null || !a.Members.IsEmpty || !a.DetailAnchors.IsEmpty || !a.DimensionLineReferences.IsEmpty || !a.BridgingStations.IsEmpty || a.Quantity!=1 || a.WeightPounds is not null || a.DetailTextHeight.Inches is <1 or >120)throw new ArgumentException("A manual deck label needs its entered data, one label instance and 1–120 inch text.");
        var d=Resolve(p,a.DeckLabel);
        if(string.IsNullOrWhiteSpace(d.DeckType)||d.Length.Inches<=0 || d.Quantity is <1 or >1000000)throw new ArgumentException("Enter deck type, positive sheet length and 1–1,000,000 sheets.");
        foreach(var value in new[]{d.DeckType,d.BundleNumber,d.Mark,d.Gauge})if(value is null || value.Length>200 || value.Any(char.IsControl))throw new ArgumentException("Deck label fields must have at most 200 characters without line breaks.");
        if(d.ShowGauge && string.IsNullOrWhiteSpace(d.Gauge))throw new ArgumentException("Enter a gage to display; it is not inferred from a product name.");
    }
    public static string Text(ProjectSnapshot p,DeckLabelData input)
    {
        var d=Resolve(p,input);var rows=new[]{d.DeckType+(d.ShowGauge?" / "+d.Gauge+" GA":""),$"{d.Quantity} {(d.UseAtAbbreviation?"@":"PCS")} {d.Length.ToArchitecturalExact()}",string.Join(" / ",new[]{d.BundleNumber.Length>0?"Bundle "+d.BundleNumber:"",d.Mark.Length>0?"Mark "+d.Mark:""}.Where(s=>s.Length>0))};
        return string.Join("\n",rows.Where(s=>s.Length>0));
    }
    public static AnnotationGeometry Geometry(ProjectSnapshot p,DrawingAnnotation a)
    {
        var d=a.DeckLabel??throw new ArgumentException("Enter deck-label data.");if(!d.Visible)return new([],[],[]);
        return new([],[new(a.Start,Text(p,d),a.TextRotationDegrees){TextHeight=a.DetailTextHeight,Style=new(){Height=a.DetailTextHeight,Layer="TEXT"}}],[]);
    }
}
