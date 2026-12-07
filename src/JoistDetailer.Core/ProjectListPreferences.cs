using System.Globalization;

namespace JoistDetailer.Core;

public enum ProjectListUnits { Imperial, Metric }
public sealed record ProjectListPreferences
{
    public ProjectListUnits Units {get;init;}
    public bool ListByDivision {get;init;}=true;
    public bool IncludeNotes {get;init;}=true;
    public void Validate() {if(!Enum.IsDefined(Units))throw new ArgumentException("Choose imperial or metric list units.");}
}

/// <summary>Drawing/list presentation rounding only. Exact member geometry and piece identity are retained.</summary>
public static class ProjectLengthDisplay
{
    public static string Format(Length? length,ProjectInformation information,bool metric=false)
    {
        if(length is null)return "----";
        var inches=length.Value.Inches;
        if(information.JoistLengthAccuracyDenominator is {} denominator)
        {
            if(!new[]{1,2,4,8,16,32,64}.Contains(denominator))throw new ArgumentException("Unsupported joist length accuracy.");
            inches=decimal.Round(inches*denominator,0,MidpointRounding.AwayFromZero)/denominator;
        }
        return metric?(inches*25.4m).ToString("G29",CultureInfo.InvariantCulture):new Length(inches).ToArchitecturalExact();
    }
}
