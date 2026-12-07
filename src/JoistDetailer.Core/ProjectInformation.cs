namespace JoistDetailer.Core;

public enum ProjectLoadBasis { Unspecified, ASD, LRFD }
public enum ProjectMarkDisplay { Erection, Design, System }

/// <summary>Recorded project header fields. Load basis does not imply a completed structural check.</summary>
public sealed record ProjectInformation
{
    public string ProjectNumber { get; init; } = "";
    public string Location { get; init; } = "";
    public string Customer { get; init; } = "";
    public string Architect { get; init; } = "";
    public string Engineer { get; init; } = "";
    public string DetailingOffice { get; init; } = "";
    public string OfficeAddress { get; init; } = "";
    public int AdditionalTitleBoxes { get; init; }
    public string Detailer { get; init; } = "";
    public string Checker { get; init; } = "";
    public DateOnly? StartingDate { get; init; }
    public DateOnly? CheckingDate { get; init; }
    public DateOnly? SentForUseDate { get; init; }
    public DateOnly? SentForApprovalDate { get; init; }
    public string FabricationPlant { get; init; } = "";
    public string Grade { get; init; } = "";
    public string Paint { get; init; } = "";
    public ProjectLoadBasis LoadBasis { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public ProjectMarkDisplay MarkDisplay {get;init;}

    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ProjectListPreferences? ListExport {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? JoistLengthAccuracyDenominator {get;init;}

    public void Validate()
    {
        foreach (var value in new[] { ProjectNumber,Location,Customer,Architect,Engineer,
            DetailingOffice,OfficeAddress,Detailer,Checker,FabricationPlant,Grade,Paint })
            ArgumentNullException.ThrowIfNull(value);
        if (AdditionalTitleBoxes is < 0 or > 100) throw new ArgumentException("Additional title boxes must be between 0 and 100.");
        if (OfficeAddress.Length > 500) throw new ArgumentException("Office address must be 500 characters or fewer.");
        ListExport?.Validate();
        if(JoistLengthAccuracyDenominator is {} accuracy && !new[]{1,2,4,8,16,32,64}.Contains(accuracy)) throw new ArgumentException("Choose exact length display or a rounding increment from 1 inch to 1/64 inch.");
        if (!Enum.IsDefined(LoadBasis)) throw new ArgumentException("Unknown project loading basis.");
        if (!Enum.IsDefined(MarkDisplay)) throw new ArgumentException("Choose erection, design or system marks for drawing display.");
    }
}
