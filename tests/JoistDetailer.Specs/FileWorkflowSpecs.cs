using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using ACadSharp.Types.Units;
using CSMath;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class FileWorkflowSpecs
{
    internal static ProjectSnapshot Lists()
    {
        var definition=new JoistDefinition("18K4",new(300.0625m),ReferenceLengthBasis.GridCenterToCenter,new(new(-1.0625m)),new(new(2)),null,[new("N1","A")]);
        return new(1,"List workflow synthetic study",[
            new(Guid.NewGuid(),"Lower","A","J1",definition),new(Guid.NewGuid(),"Upper","B","J1",definition),new(Guid.NewGuid(),"Lower","B","J1",definition),
            new(Guid.NewGuid(),"Upper","C","J2",definition with {ReferenceLength=new(360),Notes=[new("N2","A")]}),
        ]) {NoteLibrary=[new(Guid.NewGuid(),"N1","Note for selected joists",ProjectNoteType.JoistOnly,"A",true),new(Guid.NewGuid(),"N2","Unselected note",ProjectNoteType.JoistOnly,"A",true)],Information=new(){ProjectNumber="SECRET-JOB",Customer="Customer",LoadBasis=ProjectLoadBasis.ASD,Detailer="Tester",StartingDate=new(2026,11,11)}};
    }
    internal static void SourceDwg(string path,UnitsType units=UnitsType.Inches,bool includeUnsupported=false)
    {
        var d=new CadDocument(ACadVersion.AC1027);d.Header.InsUnits=units;
        foreach(var table in d.TableStyles)foreach(var cell in table.CellStyles.Concat(new[]{table.TableCellStyle,table.DataCellStyle,table.HeaderCellStyle,table.TitleCellStyle}))cell.TextStyle=d.TextStyles[TextStyle.DefaultName];
        var k=units==UnitsType.Millimeters?25.4:1d;
        d.Entities.Add(new Line(new(0,0,0),new(120*k,0,0)));d.Entities.Add(new Circle {Center=new(30*k,40*k,0),Radius=6*k});
        var poly=new LwPolyline {IsClosed=true};foreach(var p in new[]{new XY(0,60*k),new XY(120*k,60*k),new XY(120*k,90*k),new XY(0,90*k)})poly.Vertices.Add(new(p));d.Entities.Add(poly);
        d.Entities.Add(new TextEntity {Value="SYNTHETIC IMPORT",InsertPoint=new(12*k,100*k,0),Height=6*k,Style=d.TextStyles[TextStyle.DefaultName]});
        var block=new BlockRecord("SimpleLine");block.Entities.Add(new Line(new(0,0,0),new(12*k,0,0)));d.BlockRecords.Add(block);d.Entities.Add(new Insert(block){InsertPoint=new(24*k,120*k,0),Rotation=Math.PI/2});
        if(includeUnsupported){d.Entities.Add(new Arc {Center=new(200*k,0,0),Radius=10*k,StartAngle=0,EndAngle=Math.PI});d.Entities.Add(new Line(new(0,0,2),new(1,0,2)));var curved=new LwPolyline();curved.Vertices.Add(new(0,0){Bulge=1});curved.Vertices.Add(new(5,0));d.Entities.Add(curved);}
        DwgWriter.Write(path,d);
        typeof(DwgExporter).Assembly.GetType("JoistDetailer.Export.DwgHeaderCompatibility")!.GetMethod("NormalizeGeneratedFile",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.Invoke(null,[path]);
    }
    internal static void Run(Action<string,Action> test)
    {
        test("project template preserves general defaults and libraries but clears job identity and geometry",()=>{
            var p=Lists() with {AutomaticMarking=new(),Catalog=BuiltInReferenceCatalog.Sji2020ExtendedAsd,Information=Lists().Information with {ListExport=new(){Units=ProjectListUnits.Metric,IncludeNotes=false},JoistLengthAccuracyDenominator=8,MarkDisplay=ProjectMarkDisplay.Design}};var before=ProjectStorage.Serialize(p);
            var template=ProjectTemplate.Capture(p,"Office defaults");var restored=ProjectTemplateStorage.Deserialize(ProjectTemplateStorage.Serialize(template));var w=ProjectWorkspace.FromTemplate(restored,"New customer");
            Equal(0,w.Project.Joists.Length);Equal(0,w.Project.Supports.Length);Equal(0,w.Project.Issues.Length);Equal(2,w.NoteLibrary.Length);Equal("",w.Project.Information.Customer);Equal("",w.Project.Information.ProjectNumber);Equal(null,w.Project.Information.StartingDate);Equal(ProjectLoadBasis.ASD,w.Project.Information.LoadBasis);Equal("Tester",w.Project.Information.Detailer);Equal(ProjectMarkDisplay.Design,w.Project.Information.MarkDisplay);Equal(8,w.Project.Information.JoistLengthAccuracyDenominator);Equal(ProjectListUnits.Metric,w.Project.Information.ListExport!.Units);Equal(JsonSerializer.Serialize(p.Catalog),JsonSerializer.Serialize(w.Project.Catalog));Equal(p.AutomaticMarking,w.Project.AutomaticMarking);Equal(before,ProjectStorage.Serialize(p));Equal(false,w.CanUndo);
        });
        test("template opt-in identity and old settings-only format remain separate and readable",()=>{
            var p=Lists();Equal("SECRET-JOB",ProjectTemplate.Capture(p,"Identity",true).CreateProject("Copy").Information.ProjectNumber);
            var legacy=new ProjectTemplate(1,"Old settings",ProjectSettings.VideoWorkspaceDefaults);var json=ProjectTemplateStorage.Serialize(legacy);Equal(1,ProjectTemplateStorage.Deserialize(json).SchemaVersion);Equal(null,ProjectTemplateStorage.Deserialize(json).Information);Equal(ProjectLoadBasis.Unspecified,legacy.CreateProject("Old default").Information.LoadBasis);
            Throws<NotSupportedException>(()=>ProjectTemplateStorage.Serialize(legacy with {SchemaVersion=99}));
        });
        test("general information edits retain mark and list preferences while exact old defaults stay null",()=>{
            var legacy=ProjectInformationDraft.From(Lists());Equal(null,legacy.ToInformation().ListExport);legacy.MarkDisplay=ProjectMarkDisplay.System;legacy.ListUnits=ProjectListUnits.Metric;legacy.JoistLengthAccuracyDenominator=16;
            var p=Lists() with {Information=legacy.ToInformation()};var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Equal(25,reopened.SchemaVersion);Equal(ProjectMarkDisplay.System,reopened.Information.MarkDisplay);Equal(ProjectListUnits.Metric,reopened.Information.ListExport!.Units);Equal(16,reopened.Information.JoistLengthAccuracyDenominator);Equal(p.Information,ProjectInformationDraft.From(reopened).ToInformation());
        });
        test("length accuracy rounds only displayed lengths and preserves unknown signed exact data",()=>{
            var info=new ProjectInformation {JoistLengthAccuracyDenominator=8};var value=new Length(-1.0625m);Equal(new Length(-1.125m).ToArchitecturalExact(),ProjectLengthDisplay.Format(value,info));Equal("-28.575",ProjectLengthDisplay.Format(value,info,true));Equal("----",ProjectLengthDisplay.Format(null,info));Equal(-1.0625m,value.Inches);Equal(value.ToArchitecturalExact(),ProjectLengthDisplay.Format(value,new()));Throws<ArgumentException>(()=>(info with {JoistLengthAccuracyDenominator=3}).Validate());
        });
        test("selected division quantities are rebuilt for shared marks and leave other plans intact",()=>{
            var p=Lists();var before=ProjectStorage.Serialize(p);var rows=new ExcelListOptions(["B"]).Rows(p);Equal(1,rows.Length);Equal(2,rows[0].Quantity);Equal(2,rows[0].BySequence["B"]);Equal(1,rows[0].ByPlan["Upper"]);Equal(1,rows[0].ByPlan["Lower"]);Equal(before,ProjectStorage.Serialize(p));
        });
        test("unselected pending marks do not block selected lists; conflicting selected marks do",()=>{
            var p=Lists();p=p with {Joists=p.Joists.SetItem(3,p.Joists[3] with {IsTemporaryMark=true})};Equal(2,new ExcelListOptions(["B"]).Rows(p)[0].Quantity);Throws<InvalidOperationException>(()=>new ExcelListOptions(["C"]).Rows(p));
            p=p with {Joists=p.Joists.SetItem(0,p.Joists[0] with {Definition=p.Joists[0].Definition with {ReferenceLength=new(999)}})};Throws<InvalidOperationException>(()=>new ExcelListOptions(["B"]).Rows(p));
        });
        test("selected workbook follows division order with scoped notes and valid cached quantities",()=>Folder(dir=>{
            var p=Lists();var path=Path.Combine(dir,"selected.xlsx");ExcelListExporter.Save(path,p,new(["B","A"]){ReferenceAppearance=false,IncludeDescriptionSheet=true});using var zip=ZipFile.OpenRead(path);
            var book=ReadXml(zip,"xl/workbook.xml");Equal("Division B,Division A,Notes,Description",string.Join(",",book.Descendants().Where(e=>e.Name.LocalName=="sheet").Select(e=>e.Attribute("name")!.Value)));
            var first=ReadXml(zip,"xl/worksheets/sheet1.xml");Equal("2",first.Descendants().Single(e=>e.Name.LocalName=="c"&&e.Attribute("r")?.Value=="E6").Elements().Single(e=>e.Name.LocalName=="v").Value);Equal("2",first.Descendants().Single(e=>e.Name.LocalName=="f").Parent!.Elements().Single(e=>e.Name.LocalName=="v").Value);
            var notes=ReadXml(zip,"xl/worksheets/sheet3.xml").ToString();Equal(true,notes.Contains("Note for selected joists"));Equal(false,notes.Contains("Unselected note"));Equal(true,ReadXml(zip,"xl/worksheets/sheet4.xml").ToString().Contains("B, A"));
            foreach(var entry in zip.Entries.Where(e=>e.FullName.EndsWith(".xml")||e.FullName.EndsWith(".rels"))){using var stream=entry.Open();_=XDocument.Load(stream);}
        }));
        test("combined metric list exports exact or configured rounded lengths without optional sheets",()=>Folder(dir=>{
            var p=Lists();var before=ProjectStorage.Serialize(p);var path=Path.Combine(dir,"metric.xlsx");ExcelListExporter.Save(path,p,new(["A","B"]){Metric=true,ListByDivision=false,IncludeNotes=false,IncludeDescriptionSheet=false});using(var zip=ZipFile.OpenRead(path)){var xml=ReadXml(zip,"xl/worksheets/sheet1.xml").ToString();Equal(true,xml.Contains("7621.5875"));Equal(true,xml.Contains("-26.9875"));Equal(1,ReadXml(zip,"xl/workbook.xml").Descendants().Count(e=>e.Name.LocalName=="sheet"));Equal(false,xml.Contains("Refer to Notes"));}Equal(before,ProjectStorage.Serialize(p));
        }));
        test("invalid list selections preserve an existing deliverable and create no temporary files",()=>Folder(dir=>{
            var path=Path.Combine(dir,"keep.xlsx");File.WriteAllText(path,"previous");foreach(var divisions in new ImmutableArray<string>[]{[],["missing"],["A","A"]})Throws<ArgumentException>(()=>ExcelListExporter.Save(path,Lists(),new(divisions)));Equal("previous",File.ReadAllText(path));Equal(1,Directory.GetFiles(dir).Length);
        }));
        test("document trace reports truthful versions without copying project identities or geometry",()=>{
            var trace=ProjectDocumentTrace.Create(Lists(),"0.40.0","Please inspect export");Equal(true,trace.Contains("Creation application version: Unknown"));Equal(true,trace.Contains("4 joists"));Equal(true,trace.Contains("Please inspect export"));Equal(false,trace.Contains("SECRET-JOB"));Equal(false,trace.Contains("300.0625"));Throws<ArgumentException>(()=>ProjectDocumentTrace.Create(Lists(),"0.40.0",new string('x',20001)));
        });
        test("native DWG import applies units rotation translation and nested static block geometry",()=>Folder(dir=>{
            var path=Path.Combine(dir,"source.dwg");SourceDwg(path,UnitsType.Millimeters);var report=DwgDraftImporter.Preview(path,new("Imported"){X=100,Y=200,RotationDegrees=90});Equal(8,report.Annotations.Length);Equal(0,report.Omissions.Length);
            var line=report.Annotations[0];Equal(new PlanPoint(new(100),new(200)),line.Start);Equal(new PlanPoint(new(100),new(320)),line.End);var nested=report.Annotations[^1];Equal(new PlanPoint(new(-20),new(224)),nested.Start);Equal(new PlanPoint(new(-32),new(224)),nested.End);Equal(true,report.RequiresAcknowledgement);Throws<InvalidOperationException>(()=>report.Accept(false));Equal(8,report.Accept(true).Length);
        }));
        test("DWG circular arcs import while 3D and unsupported bulges remain explicit omissions",()=>Folder(dir=>{
            var path=Path.Combine(dir,"mixed.dwg");SourceDwg(path,includeUnsupported:true);var report=DwgDraftImporter.Preview(path,new("Imported"));Equal(9,report.Annotations.Length);Equal(2,report.Omissions.Sum(o=>o.Count));Equal(false,report.Omissions.Any(o=>o.EntityType=="Arc"));var arc=report.Annotations.Single(a=>a.Kind==AnnotationKind.DraftArc);Equal(new Length(10),arc.DraftArc!.Radius);Equal(new PlanPoint(new(200),new(0)),arc.DraftArc.Center);Equal(180m,decimal.Round(arc.DraftArc.SweepDegrees,9));Equal(true,report.Omissions.Any(o=>o.Reason.Contains("3D")));Equal(true,report.Omissions.Any(o=>o.Reason.Contains("complete polyline")));
        }));
        test("DWG unknown units require explicit conversion and changed source invalidates preview",()=>Folder(dir=>{
            var path=Path.Combine(dir,"unitless.dwg");SourceDwg(path,UnitsType.Unitless);Throws<ArgumentException>(()=>DwgDraftImporter.Preview(path,new("Imported")));var report=DwgDraftImporter.Preview(path,new("Imported"){InchesPerUnit=12});Equal(new Length(1440),report.Annotations[0].End.X);SourceDwg(path,UnitsType.Inches,true);Throws<IOException>(()=>report.Accept(true));
        }));
        test("DWG import is atomic undoable recoverable and reexports native editable geometry",()=>Folder(dir=>{
            var path=Path.Combine(dir,"source.dwg");SourceDwg(path);var report=DwgDraftImporter.Preview(path,new("Imported"));var w=ProjectWorkspace.New("Import test");var before=w.Project;var transaction=w.PreviewDrawingImport(report.Accept(true));Equal(before,w.Project);Equal(false,w.CanUndo);w.ApplyDetailing(transaction);Equal(8,w.Project.Annotations.Length);var after=ProjectStorage.Serialize(w.Project);w.Undo();Equal(before,w.Project);w.Redo();Equal(after,ProjectStorage.Serialize(w.Project));Throws<InvalidOperationException>(()=>w.ApplyDetailing(transaction));
            var saved=Path.Combine(dir,"project.joist.json");w.Save(saved);Equal(after,ProjectStorage.Serialize(ProjectWorkspace.Open(saved).Project));var recovery=ProjectRecoveryStorage.Deserialize(ProjectRecoveryStorage.Serialize(new(ProjectRecovery.CurrentSchemaVersion,DateTimeOffset.UtcNow,saved,w.Project)));Equal(after,ProjectStorage.Serialize(recovery.Project));
            var output=Path.Combine(dir,"result.dwg");DwgExporter.Save(output,w.Project,new("Imported",null));var cad=DwgReader.Read(output);Equal(true,cad.ModelSpace.Entities.OfType<Line>().Count()>=6);Equal(true,cad.ModelSpace.Entities.OfType<MText>().Any(t=>t.PlainText=="SYNTHETIC IMPORT"));
        }));
        test("DWG preview refuses nonpositive scale and transactional import refuses duplicate IDs",()=>Folder(dir=>{
            var path=Path.Combine(dir,"source.dwg");SourceDwg(path);Throws<ArgumentException>(()=>DwgDraftImporter.Preview(path,new("Imported"){Scale=0}));var report=DwgDraftImporter.Preview(path,new("Imported"));var w=ProjectWorkspace.New("Test");Throws<ArgumentException>(()=>w.PreviewDrawingImport([report.Annotations[0],report.Annotations[0]]));Equal(false,w.CanUndo);Equal(0,w.Project.Annotations.Length);
        }));
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var source=Path.Combine(folder,"synthetic-import-source.dwg");SourceDwg(source,includeUnsupported:true);var preview=DwgDraftImporter.Preview(source,new("Imported"));var w=ProjectWorkspace.New("Native DWG import study");w.ApplyDetailing(w.PreviewDrawingImport(preview.Accept(true)));ProjectStorage.Save(Path.Combine(folder,"native-import-study.joist.json"),w.Project);
        var report=DwgExporter.Save(Path.Combine(folder,"native-import-result.dwg"),w.Project,new("Imported",null));File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"native-import-result",report}},new JsonSerializerOptions{WriteIndented=true}));File.WriteAllText(Path.Combine(folder,"import-preview.txt"),preview.Summary);
        ExcelListExporter.Save(Path.Combine(folder,"selected-divisions.xlsx"),Lists(),new(["B","A"]));ExcelListExporter.Save(Path.Combine(folder,"selected-metric.xlsx"),Lists(),new(["A","B"]){Metric=true,ListByDivision=false,IncludeDescriptionSheet=false,IncludeNotes=false});
        ProjectTemplateStorage.Save(Path.Combine(folder,"office-defaults.joist-template.json"),ProjectTemplate.Capture(Lists(),"Office defaults"));
    }
    private static XDocument ReadXml(ZipArchive zip,string path){using var stream=zip.GetEntry(path)!.Open();return XDocument.Load(stream);}
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),"joist-file-workflow-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action)where T:Exception{try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
