using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.XData;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
internal static class PersonalizedDimensionSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var p=BeamWorkflowSpecs.Demo();var a=PersonalizedDimensions.Create(p,"Beam study",new(p.Supports[0].Id),P(60,0),new("4@12","Typ.",new(12),false));return p with {Annotations=[a]};
    }
    internal static void Run(Action<string,Action> test)
    {
        test("personalized offset retains literal top bottom text and entered measured distance",()=>
        {
            var p=Demo();var a=p.Annotations[0];var g=a.Geometry(p);Eq(2,g.Labels.Length);Eq("4@12",g.Labels[0].Text);Eq("Typ.",g.Labels[1].Text);Eq(new Length(12),g.Dimensions.Single().Measurement);Eq(P(60,0),g.Dimensions[0].Start);Eq(P(60,12),g.Dimensions[0].End);Eq(" ",g.Dimensions[0].TextOverride);
        });
        test("personalized side follows stored member direction and station clamps to segment",()=>
        {
            var p=Demo();var a=p.Annotations[0] with {PersonalizedOffset=p.Annotations[0].PersonalizedOffset! with {Right=true},Start=P(200,0)};Eq(P(120,-12),a.Geometry(p).Dimensions[0].End);
            var s=p.Supports[0];var reversed=p with {Supports=p.Supports.Replace(s,s with {Start=s.End,End=s.Start})};Eq(P(120,12),a.Geometry(reversed).Dimensions[0].End);
            var vertical=s with {Start=P(0,0),End=P(0,120)};var q=p with {Supports=p.Supports.Replace(s,vertical)};Eq(P(12,60),(a with {Start=P(0,60)}).Geometry(q).Dimensions[0].End);
        });
        test("personalized dimensions follow bearing edits with one undo and no load or quantity effect",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var s=w.Supports[0];w.ReplaceSupport(s with {Start=s.Start with {Y=new(-24)},End=s.End with {Y=new(-24)}});Eq(new Length(-24),w.Project.Annotations[0].Geometry(w.Project).Dimensions[0].Start.Y);Eq(3,w.Project.Joists.Length);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));
        });
        test("personalized invalid distance and line references reject before modifying drawing",()=>
        {
            var p=Demo();var a=p.Annotations[0];var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(w.Project);
            foreach(var data in new[]{a.PersonalizedOffset! with {Distance=new(0)},a.PersonalizedOffset! with {Distance=new(-12)},a.PersonalizedOffset! with {TopText="line\nbreak"}})Throws(()=>w.ApplyDetailing(w.PreviewCanvasDetail(p,a with {PersonalizedOffset=data})));
            Throws(()=>PersonalizedDimensions.Create(p,"Beam study",new(Guid.NewGuid()),default,a.PersonalizedOffset!));Eq(before,ProjectStorage.Serialize(w.Project));Eq(false,w.CanUndo);
        });
        test("personalized copied grid reference resolves in an existing plan with another active system",()=>
        {
            var p=AlignmentDraftingSpecs.Demo();var axis=p.ReferenceSystems[0].Axes[0];var a=PersonalizedDimensions.Create(p,"Drafting",new(axis.Id),P(0,100),new("T","B",new(12),true));p=p with {Annotations=p.Annotations.Add(a)};
            var packet=SelectionClipboard.Capture(p,[a.Id],"Drafting");var w=ProjectWorkspace.FromSample(p);var preview=w.PreviewClipboardPaste(packet,"Drafting",P(300,0));preview.Result.Validate();var copy=preview.Result.Annotations.Last();Eq(false,a.DimensionLineReferences[0].ElementId==copy.DimensionLineReferences[0].ElementId);Eq(new Length(300),copy.Geometry(preview.Result).Dimensions[0].Start.X);
        });
        test("personalized native DWG retains editable measured dimension labels and raw metadata",()=>Folder(folder=>
        {
            var p=Demo();var path=Path.Combine(folder,"personalized.dwg");DwgExporter.Save(path,p,new("Beam study",null));var doc=DwgReader.Read(path);
            Eq(true,doc.Entities.OfType<DimensionLinear>().Any(d=>d.Text==" "));Eq(true,doc.Entities.OfType<MText>().Any(t=>t.PlainText=="4@12"));Eq(true,doc.Entities.OfType<MText>().Any(t=>t.PlainText=="Typ."));
            Eq(true,doc.Entities.SelectMany(e=>e.ExtendedData).SelectMany(x=>x.Value.Records.OfType<ExtendedDataString>()).Any(x=>x.Value=="JD_PERSONALIZED_OFFSET"));
            var xlsx=Path.Combine(folder,"personalized.xlsx");ExcelBomExporter.Save(xlsx,p);using var z=ZipFile.OpenRead(xlsx);using var stream=z.GetEntry("xl/workbook.xml")!.Open();using var reader=new StreamReader(stream);Eq(true,reader.ReadToEnd().Contains("Personalized Dimensions"));
        }));
        test("personalized schema and property editor draft preserve all four recorded fields",()=>
        {var p=Demo();var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(25,reopened.SchemaVersion);Eq(p.Annotations[0].PersonalizedOffset,reopened.Annotations[0].PersonalizedOffset);});
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"personalized-dimension-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"personalized-dimension-demo.xlsx"),p);
        var report=DwgExporter.Save(Path.Combine(folder,"personalized-dimension-demo.dwg"),p,new("Beam study",null));File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"personalized-dimension-demo",report}},new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation failure.");}
}
