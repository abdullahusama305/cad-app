using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using JoistDetailer.Core;
namespace JoistDetailer.Export;

public sealed record PackageSheet(string Plan,string FileName,DwgExportOptions Options,DwgExportReport? Report,string Error);
public sealed record PackagePreview(ProjectSnapshot Project,ImmutableArray<PackageSheet> Sheets,ImmutableArray<string> Errors)
{ public bool CanExport=>Errors.IsEmpty && Sheets.Length>0 && Sheets.All(s=>s.Report?.CanExport==true && s.Error.Length==0); }
public sealed record PackageFile(string Name,long Bytes,string Sha256);
public sealed record PackageManifest(int FormatVersion,string ProjectName,string SourceSha256,DateTimeOffset CreatedAt,ImmutableArray<PackageSheet> Sheets,ImmutableArray<PackageFile> Files);
public static class DeliverablePackage
{
    public static PackagePreview Preview(ProjectSnapshot project,DwgFileVersion version=DwgFileVersion.AutoCad2013)
    {
        project.Validate(); var errors=ImmutableArray.CreateBuilder<string>(); var sheets=ImmutableArray.CreateBuilder<PackageSheet>();
        try { _=BomProjection.Build(project); } catch(InvalidOperationException ex) { errors.Add(ex.Message); }
        errors.AddRange(GirderDetailing.OutputIssues(project));
        var plans=DrawingPlans.Names(project); if(plans.IsEmpty) errors.Add("Add a plan with drawable contents before creating a drawing package.");
        var number=0;
        foreach(var name in plans)
        {
            var plan=DrawingPlans.Find(project,name);
            var options=new DwgExportOptions(name,plan?.ReferenceSystemId) {Version=version,Monochrome=project.Settings.MonochromePlot};
            var file=$"{++number:D3}-"+SafeName(name)+".dwg";
            if(plan is null) {sheets.Add(new(name,file,options,null,"Configure this plan in Plans and drawing sheets, including an explicit grid choice or No grids.")); continue;}
            try { var report=DwgExporter.Preview(project,options); sheets.Add(new(name,file,options,report,"")); }
            catch(Exception ex) when(ex is ArgumentException or InvalidOperationException or NotSupportedException or OverflowException) { sheets.Add(new(name,file,options,null,ex.Message)); }
        }
        return new(project,sheets.ToImmutable(),errors.ToImmutable());
    }
    public static PackageManifest Save(string destination,PackagePreview preview,CancellationToken cancellation=default,IProgress<string>? progress=null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destination); ArgumentNullException.ThrowIfNull(preview);
        // Recompute preflight from the immutable source so callers cannot forge a ready flag or filenames.
        var versions=preview.Sheets.Select(s=>s.Options.Version).Distinct().ToArray();
        if(versions.Length!=1) throw new ArgumentException("Choose one DWG version for the complete package.");
        var checkedPreview=Preview(preview.Project,versions[0]);
        if(!checkedPreview.CanExport) throw new InvalidOperationException("Resolve every sheet and BOM preflight issue before exporting the package.");
        var target=Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination)); var parent=Path.GetDirectoryName(target);
        if(parent is null || !Directory.Exists(parent)) throw new DirectoryNotFoundException("Choose an existing parent directory.");
        if(Directory.Exists(target)||File.Exists(target)) throw new IOException("Choose a new package folder. Existing packages are never overwritten.");
        var stage=Path.Combine(parent,".joist-package-"+Guid.NewGuid().ToString("N"));
        cancellation.ThrowIfCancellationRequested(); Directory.CreateDirectory(stage);
        try
        {
            var reports=ImmutableArray.CreateBuilder<PackageSheet>();
            foreach(var sheet in checkedPreview.Sheets)
            {
                cancellation.ThrowIfCancellationRequested(); var report=DwgExporter.Save(Path.Combine(stage,sheet.FileName),preview.Project,sheet.Options);
                reports.Add(sheet with {Report=report}); progress?.Report("Saved "+sheet.FileName);
            }
            cancellation.ThrowIfCancellationRequested(); ExcelBomExporter.Save(Path.Combine(stage,"Joist-BOM.xlsx"),preview.Project,ExcelBomLayout.SampleSchedule);
            ProjectStorage.Save(Path.Combine(stage,"Source.joist.json"),preview.Project);
            File.WriteAllText(Path.Combine(stage,"README.txt"),"JOIST DETAILER DRAWING PACKAGE\nEach numbered DWG contains one plan at original coordinates. Sheet settings are listed in manifest.json.\nJoist-BOM.xlsx and Source.joist.json contain the complete project used for export.\nElevation is recorded metadata, not a structural geometry calculation. DWG edits do not update the source or BOM.\nThis package is for CAD review; engineering approval and target AutoCAD open/AUDIT/save/reopen remain external acceptance steps.\nVerify file SHA256 values against manifest.json. The manifest is a consistency record, not a digital signature.\n");
            var files=Directory.GetFiles(stage).OrderBy(Path.GetFileName,StringComparer.Ordinal).Select(path=>new PackageFile(Path.GetFileName(path),new FileInfo(path).Length,Hash(path))).ToImmutableArray();
            var manifest=new PackageManifest(1,preview.Project.ProjectName,files.Single(f=>f.Name=="Source.joist.json").Sha256,DateTimeOffset.UtcNow,reports.ToImmutable(),files);
            File.WriteAllText(Path.Combine(stage,"manifest.json"),JsonSerializer.Serialize(manifest,new JsonSerializerOptions {WriteIndented=true}));
            cancellation.ThrowIfCancellationRequested(); Directory.Move(stage,target); return manifest;
        }
        finally { if(Directory.Exists(stage)) Directory.Delete(stage,true); }
    }
    private static string Hash(string path) { using var stream=File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)); }
    private static string SafeName(string name)
    {
        var value=new string(name.Select(c=>c<32 || "<>:\"/\\|?*".Contains(c)?'_':c).ToArray()).Trim(' ','.');
        return value.Length==0?"Plan":value[..Math.Min(value.Length,70)];
    }
}
