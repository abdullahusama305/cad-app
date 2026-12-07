namespace JoistDetailer.Core;

/// <summary>Entered beam drafting properties. No implied stud capacity, fabrication or elevation attachment rule.</summary>
public enum BeamOrientation { Unspecified, Near, Far, Top, Bottom }
public enum BeamStudGlyph { Legacy, Circle, Cross, CircleCross, Tick, None }
public sealed record BeamDetail(Length? Gauge=null,int? Studs=null,BeamOrientation Orientation=BeamOrientation.Unspecified,Length? LeftLevel=null,Length? RightLevel=null,bool InvertHssDimensions=false,Length? StudSpacing=null,string? StudSymbol=null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public BeamStudGlyph StudGlyph {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Length? StudSymbolRadius {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BeamStudLayout? StudLayout {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BeamLevelReference? LeftLevelReference {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BeamLevelReference? RightLevelReference {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public decimal? DrawnLengthPercent {get;init;}
    public void Validate()
    {
        StudLayout?.Validate();
        if(!Enum.IsDefined(StudGlyph) || StudSymbolRadius is {Inches:<.125m or >120})throw new ArgumentException("Choose a known stud glyph and a symbol radius from 1/8 to 120 inches.");
        if(DrawnLengthPercent is {} percent && (percent is <=0 or >100 || decimal.Round(percent,3)!=percent))throw new ArgumentException("Drawn length must be greater than 0% and at most 100%, with up to three decimal places.");
        if(Gauge is {Inches:<0} || Studs is <0 or >100000 || !Enum.IsDefined(Orientation) || StudSpacing is {Inches:<=0} || StudSymbol is not null && (StudSymbol.Length>40 || StudSymbol.Any(char.IsControl)))
            throw new ArgumentException("Use a nonnegative gauge/stud quantity, known orientation, positive stud spacing and a symbol of at most 40 characters.");
    }
}
