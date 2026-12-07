using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using ACadSharp.Types.Units;
using CSMath;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class CombinedTransferSpecs
{
    internal static ProjectSnapshot Demo()
    {
        var p=MarkingSpecs.Demo();
        var w=ProjectWorkspace.FromSample(p with {ProjectName="Combined marking and template study",Supports=p.Supports.Select(s=>TestReferenceData.Support(s with {Kind=SupportKind.JoistGirder,Section="TEST GIRDER",DivisionId="01"})).ToImmutableArray(),
            Plans=[new(Guid.NewGuid(),"Demo","JOIST AND GIRDER PLAN","J1","A") {Elevation=Length.Zero}],Information=new() {ProjectNumber="TEST-27",Customer="SYNTHETIC STUDY",Detailer="TEST",Checker="REVIEW"}});
        foreach(var s in w.Supports.ToArray()) w.ApplyDetailing(w.PreviewGirderDetails(s.Id,s.Section!,new(new(36),new(new(2),"TEST",new(1),new(5),null,new(3)),new(new(2),"TEST",new(1),new(5),null,new(3)),w.GirderPanelsFromJoists(s.Id),[])));
        return w.Project;
    }
    private static ProjectWorkspace W()=>ProjectWorkspace.FromSample(Demo());
    private static ProjectSnapshot Marked()=>CombinedPieceMarker.Preview(Demo(),new()).Result;
    internal static void Template(string path,bool metric=false,bool unknownUnits=false)
    {
        var d=new CadDocument(ACadVersion.AC1027);d.Header.InsUnits=unknownUnits?UnitsType.Unitless:metric?UnitsType.Millimeters:UnitsType.Inches;
        foreach(var table in d.TableStyles) foreach(var cell in table.CellStyles.Concat(new[]{table.TableCellStyle,table.DataCellStyle,table.HeaderCellStyle,table.TitleCellStyle})) cell.TextStyle=d.TextStyles[TextStyle.DefaultName];
        var k=metric?25.4:1;var layer=new Layer("GRID") {Color=new Color((short)2)};d.Layers.Add(layer);
        var logo=new BlockRecord("StudyLogo");logo.Entities.Add(new Circle {Center=new XYZ(0,0,0),Radius=.15*k,Layer=layer});d.BlockRecords.Add(logo);
        foreach(var name in new[]{"StudyTitle","AlternateTitle"})
        {
            var b=new BlockRecord(name) {Units=d.Header.InsUnits};b.BlockEntity.BasePoint=new XYZ(2*k,3*k,0);
            var corners=new[]{new XYZ(.25*k,.25*k,0),new XYZ(35.75*k,.25*k,0),new XYZ(35.75*k,23.75*k,0),new XYZ(.25*k,23.75*k,0)};
            for(var i=0;i<4;i++)b.Entities.Add(new Line(corners[i],corners[(i+1)%4]) {Layer=layer});
            b.Entities.Add(new Insert(logo) {InsertPoint=new XYZ(35*k,.75*k,0)});
            int n=0;
            foreach(var tag in new[]{"PROJECT","TITLE","SHEET","CUSTOM","FOR_APPROVAL","NOT_FOR_FIELD_USE","PAGE","PAGES"})
                b.Entities.Add(new AttributeDefinition {Tag=tag,Value="DEFAULT-"+tag,InsertPoint=new XYZ((.5+n++*4)*k,.7*k,0),Height=.1*k,Layer=layer,Style=d.TextStyles[TextStyle.DefaultName]});
            b.Entities.Add(new TextEntity {Value=name+" — synthetic template",InsertPoint=new XYZ(.5*k,1*k,0),Height=.1*k,Layer=layer,Style=d.TextStyles[TextStyle.DefaultName]});
            d.BlockRecords.Add(b);
        }
        DwgWriter.Write(path,d);typeof(DwgExporter).Assembly.GetType("JoistDetailer.Export.DwgHeaderCompatibility")!.GetMethod("NormalizeGeneratedFile",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.Invoke(null,[path]);
    }
    internal static void Run(Action<string,Action> test)
    {
        test("combined marking groups joists and girders in one atomic undoable preview",()=>{
            var w=W();var before=ProjectStorage.Serialize(w.Project);var preview=w.PreviewCombinedMarks(new());Equal(20,preview.Changes.Length);Equal(before,ProjectStorage.Serialize(w.Project));Equal(0,preview.RemainingReviewCount);
            w.ApplyCombinedMarks(preview);Equal("G1",w.Supports[0].GirderMark!.PieceMark);Equal("J1",w.Project.Joists[0].PieceMark);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();Throws<InvalidOperationException>(()=>w.ApplyCombinedMarks(preview));
        });
        test("combined marking selected mixed kinds and disabled kinds preserve everything outside scope",()=>{
            var p=Demo();var j=p.Joists[0];var g=p.Supports[0];var o=new CombinedMarkingOptions {Common=new() {SelectedOnly=true,SelectedIds=[j.Id,g.Id]}};
            var r=CombinedPieceMarker.Preview(p,o);Equal(2,r.Changes.Length);Equal(p.Joists[1],r.Result.Joists[1]);Equal(p.Supports[1],r.Result.Supports[1]);
            Equal(1,CombinedPieceMarker.Preview(p,o with {Joists=false}).Changes.Length);Equal(1,CombinedPieceMarker.Preview(p,o with {Girders=false}).Changes.Length);
        });
        test("combined marker division scope and invalid selections are explicit",()=>{
            var p=Demo();p=p with {Supports=p.Supports.SetItem(1,p.Supports[1] with {DivisionId="02"})};
            Equal(1,CombinedPieceMarker.Preview(p,new() {Common=new() {DivisionId="02"}}).Changes.Length);
            Throws<ArgumentException>(()=>CombinedPieceMarker.Preview(p,new() {Joists=false,Girders=false}));
            Throws<ArgumentException>(()=>CombinedPieceMarker.Preview(p,new() {GirderPrefix="j"}));
            Throws<ArgumentException>(()=>CombinedPieceMarker.Preview(p,new() {Common=new() {SelectedOnly=true,SelectedIds=[Guid.NewGuid()]}}));
            Throws<ArgumentException>(()=>CombinedPieceMarker.Preview(p,new() {Common=new() {DivisionId="missing"}}));
        });
        test("missing girder details stop combined marking before any joist mutation",()=>{
            var p=Demo();p=p with {Supports=p.Supports.SetItem(0,p.Supports[0] with {GirderDetail=null})};
            Throws<ArgumentException>(()=>CombinedPieceMarker.Preview(p,new()));Equal(true,p.Joists.All(j=>j.IsTemporaryMark));Equal(18,CombinedPieceMarker.Preview(p,new() {Girders=false}).Changes.Length);
        });
        test("combined marker retains existing marks and controls regrouping within the scope",()=>{
            var p=Marked();p=p with {Supports=p.Supports.SetItem(1,p.Supports[1] with {GirderMark=null})};
            var common=new PieceMarkingOptions {ReplaceExisting=false};var r=CombinedPieceMarker.Preview(p,new() {Common=common});Equal("G1",r.Result.Supports[1].GirderMark!.PieceMark);
            var separate=CombinedPieceMarker.Preview(p,new() {Common=common with {RegroupWithRetainedItems=false}});Equal("G2",separate.Result.Supports[1].GirderMark!.PieceMark);Equal(p.Joists[0],separate.Result.Joists[0]);
        });
        test("combined selected regroup respects other girder marks and issued history",()=>{
            var w=ProjectWorkspace.FromSample(Marked());w.RecordIssue("A","Test","Test");var history=w.Project.Issues[0];var before=w.Project;
            w.ApplyCombinedMarks(w.PreviewCombinedMarks(new()));Equal(before.Joists[0].PieceMark,w.Project.Joists[0].PieceMark);Equal("G1",w.Supports[1].GirderMark!.PieceMark);
            var s=w.Supports[1];w.ReplaceSupport(s with {GirderDetail=s.GirderDetail! with {Depth=new(40)}});w.ApplyCombinedMarks(w.PreviewCombinedMarks(new()));Equal("G2",w.Supports[1].GirderMark!.PieceMark);Equal(history,w.Project.Issues[0]);
        });
        test("combined marking level order uses elevations and corner controls girder group order",()=>{
            var p=Demo();p=p with {Joists=[],Supports=p.Supports.SetItem(1,p.Supports[1] with {GirderDetail=p.Supports[1].GirderDetail! with {Depth=new(40)}})};
            Equal("G1",CombinedPieceMarker.Preview(p,new() {Common=new() {Corner=MarkScanCorner.TopLeft}}).Result.Supports[1].GirderMark!.PieceMark);
            p=p with {Supports=p.Supports.SetItem(0,p.Supports[0] with {PlanId="Upper"}),Plans=p.Plans.Add(new(Guid.NewGuid(),"Upper","","","") {Elevation=new(120)})};
            Equal("G1",CombinedPieceMarker.Preview(p,new() {Common=new() {LevelOrder=MarkLevelOrder.TopToBottom}}).Result.Supports[0].GirderMark!.PieceMark);
            Equal("G1",CombinedPieceMarker.Preview(p,new() {Common=new() {LevelOrder=MarkLevelOrder.BottomToTop}}).Result.Supports[1].GirderMark!.PieceMark);
            p=p with {Plans=p.Plans.SetItem(0,p.Plans[0] with {Elevation=null})};Equal(1,CombinedPieceMarker.Preview(p,new()).Warnings.Length);
        });
        test("combined marking is idempotent and shared prefixes cannot collide",()=>{
            var p=Marked();var again=CombinedPieceMarker.Preview(p,new());Equal(ProjectStorage.Serialize(p),ProjectStorage.Serialize(again.Result));
            var j=PieceMarker.Preview(p,new(){JoistPrefix="G",TiePrefix="TG"}).Result;Equal(false,j.Joists.Any(x=>x.PieceMark=="G1"));
            var r=CombinedPieceMarker.Preview(j,new());Equal(0,r.RemainingReviewCount);
        });
        test("DWG template inspection lists named blocks and attribute tags",()=>Folder(folder=>{
            var path=Path.Combine(folder,"title.dwg");Template(path);var info=DwgTemplates.Inspect(path);Equal(true,info.Blocks.Any(b=>b.Name=="StudyTitle" && b.Tags.Contains("PROJECT")));Equal(64,info.Sha256.Length);
            Throws<FileNotFoundException>(()=>DwgTemplates.Inspect(Path.Combine(folder,"missing.dwg")));Throws<ArgumentException>(()=>DwgTemplates.Inspect(Path.Combine(folder,"title.dxf")));
        }));
        test("native template block nested geometry and attributes survive both DWG versions",()=>Folder(folder=>{
            var template=Path.Combine(folder,"template.dwg");Template(template);var hash=DwgTemplates.Inspect(template).Sha256;
            foreach(var version in Enum.GetValues<DwgFileVersion>())
            {
                var path=Path.Combine(folder,version+".dwg");var report=DwgExporter.Save(path,Marked(),new("Demo",null){Version=version,Template=new(template,"StudyTitle") {Attributes=new(){["CUSTOM"]="Customer drawing 27"}}});
                Equal("StudyTitle",report.Template!.Block);Equal(hash,report.Template.Sha256);Equal(true,report.Template.FilledTags.Contains("CUSTOM"));
                var doc=DwgReader.Read(path);var insert=doc.PaperSpace.Entities.OfType<Insert>().Single();Equal("StudyTitle",insert.Block.Name);Equal("Customer drawing 27",insert.Attributes.Single(a=>a.Tag=="CUSTOM").Value);
                Equal("J1",insert.Attributes.Single(a=>a.Tag=="SHEET").Value);Equal(1,insert.Block.Entities.OfType<Insert>().Count());Equal(1,insert.Block.Entities.OfType<Insert>().Single().Block.Entities.OfType<Circle>().Count());
                Near(.5,insert.Attributes.Single(a=>a.Tag=="PROJECT").InsertPoint.X);Near(.7,insert.Attributes.Single(a=>a.Tag=="PROJECT").InsertPoint.Y);
            }
            Equal(hash,DwgTemplates.Inspect(template).Sha256);
        }));
        test("millimeter template uses explicit unit conversion and preserves paper attribute position",()=>Folder(folder=>{
            var t=Path.Combine(folder,"mm.dwg");Template(t,true);var path=Path.Combine(folder,"result.dwg");DwgExporter.Save(path,Marked(),new("Demo",null){Template=new(t,"StudyTitle")});var insert=DwgReader.Read(path).PaperSpace.Entities.OfType<Insert>().Single();Near(1/25.4,insert.XScale);Near(.5,insert.Attributes.Single(a=>a.Tag=="PROJECT").InsertPoint.X);Near(.1,insert.Attributes.Single(a=>a.Tag=="PROJECT").Height);
        }));
        test("unknown template units require an explicit scale and invalid blocks or margins fail",()=>Folder(folder=>{
            var t=Path.Combine(folder,"unknown.dwg");Template(t,unknownUnits:true);var p=Marked();
            Throws<ArgumentException>(()=>DwgExporter.Preview(p,new("Demo",null){Template=new(t,"StudyTitle")}));
            Equal(true,DwgExporter.Preview(p,new("Demo",null){Template=new(t,"StudyTitle"){InchesPerUnit=1}}).CanExport);
            Throws<ArgumentException>(()=>DwgExporter.Preview(p,new("Demo",null){Template=new(t,"missing"){InchesPerUnit=1}}));
            Throws<ArgumentException>(()=>DwgExporter.Preview(p,new("Demo",null){Template=new(t,"StudyTitle"){LeftMargin=100,InchesPerUnit=1}}));
        }));
        test("template layers cannot recolor model grids and monochrome applies to imports",()=>Folder(folder=>{
            var t=Path.Combine(folder,"title.dwg");Template(t);var path=Path.Combine(folder,"result.dwg");DwgExporter.Save(path,Marked(),new("Demo",null){Template=new(t,"StudyTitle"),Monochrome=true});var d=DwgReader.Read(path);Equal((short)7,d.Layers["JD_TEMPLATE_GRID"].Color.Index);Equal(true,d.Layers.Contains("GRID"));
        }));
        test("constant template attributes stay native definitions without duplicate visible attributes",()=>Folder(folder=>{
            var t=Path.Combine(folder,"constant.dwg");Template(t);var doc=DwgReader.Read(t);var definition=doc.BlockRecords["StudyTitle"].AttributeDefinitions.Single(a=>a.Tag=="CUSTOM");definition.Flags=AttributeFlags.Constant;definition.Value="KEEP CONSTANT";DwgWriter.Write(t,doc);
            var output=Path.Combine(folder,"result.dwg");DwgExporter.Save(output,Marked(),new("Demo",null){Template=new(t,"StudyTitle"){Attributes=new(){["CUSTOM"]="OVERRIDE"}}});
            var insert=DwgReader.Read(output).PaperSpace.Entities.OfType<Insert>().Single();Equal(false,insert.Attributes.Any(a=>a.Tag=="CUSTOM"));Equal("KEEP CONSTANT",insert.Block.AttributeDefinitions.Single(a=>a.Tag=="CUSTOM").Value);
        }));
        test("external template references reject and preserve an existing destination",()=>Folder(folder=>{
            var t=Path.Combine(folder,"xref.dwg");Template(t);var doc=DwgReader.Read(t);var b=doc.BlockRecords["StudyTitle"];b.BlockEntity.XRefPath="missing-external.dwg";b.BlockEntity.Flags|=ACadSharp.Blocks.BlockTypeFlags.XRef;DwgWriter.Write(t,doc);
            var destination=Path.Combine(folder,"existing.dwg");File.WriteAllText(destination,"previous deliverable");
            Throws<NotSupportedException>(()=>DwgExporter.Save(destination,Marked(),new("Demo",null){Template=new(t,"StudyTitle")}));Equal("previous deliverable",File.ReadAllText(destination));
        }));
        test("native ATTRIB duplicate policy and style references survive corrected writer and reader",()=>Folder(folder=>{
            var t=Path.Combine(folder,"template.dwg");Template(t);var output=Path.Combine(folder,"result.dwg");DwgExporter.Save(output,Marked(),new("Demo",null){Template=new(t,"StudyTitle")});var doc=DwgReader.Read(output);var a=doc.PaperSpace.Entities.OfType<Insert>().Single().Attributes.First();a.KeepDuplicateRecords=1;var tag=a.Tag;DwgWriter.Write(output,doc);var read=DwgReader.Read(output).PaperSpace.Entities.OfType<Insert>().Single().Attributes.Single(a=>a.Tag==tag);Equal((byte)1,read.KeepDuplicateRecords);Equal(true,read.Style.Handle>0);
        }));
        test("transfer row overrides page metadata and template choice and round trips profile paths",()=>Folder(folder=>{
            var t=Path.Combine(folder,"title.dwg");Template(t);var p=Marked();var profile=DwgTransfer.Create(p) with {DefaultTemplate=new(t,"StudyTitle")};
            profile.Sheets[0].Template=new(t,"AlternateTitle");profile.Sheets[0].SheetNumber="E27";profile.Sheets[0].Title="APPROVAL PLAN";
            var file=Path.Combine(folder,"settings.json");DwgTransfer.SaveProfile(file,profile);var loaded=DwgTransfer.LoadProfile(file);Equal(t,loaded.Sheets[0].Template!.File);
            var output=DwgTransfer.Save(folder,"Deliverable",p,loaded);Equal(1,output.Length);var d=DwgReader.Read(Path.Combine(folder,"Deliverable",output[0].File));var insert=d.PaperSpace.Entities.OfType<Insert>().Single();Equal("AlternateTitle",insert.Block.Name);Equal("E27",insert.Attributes.Single(a=>a.Tag=="SHEET").Value);Equal("1",insert.Attributes.Single(a=>a.Tag=="PAGES").Value);Equal("FOR APPROVAL",insert.Attributes.Single(a=>a.Tag=="FOR_APPROVAL").Value);Equal("J1",p.Plans[0].SheetNumber);
        }));
        test("transfer validates all rows before publishing and never overwrites earlier output",()=>Folder(folder=>{
            var p=Marked();var profile=DwgTransfer.Create(p);var first=profile.Sheets[0];
            foreach(var name in new[]{"../escape","CON","A.","bad:name","LPT1.dwg"}) Throws<ArgumentException>(()=>DwgTransfer.ValidateName(name));
            Throws<ArgumentException>(()=>DwgTransfer.Preview(p,profile with {Sheets=[first,first with {FileName=first.FileName.ToUpperInvariant()}]}));
            Throws<ArgumentException>(()=>DwgTransfer.Preview(p,profile with {Sheets=[first with {Include=false}]}));
            Throws<ArgumentException>(()=>DwgTransfer.Preview(p,profile with {ForFieldUse=true}));
            Throws<FileNotFoundException>(()=>DwgTransfer.Save(folder,"Bad",p,profile with {Sheets=[first,first with {FileName="bad",Template=new(Path.Combine(folder,"missing.dwg"),"Block")}] }));Equal(false,Directory.Exists(Path.Combine(folder,"Bad")));
            DwgTransfer.Save(folder,"Good",p,profile);Throws<IOException>(()=>DwgTransfer.Save(folder,"Good",p,profile));Equal(0,Directory.GetDirectories(folder,".jd-transfer-*").Length);
        }));
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var template=Path.Combine(folder,"synthetic-title-block.dwg");Template(template);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"combined-before.joist.json"),p);p=CombinedPieceMarker.Preview(p,new()).Result;ProjectStorage.Save(Path.Combine(folder,"combined-marked.joist.json"),p);ExcelBomExporter.Save(Path.Combine(folder,"combined-marked.xlsx"),p);
        var reports=new Dictionary<string,DwgExportReport>();
        foreach(var v in Enum.GetValues<DwgFileVersion>())foreach(var block in new[]{"StudyTitle","AlternateTitle"})
        {var name=block+"-"+v;reports[name]=DwgExporter.Save(Path.Combine(folder,name+".dwg"),p,new("Demo",null){Version=v,Template=new(template,block) {Attributes=new(){["CUSTOM"]="V27 TEST TEMPLATE"}}});}
        File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
        var metricTemplate=Path.Combine(folder,"synthetic-title-block-mm.dwg");Template(metricTemplate,true);
        foreach(var v in Enum.GetValues<DwgFileVersion>()) {var name="MetricTitle-"+v;reports[name]=DwgExporter.Save(Path.Combine(folder,name+".dwg"),p,new("Demo",null){Version=v,Template=new(metricTemplate,"StudyTitle"){Attributes=new(){["CUSTOM"]="V27 TEST TEMPLATE"}}});}
        File.WriteAllText(Path.Combine(folder,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
        var profile=DwgTransfer.Create(p) with {DefaultTemplate=new(template,"StudyTitle")};DwgTransfer.SaveProfile(Path.Combine(folder,"transfer-profile.json"),profile);
    }
    private static void Folder(Action<string> action){var p=Path.Combine(Path.GetTempPath(),"jd-template-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);try{action(p);}finally{Directory.Delete(p,true);}}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Near(double expected,double actual){if(Math.Abs(expected-actual)>1e-6)throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action)where T:Exception{try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
