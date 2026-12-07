using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
internal static class V40StudySamples
{
    internal static void WriteSamples(string root)
    {
        void Write(string directory,string name,ProjectSnapshot p)
        {
            if(!p.Joists.IsEmpty){var w=ProjectWorkspace.FromSample(p);w.ApplyMarks(w.PreviewMarks(new()));p=w.Project;}
            var folder=Path.Combine(root,directory);Directory.CreateDirectory(folder);ProjectStorage.Save(Path.Combine(folder,name+".joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,name+".xlsx"),p);var reports=new Dictionary<string,DwgExportReport>();
            foreach(var plan in DrawingPlans.Names(p))foreach(var version in Enum.GetValues<DwgFileVersion>()){var file=name+"-"+plan+"-"+version;reports[file]=DwgExporter.Save(Path.Combine(folder,file+".dwg"),p,new(plan,DrawingPlans.Find(p,plan)?.ReferenceSystemId){Version=version,AllowDraft=true});}File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
        }
        Write("axis-levels","axis-levels-demo",AxisLevelDisplaySpecs.Demo());Write("tie-joists","tie-joists-demo",TieJoistPreferencesSpecs.Demo());
    }
}
