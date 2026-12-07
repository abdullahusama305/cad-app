using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using JoistDetailer.Core;
namespace JoistDetailer.Export;

public sealed record DwgTransferSheet
{
    public bool Include { get; set; } = true;
    public string? Plan { get; set; }
    public Guid? ReferenceSystemId { get; set; }
    public bool AdditionalTitleBox { get; set; }
    public string TitleBoxName { get; set; } = "";
    public string FileName { get; set; } = "Drawing";
    public string Title { get; set; } = "";
    public int? PageNumber { get; set; }
    public string SheetNumber { get; set; } = "";
    public string Revision { get; set; } = "";
    public SheetSize? Size { get; set; }
    public DwgDimensionLabels? DimensionLabels { get; set; }
    public DwgTemplateSelection? Template { get; set; }
    public ImmutableArray<DwgExternalReference> ExternalReferences { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore] public string Level => AdditionalTitleBox?TitleBoxName:Plan ?? "Grids";
    [System.Text.Json.Serialization.JsonIgnore] public string ReferenceLabel => ExternalReferences.IsEmpty?"None":$"{ExternalReferences.Length} DWG(s)";
    [System.Text.Json.Serialization.JsonIgnore] public string TemplateFileLabel => Template is null?"Default":Path.GetFileName(Template.File);
    [System.Text.Json.Serialization.JsonIgnore] public string TitleBlockLabel => Template?.Block ?? "Default";
    [System.Text.Json.Serialization.JsonIgnore] public string DimensionLabel => DimensionLabels?.ToString() ?? "Default";
    [System.Text.Json.Serialization.JsonIgnore] public string TemplateLabel => Template is null?"Default":Path.GetFileName(Template.File)+" / "+Template.Block;
}
public sealed record DwgTransferProfile
{
    public int Format { get; init; } = 2;
    public DwgFileVersion Version { get; init; } = DwgFileVersion.AutoCad2013;
    public bool WithLayers { get; init; } = true;
    public bool AllowDraft { get; init; }
    public bool OpenCadAutomatically { get; init; }
    public bool ExternalReferencesOnly { get; init; }
    public bool ShowPlanSize { get; init; }
    public bool AddOfficeAddress { get; init; }
    public DwgDimensionLabels DimensionLabels { get; init; }
    public int? TotalPages { get; init; }
    public bool ForApproval { get; init; } = true;
    public bool ForCheck { get; init; }
    public bool NotForFieldUse { get; init; } = true;
    public bool ForFieldUse { get; init; }
    public string CheckingDate { get; init; } = "";
    public string UseDate { get; init; } = "";
    public SheetSize? DefaultSize { get; init; }
    public DwgTemplateSelection? DefaultTemplate { get; init; }
    public ImmutableArray<DwgTransferSheet> Sheets { get; init; } = [];
}
public sealed record DwgTransferDrawing(string File,ProjectSnapshot Project,DwgExportOptions Options,DwgExportReport Report);
public static class DwgTransfer
{
    public static DwgTransferSheet AdditionalSheet(int number)
    {
        if(number is <1 or >100) throw new ArgumentException("Additional title box number must be between 1 and 100.");
        return new() {AdditionalTitleBox=true,TitleBoxName="TB"+number,FileName="TB"+number,Title="ADDITIONAL DRAWING PAGE"};
    }
    public static DwgTransferProfile Create(ProjectSnapshot project)
    {
        project.Validate();
        return new() {
            WithLayers=!project.Settings.MonochromePlot,CheckingDate=project.Information.CheckingDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture) ?? "",UseDate=project.Information.SentForUseDate?.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture) ?? "",
            Sheets=(DrawingPlans.Names(project).IsEmpty?new string?[]{null}:DrawingPlans.Names(project).Cast<string?>()).Select((name,index)=> {
                var plan=DrawingPlans.Find(project,name);
                return new DwgTransferSheet {Plan=name,ReferenceSystemId=plan is null?project.ReferenceSystems.FirstOrDefault()?.Id:plan.ReferenceSystemId,
                    FileName=(index+1).ToString("00")+"-"+SafeName(name ?? "Grids"),Title=plan?.Title ?? name ?? "Grids",SheetNumber=plan?.SheetNumber ?? "",Revision=plan?.Revision ?? ""};
            }).Concat(Enumerable.Range(1,project.Information.AdditionalTitleBoxes).Select(AdditionalSheet)).ToImmutableArray()
        };
    }
    public static string SafeName(string name)=>new(name.Select(c=>c<' ' || "<>:\"/\\|?*".Contains(c)?'_':c).Take(100).ToArray());
    public static void ValidateName(string name)
    {
        if(string.IsNullOrWhiteSpace(name) || name.Length>120 || name!=name.Trim() || name.EndsWith('.') || name.Any(c=>c<' ' || "<>:\"/\\|?*".Contains(c)) || name is "." or "..") throw new ArgumentException("Use a simple Windows filename without a path or trailing dot/space.");
        var stem=name.Split('.')[0].ToUpperInvariant();
        if(stem is "CON" or "PRN" or "AUX" or "NUL" || System.Text.RegularExpressions.Regex.IsMatch(stem,"^(COM|LPT)[0-9]$")) throw new ArgumentException("Windows reserves the filename "+name+".");
    }
    private static void Validate(DwgTransferProfile profile)
    {
        if(profile.Format is <1 or >2 || profile.Sheets.IsDefault || profile.Sheets.Any(s=>s is null) || profile.Sheets.Length>500) throw new ArgumentException("Unsupported or invalid transfer profile.");
        if(!Enum.IsDefined(profile.Version) || !Enum.IsDefined(profile.DimensionLabels) || profile.DefaultSize is {} size && !Enum.IsDefined(size)) throw new ArgumentException("Invalid drawing format, label mode or sheet size.");
        if(profile.TotalPages is <1 or >10000) throw new ArgumentException("Total pages must be between 1 and 10,000, or blank for automatic.");
        if(profile.ForFieldUse && profile.NotForFieldUse) throw new ArgumentException("Choose either For Field Use or Not For Field Use.");
        foreach(var date in new[]{profile.CheckingDate,profile.UseDate})
            if(date is null || date.Length>100 || profile.Format>=2 && date.Length>0 && !DateOnly.TryParseExact(date,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _)) throw new ArgumentException("Use YYYY-MM-DD for checking and sent-for-use dates, or leave them blank.");
        foreach(var s in profile.Sheets)
        {
            if(s.PageNumber is <1 or >10000 || s.Size is {} sheetSize && !Enum.IsDefined(sheetSize) || s.DimensionLabels is {} labels && !Enum.IsDefined(labels)) throw new ArgumentException("Invalid page number or sheet size.");
            foreach(var text in new[]{s.Title,s.SheetNumber,s.Revision,s.TitleBoxName})
                if(text is null || text.Length>200 || text.Any(char.IsControl)) throw new ArgumentException("Page titles, sheet numbers and revisions must be single-line text up to 200 characters.");
            if(s.ExternalReferences.IsDefault || s.ExternalReferences.Any(r=>r is null) || s.ExternalReferences.Length>50) throw new ArgumentException("Invalid external reference list; use up to 50 references per sheet.");
            if(s.AdditionalTitleBox && (s.Plan is not null || s.ReferenceSystemId is not null || !s.ExternalReferences.IsEmpty)) throw new ArgumentException("Additional title boxes have no plan, grid or external references.");
        }
    }
    public static ImmutableArray<DwgTransferDrawing> Preview(ProjectSnapshot project,DwgTransferProfile profile,CancellationToken cancellation=default,Action<string>? progress=null)
    {
        Validate(profile);project.Validate();cancellation.ThrowIfCancellationRequested();
        var selected=profile.Sheets.Where(s=>s.Include).ToArray(); if(selected.Length==0) throw new ArgumentException("Select at least one drawing to transfer.");
        var total=profile.TotalPages ?? Math.Max(selected.Length,selected.Max(s=>s.PageNumber ?? 1));
        if(total<selected.Length || selected.Any(s=>s.PageNumber>total)) throw new ArgumentException("Total pages cannot be smaller than the selected row count or an entered page number.");
        if(profile.AddOfficeAddress && string.IsNullOrWhiteSpace(project.Information.OfficeAddress)) throw new ArgumentException("Enter the drawing office address in General Info before enabling its transfer.");
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var result=ImmutableArray.CreateBuilder<DwgTransferDrawing>();
        for(var i=0;i<selected.Length;i++)
        {
            cancellation.ThrowIfCancellationRequested();var s=selected[i];
            try
            {
                ValidateName(s.FileName);var name=s.FileName.EndsWith(".dwg",StringComparison.OrdinalIgnoreCase)?s.FileName:s.FileName+".dwg";
                if(!names.Add(name)) throw new ArgumentException("Duplicate transfer filename: "+name);
                if(s.Plan is not null && !DrawingPlans.Names(project).Contains(s.Plan)) throw new ArgumentException("Transfer profile refers to missing plan "+s.Plan+".");
                progress?.Invoke($"Checking {i+1}/{selected.Length}: {name}");
                var p=project; var original=DrawingPlans.Find(p,s.Plan);
                if(s.Plan is not null)
                {
                    var plan=(original ?? new DrawingPlan(Guid.NewGuid(),s.Plan,"","","")) with {Title=s.Title,SheetNumber=s.SheetNumber,Revision=s.Revision,SheetSize=s.Size ?? profile.DefaultSize ?? original?.SheetSize};
                    p=p with {Plans=original is null?p.Plans.Add(plan):p.Plans.Replace(original,plan)};
                }
                else if((s.Size ?? profile.DefaultSize) is {} size) p=p with {Settings=p.Settings with {SheetSize=size}};
                var status=string.Join(" | ",new[]{profile.ForApproval?"FOR APPROVAL":"",profile.ForCheck?"FOR CHECK":"",profile.NotForFieldUse?"NOT FOR FIELD USE":"",profile.ForFieldUse?"FOR FIELD USE":""}.Where(t=>t.Length>0));
                var page=s.PageNumber ?? i+1;var address=profile.AddOfficeAddress?project.Information.OfficeAddress:"";
                var template=s.Template ?? profile.DefaultTemplate;
                if(template is not null)
                {
                    if(template.Attributes is null) throw new ArgumentException("Initialize template attributes.");
                    var values=new Dictionary<string,string>(template.Attributes,StringComparer.OrdinalIgnoreCase) {
                        ["PAGE"]=page.ToString(),["PAGES"]=total.ToString(),["TITLE"]=s.Title,["SHEET"]=s.SheetNumber,["REVISION"]=s.Revision,
                        ["FOR_APPROVAL"]=profile.ForApproval?"FOR APPROVAL":"",["FOR_CHECK"]=profile.ForCheck?"FOR CHECK":"",
                        ["NOT_FOR_FIELD_USE"]=profile.NotForFieldUse?"NOT FOR FIELD USE":"",["FOR_FIELD_USE"]=profile.ForFieldUse?"FOR FIELD USE":"",
                        ["CHECKING_DATE"]=profile.CheckingDate,["USE_DATE"]=profile.UseDate,["OFFICE_ADDRESS"]=address
                    };
                    template=template with {Attributes=values};
                }
                var options=new DwgExportOptions(s.Plan,s.ReferenceSystemId) {Version=profile.Version,AllowDraft=profile.AllowDraft,Monochrome=!profile.WithLayers,Template=template,
                    AdditionalTitleBox=s.AdditionalTitleBox,ExternalReferencesOnly=profile.ExternalReferencesOnly,ExternalReferences=s.ExternalReferences,DimensionLabels=s.DimensionLabels ?? profile.DimensionLabels,ShowPlanSize=profile.ShowPlanSize,
                    SheetInformation=new(s.Title,s.SheetNumber,s.Revision,page,total,status,profile.CheckingDate,profile.UseDate,address)};
                result.Add(new(name,p,options,DwgExporter.Preview(p,options)));
            }
            catch(Exception ex) when(ex is ArgumentException or InvalidOperationException or IOException) {ex.Data["TransferRow"]=i+1;ex.Data["TransferFile"]=s.FileName;throw;}
        }
        return result.ToImmutable();
    }
    public static ImmutableArray<DwgTransferDrawing> Save(string directory,string folderName,ProjectSnapshot project,DwgTransferProfile profile,CancellationToken cancellation=default,Action<string>? progress=null)
    {
        ValidateName(folderName); directory=Path.GetFullPath(directory);
        if(!Directory.Exists(directory)) throw new DirectoryNotFoundException("Choose an existing output directory.");
        var destination=Path.Combine(directory,folderName);
        if(Directory.Exists(destination) || System.IO.File.Exists(destination)) throw new IOException("The output folder already exists. Choose a new file name to preserve the earlier transfer.");
        var drawings=Preview(project,profile,cancellation,progress);
        if(drawings.Any(d=>!d.Report.CanExport)) throw new InvalidOperationException("Resolve the preview issues or enable Draft export before transferring.");
        var stage=Path.Combine(directory,".jd-transfer-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(stage);
        try
        {
            var sources=drawings.SelectMany(d=>d.Options.ExternalReferences).Select(r=>Path.GetFullPath(r.File)).Distinct(StringComparer.Ordinal).ToArray();
            var paths=new Dictionary<string,string>(StringComparer.Ordinal);
            for(var i=0;i<sources.Length;i++)
            {
                cancellation.ThrowIfCancellationRequested();var source=sources[i];var relative="References/"+(i+1).ToString("00")+"-"+SafeName(Path.GetFileNameWithoutExtension(source))+".dwg";var copy=Path.Combine(stage,relative);Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                System.IO.File.Copy(source,copy);var copiedHash=DwgExternalReferences.Hash(copy);
                foreach(var drawing in drawings) for(var j=0;j<drawing.Options.ExternalReferences.Length;j++)
                    if(Path.GetFullPath(drawing.Options.ExternalReferences[j].File)==source && drawing.Report.ExternalReferences[j].Sha256!=copiedHash) throw new IOException("An external reference changed after preview. Transfer again.");
                paths.Add(source,relative);
            }
            DwgExternalReference Staged(DwgExternalReference r)=>r with {File=Path.Combine(stage,paths[Path.GetFullPath(r.File)]),StoredPath=paths[Path.GetFullPath(r.File)].Replace('/','\\')};
            var saved=ImmutableArray.CreateBuilder<DwgTransferDrawing>();
            foreach(var drawing in drawings)
            {
                cancellation.ThrowIfCancellationRequested();progress?.Invoke($"Writing {saved.Count+1}/{drawings.Length}: {drawing.File}");
                var options=drawing.Options with {ExternalReferences=drawing.Options.ExternalReferences.Select(Staged).ToImmutableArray()};
                var report=DwgExporter.Save(Path.Combine(stage,drawing.File),drawing.Project,options);
                if(drawing.Report.Template?.Sha256!=report.Template?.Sha256)throw new IOException("Title block template changed during transfer. Transfer again.");
                saved.Add(drawing with {Report=report});
            }
            drawings=saved.ToImmutable();
            System.IO.File.WriteAllText(Path.Combine(stage,"export-reports.json"),JsonSerializer.Serialize(drawings.ToDictionary(d=>Path.GetFileNameWithoutExtension(d.File),d=>d.Report),new JsonSerializerOptions {WriteIndented=true}));
            // Only copied references are rebased; unselected rows retain their original paths for later use.
            SaveProfile(Path.Combine(stage,"transfer-profile.json"),profile with {Sheets=profile.Sheets.Select(s=>s with {ExternalReferences=s.ExternalReferences.Select(r=>paths.ContainsKey(Path.GetFullPath(r.File))?Staged(r):r).ToImmutableArray()}).ToImmutableArray()});
            cancellation.ThrowIfCancellationRequested();Directory.Move(stage,destination);
        }
        finally {if(Directory.Exists(stage)) Directory.Delete(stage,true);}
        return drawings;
    }
    public static void SaveProfile(string path,DwgTransferProfile profile)
    {
        Validate(profile);var root=Path.GetDirectoryName(Path.GetFullPath(path))!;
        var saved=Paths(profile,source=>Path.GetRelativePath(root,Path.GetFullPath(source))) with {Format=2};
        Validate(saved);
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {System.IO.File.WriteAllText(temp,JsonSerializer.Serialize(saved,new JsonSerializerOptions {WriteIndented=true}));System.IO.File.Move(temp,path,true);} finally {if(System.IO.File.Exists(temp)) System.IO.File.Delete(temp);}
    }
    public static DwgTransferProfile LoadProfile(string path)
    {
        var p=JsonSerializer.Deserialize<DwgTransferProfile>(System.IO.File.ReadAllText(path)) ?? throw new ArgumentException("Empty transfer profile.");Validate(p);
        var root=Path.GetDirectoryName(Path.GetFullPath(path))!;
        return Paths(p,source=>Path.GetFullPath(source.Replace('\\',Path.DirectorySeparatorChar),root));
    }
    private static DwgTransferProfile Paths(DwgTransferProfile profile,Func<string,string> convert)
    {
        DwgTemplateSelection? Template(DwgTemplateSelection? t)=>t is null?null:t with {File=convert(t.File)};
        return profile with {DefaultTemplate=Template(profile.DefaultTemplate),Sheets=profile.Sheets.Select(s=>s with {Template=Template(s.Template),ExternalReferences=s.ExternalReferences.Select(r=>r with {File=convert(r.File)}).ToImmutableArray()}).ToImmutableArray()};
    }
}
