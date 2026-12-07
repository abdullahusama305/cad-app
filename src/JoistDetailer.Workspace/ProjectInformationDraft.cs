using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public sealed class ProjectInformationDraft
{
    public string ProjectName { get; set; } = "";
    public string ProjectNumber { get; set; } = "";
    public string Location { get; set; } = "";
    public string Customer { get; set; } = "";
    public string Architect { get; set; } = "";
    public string Engineer { get; set; } = "";
    public string DetailingOffice { get; set; } = "";
    public string OfficeAddress { get; set; } = "";
    public int AdditionalTitleBoxes { get; set; }
    public string Detailer { get; set; } = "";
    public string Checker { get; set; } = "";
    public DateTime? StartingDate { get; set; }
    public DateTime? CheckingDate { get; set; }
    public DateTime? SentForUseDate { get; set; }
    public DateTime? SentForApprovalDate { get; set; }
    public string FabricationPlant { get; set; } = "";
    public string Grade { get; set; } = "";
    public string Paint { get; set; } = "";
    public ProjectLoadBasis LoadBasis { get; set; }
    public ProjectMarkDisplay MarkDisplay {get;set;}
    public ProjectListUnits ListUnits {get;set;}
    public bool ListByDivision {get;set;}=true;
    public bool IncludeListNotes {get;set;}=true;
    public int? JoistLengthAccuracyDenominator {get;set;}
    private ProjectListPreferences? originalList;
    private bool HasChangedList=>originalList is not null || ListUnits!=ProjectListUnits.Imperial || !ListByDivision || !IncludeListNotes;

    public static ProjectInformationDraft From(ProjectSnapshot project)
    {
        var info = project.Information;
        return new()
        {
            ProjectName = project.ProjectName, ProjectNumber = info.ProjectNumber, Location = info.Location,
            Customer = info.Customer, Architect = info.Architect, Engineer = info.Engineer,
            DetailingOffice = info.DetailingOffice, OfficeAddress = info.OfficeAddress, AdditionalTitleBoxes = info.AdditionalTitleBoxes, Detailer = info.Detailer, Checker = info.Checker,
            StartingDate = ToDateTime(info.StartingDate), CheckingDate = ToDateTime(info.CheckingDate),
            SentForUseDate = ToDateTime(info.SentForUseDate), SentForApprovalDate = ToDateTime(info.SentForApprovalDate),
            FabricationPlant = info.FabricationPlant, Grade = info.Grade, Paint = info.Paint, LoadBasis = info.LoadBasis, MarkDisplay=info.MarkDisplay,
            originalList=info.ListExport,ListUnits=info.ListExport?.Units??ProjectListUnits.Imperial,ListByDivision=info.ListExport?.ListByDivision??true,IncludeListNotes=info.ListExport?.IncludeNotes??true,
            JoistLengthAccuracyDenominator=info.JoistLengthAccuracyDenominator
        };
    }
    public ProjectInformation ToInformation() => new()
    {
        ProjectNumber = ProjectNumber.Trim(),Location = Location.Trim(),Customer = Customer.Trim(),
        Architect = Architect.Trim(),Engineer = Engineer.Trim(),DetailingOffice = DetailingOffice.Trim(),
        OfficeAddress = OfficeAddress.Trim(),AdditionalTitleBoxes = AdditionalTitleBoxes,
        Detailer = Detailer.Trim(),Checker = Checker.Trim(),FabricationPlant = FabricationPlant.Trim(),
        Grade = Grade.Trim(),Paint = Paint.Trim(),LoadBasis = LoadBasis,MarkDisplay=MarkDisplay,
        ListExport=HasChangedList?new(){Units=ListUnits,ListByDivision=ListByDivision,IncludeNotes=IncludeListNotes}:null,
        JoistLengthAccuracyDenominator=JoistLengthAccuracyDenominator,
        StartingDate = ToDateOnly(StartingDate),CheckingDate = ToDateOnly(CheckingDate),
        SentForUseDate = ToDateOnly(SentForUseDate),SentForApprovalDate = ToDateOnly(SentForApprovalDate)
    };
    private static DateTime? ToDateTime(DateOnly? value) => value?.ToDateTime(TimeOnly.MinValue);
    private static DateOnly? ToDateOnly(DateTime? value) => value.HasValue ? DateOnly.FromDateTime(value.Value) : null;
}
