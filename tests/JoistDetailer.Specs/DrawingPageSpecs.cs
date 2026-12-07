using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp;
using ACadSharp.Blocks;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Types.Units;
using CSMath;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class DrawingPageSpecs
{
    internal static ProjectSnapshot Demo()=>AlignmentDraftingSpecs.Demo() with {ProjectName="Additional pages and CAD transfer study",Information=new() {ProjectNumber="TEST-28",AdditionalTitleBoxes=2,OfficeAddress="TEST OFFICE · 100 Sample Street",CheckingDate=new(2026,10,27),Detailer="TEST",Checker="REVIEW"}};
    private static DwgExportOptions Options(ProjectSnapshot p)=>new("Drafting",p.ReferenceSystems[0].Id);
    internal static void Run(Action<string,Action> test)
    {
        test("additional page count and office address persist with schema guard and one undo",()=>{
            var w=ProjectWorkspace.FromSample(AlignmentDraftingSpecs.Demo());var before=ProjectStorage.Serialize(w.Project);var d=ProjectInformationDraft.From(w.Project);d.AdditionalTitleBoxes=5;d.OfficeAddress="Office address";
            w.ReplaceInformation(d.ProjectName,d.ToInformation());var saved=ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project with {SchemaVersion=1}));Equal(14,saved.SchemaVersion);Equal(5,saved.Information.AdditionalTitleBoxes);Equal("Office address",saved.Information.OfficeAddress);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();Equal(5,w.Project.Information.AdditionalTitleBoxes);
        });
        test("invalid page count and overlong address reject without changing project",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);
            foreach(var n in new[]{-1,101})Throws<ArgumentException>(()=>w.ReplaceInformation(w.Project.ProjectName,w.Project.Information with {AdditionalTitleBoxes=n}));
            Throws<ArgumentException>(()=>w.ReplaceInformation(w.Project.ProjectName,w.Project.Information with {OfficeAddress=new('X',501)}));Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("transfer creates TB rows separately and respects explicit no-grid plan settings",()=>{
            var p=Demo();p=p with {Plans=p.Plans.SetItem(0,p.Plans[0] with {ReferenceSystemId=null})};var profile=DwgTransfer.Create(p);Equal(3,profile.Sheets.Length);Equal(null,profile.Sheets[0].ReferenceSystemId);Equal("TB1",profile.Sheets[1].Level);Equal("TB2",profile.Sheets[2].FileName);Equal(null,profile.Sheets[1].Plan);Equal(1,p.Plans.Length);
        });
        test("extra pages work even when the source model is not ready for final export",()=>Folder(folder=>{
            var p=CombinedTransferSpecs.Demo();var profile=new DwgTransferProfile {Sheets=[DwgTransfer.AdditionalSheet(1)]};var saved=DwgTransfer.Save(folder,"Pages",p,profile).Single();Equal(true,saved.Report.CanExport);Equal(0,saved.Report.PendingMarks);Equal(0,saved.Report.ModelEntities);Equal("AdditionalTitleBox",saved.Report.OutputKind);
            var d=DwgReader.Read(Path.Combine(folder,"Pages",saved.File));Equal(0,d.ModelSpace.Entities.Count);Equal(false,d.PaperSpace.Entities.OfType<Viewport>().Any(v=>v.Layer.Name==DwgExporter.ViewportLayer));Equal(true,d.PaperSpace.Entities.OfType<TextEntity>().Any(t=>t.Value.Contains("ADDITIONAL DRAWING PAGE")));
        }));
        test("empty ordinary plan is still rejected instead of silently exporting a title page",()=>{
            var p=Demo() with {Joists=[],Supports=[],Annotations=[],ConstructionLines=[],GridDimensions=[]};
            Throws<InvalidOperationException>(()=>DwgExporter.Preview(p,new("Drafting",null)));
            Throws<ArgumentException>(()=>DwgExporter.Preview(Demo(),new("Drafting",null){AdditionalTitleBox=true}));
        });
        test("generated title pages contain selected title page count dates status and address",()=>Folder(folder=>{
            var p=Demo();var s=DwgTransfer.AdditionalSheet(1);s.Title="JOIST SECTIONS";s.SheetNumber="JE4.0";s.Revision="B";s.PageNumber=4;s.Size=SheetSize.Small18x24;
            var profile=new DwgTransferProfile {Sheets=[s],TotalPages=8,AddOfficeAddress=true,CheckingDate="2026-10-27",UseDate="2026-10-28"};var result=DwgTransfer.Save(folder,"Pages",p,profile).Single();var text=string.Join("\n",DwgReader.Read(Path.Combine(folder,"Pages",result.File)).PaperSpace.Entities.OfType<TextEntity>().Select(t=>t.Value));
            foreach(var token in new[]{"JOIST SECTIONS","JE4.0","Rev B","Page 4 of 8","FOR APPROVAL","NOT FOR FIELD USE","Checked: 2026-10-27","Sent for use: 2026-10-28","100 Sample Street"})Equal(true,text.Contains(token));Equal(24d,result.Report.SheetWidthInches);Equal(18d,result.Report.SheetHeightInches);
        }));
        test("template pages retain native attributes with edited page numbers and totals",()=>Folder(folder=>{
            var file=Path.Combine(folder,"title.dwg");CombinedTransferSpecs.Template(file);var s=DwgTransfer.AdditionalSheet(2);s.Title="SECTIONS";s.PageNumber=7;
            DwgTransfer.Save(folder,"Pages",Demo(),new() {DefaultTemplate=new(file,"StudyTitle"),Sheets=[s]});var insert=DwgReader.Read(Path.Combine(folder,"Pages","TB2.dwg")).PaperSpace.Entities.OfType<Insert>().Single();Equal("7",insert.Attributes.Single(a=>a.Tag=="PAGE").Value);Equal("7",insert.Attributes.Single(a=>a.Tag=="PAGES").Value);Equal("SECTIONS",insert.Attributes.Single(a=>a.Tag=="TITLE").Value);
        }));
        test("selected row order controls automatic page numbering without mutating project metadata",()=>{
            var p=Demo();var before=ProjectStorage.Serialize(p);var profile=DwgTransfer.Create(p);profile=profile with {Sheets=[profile.Sheets[2],profile.Sheets[0],profile.Sheets[1] with {Include=false}]};var preview=DwgTransfer.Preview(p,profile);Equal("TB2.dwg",preview[0].File);Equal(1,preview[0].Options.SheetInformation!.Page);Equal(2,preview[1].Options.SheetInformation!.Page);Equal(2,preview[1].Options.SheetInformation!.Pages);Equal(before,ProjectStorage.Serialize(p));
        });
        test("invalid totals dates statuses and unknown options fail before any output",()=>{
            var p=Demo();var profile=DwgTransfer.Create(p);
            foreach(var bad in new[]{profile with {TotalPages=1},profile with {TotalPages=0},profile with {CheckingDate="tomorrow"},profile with {ForFieldUse=true},profile with {DimensionLabels=(DwgDimensionLabels)20},profile with {DefaultSize=(SheetSize)20},profile with {Format=3},profile with {Sheets=[profile.Sheets[0] with {PageNumber=0}]}})Throws<ArgumentException>(()=>DwgTransfer.Preview(p,bad));
            Throws<ArgumentException>(()=>DwgTransfer.Preview(p with {Information=new()},profile with {AddOfficeAddress=true}));
        });
        test("show plan size labels drawing extents without changing geometry",()=>Folder(folder=>{
            var p=Demo();var a=DwgExporter.Save(Path.Combine(folder,"a.dwg"),p,Options(p));var b=DwgExporter.Save(Path.Combine(folder,"b.dwg"),p,Options(p) with {ShowPlanSize=true});Equal(a.ModelEntities,b.ModelEntities);Near(a.PlanWidthInches,b.PlanWidthInches);var text=DwgReader.Read(Path.Combine(folder,"b.dwg")).PaperSpace.Entities.OfType<TextEntity>().Single(t=>t.Value.StartsWith("PLAN SIZE:"));Equal(true,text.Value.Contains("drawing extents"));
        }));
        foreach(var version in Enum.GetValues<DwgFileVersion>())
        test("above labels remain separate and retain custom text and geometric measurement "+version,()=>Folder(folder=>{
            var p=Demo();var grouped=Path.Combine(folder,"grouped.dwg");var above=Path.Combine(folder,"above.dwg");DwgExporter.Save(grouped,p,Options(p) with {Version=version});DwgExporter.Save(above,p,Options(p) with {Version=version,DimensionLabels=DwgDimensionLabels.Above});
            var g=DwgReader.Read(grouped);var a=DwgReader.Read(above);var gd=g.Entities.OfType<DimensionLinear>().ToArray();var ad=a.Entities.OfType<DimensionLinear>().ToArray();Equal(gd.Length,ad.Length);Equal(ad.Length,a.Entities.OfType<MText>().Count());
            for(var i=0;i<ad.Length;i++){Near(gd[i].Measurement,ad[i].Measurement);Equal(" ",ad[i].Text);Equal(0,ad[i].Block.Entities.OfType<MText>().Count());var offset=ad[i].TextMiddlePoint-ad[i].DefinitionPoint;Equal(true,-Math.Sin(ad[i].Rotation)*offset.X+Math.Cos(ad[i].Rotation)*offset.Y>0);}
            Equal("EQ.",gd[0].Text);Equal(true,gd[0].TextMiddlePoint.Y<gd[0].DefinitionPoint.Y);Equal(true,a.Entities.OfType<MText>().Any(t=>t.Value=="EQ."));
        }));
        test("per-row dimension setting overrides the transfer default",()=>{
            var p=Demo();var row=DwgTransfer.Create(p).Sheets[0];var preview=DwgTransfer.Preview(p,new(){DimensionLabels=DwgDimensionLabels.Above,Sheets=[row with {DimensionLabels=DwgDimensionLabels.Grouped},row with {FileName="Above"}]});Equal(DwgDimensionLabels.Grouped,preview[0].Options.DimensionLabels);Equal(DwgDimensionLabels.Above,preview[1].Options.DimensionLabels);
        });
        test("profile v2 roundtrip preserves extra pages options per-row overrides and relative reference paths",()=>Folder(folder=>{
            var profile=DwgTransfer.Create(Demo()) with {ShowPlanSize=true,ExternalReferencesOnly=true,AddOfficeAddress=true,OpenCadAutomatically=true,DimensionLabels=DwgDimensionLabels.Above,TotalPages=8};profile.Sheets[0].ExternalReferences=[new(Path.Combine(folder,"source.dwg")){X=12.5m,Y=-24,Scale=2,RotationDegrees=90}];profile.Sheets[2].PageNumber=8;
            var path=Path.Combine(folder,"profile.json");DwgTransfer.SaveProfile(path,profile);Equal(false,File.ReadAllText(path).Contains(folder));var loaded=DwgTransfer.LoadProfile(path);Equal(2,loaded.Format);Equal(true,loaded.ExternalReferencesOnly);Equal(true,loaded.OpenCadAutomatically);Equal(8,loaded.Sheets[2].PageNumber);Equal(12.5m,loaded.Sheets[0].ExternalReferences[0].X);Equal(Path.Combine(folder,"source.dwg"),loaded.Sheets[0].ExternalReferences[0].File);
        }));
        test("legacy v1 profiles load with original grouped labels and no additional settings",()=>Folder(folder=>{
            var path=Path.Combine(folder,"old.json");File.WriteAllText(path,"{\"Format\":1,\"Sheets\":[{\"FileName\":\"Plan\",\"Plan\":\"Drafting\"}]}");var profile=DwgTransfer.LoadProfile(path);Equal(DwgDimensionLabels.Grouped,profile.DimensionLabels);Equal(false,profile.ShowPlanSize);Equal(false,profile.Sheets[0].AdditionalTitleBox);DwgTransfer.SaveProfile(path,profile);Equal(2,DwgTransfer.LoadProfile(path).Format);
        }));
        test("legacy freeform date cannot silently produce an unreadable v2 profile",()=>Folder(folder=>{
            var path=Path.Combine(folder,"profile.json");File.WriteAllText(path,"keep previous profile");
            Throws<ArgumentException>(()=>DwgTransfer.SaveProfile(path,new(){Format=1,CheckingDate="unknown date"}));Equal("keep previous profile",File.ReadAllText(path));
        }));
        test("different reference sources with the same filename receive distinct portable paths",()=>Folder(folder=>{
            var p=Demo();var row=DwgTransfer.Create(p).Sheets[0];Directory.CreateDirectory(Path.Combine(folder,"A"));Directory.CreateDirectory(Path.Combine(folder,"B"));
            var a=Path.Combine(folder,"A","source.dwg");var b=Path.Combine(folder,"B","source.dwg");DwgExporter.Save(a,p,Options(p));DwgExporter.Save(b,p,Options(p) with {DimensionLabels=DwgDimensionLabels.Above});row.ExternalReferences=[new(a),new(b)];
            var result=DwgTransfer.Save(folder,"Copied",p,new(){Sheets=[row],ExternalReferencesOnly=true}).Single();Equal(2,result.Report.ExternalReferences.Length);Equal(2,Directory.GetFiles(Path.Combine(folder,"Copied","References")).Length);
            var loaded=DwgTransfer.LoadProfile(Path.Combine(folder,"Copied","transfer-profile.json"));Equal(true,loaded.Sheets[0].ExternalReferences[0].File!=loaded.Sheets[0].ExternalReferences[1].File);
        }));
        test("external reference overlay is copied unchanged and references-only excludes model entities",()=>Folder(folder=>{
            var p=Demo();var source=Path.Combine(folder,"background.dwg");DwgExporter.Save(source,p,Options(p));var original=File.ReadAllBytes(source);var row=DwgTransfer.Create(p).Sheets[0];row.ExternalReferences=[new(source)];
            var result=DwgTransfer.Save(folder,"Only",p,new(){Sheets=[row],ExternalReferencesOnly=true}).Single();Equal(0,result.Report.Dimensions);Equal(1,result.Report.ModelEntities);Equal("ExternalReferencesOnly",result.Report.OutputKind);
            var drawing=Path.Combine(folder,"Only",result.File);var doc=DwgReader.Read(drawing);var insert=doc.Entities.OfType<Insert>().Single();Equal(BlockTypeFlags.XRef|BlockTypeFlags.XRefOverlay,insert.Block.Flags & (BlockTypeFlags.XRef|BlockTypeFlags.XRefOverlay));Equal("References\\01-background.dwg",insert.Block.BlockEntity.XRefPath);
            Equal(true,original.SequenceEqual(File.ReadAllBytes(Path.Combine(folder,"Only","References","01-background.dwg"))));var profile=DwgTransfer.LoadProfile(Path.Combine(folder,"Only","transfer-profile.json"));Equal(Path.Combine(folder,"Only","References","01-background.dwg"),profile.Sheets[0].ExternalReferences[0].File);
            DwgTransfer.Save(folder,"Again",p,profile);Equal(true,File.Exists(Path.Combine(folder,"Again",result.File)));
        }));
        test("external references preserve source base point rotation offsets and unit scale",()=>Folder(folder=>{
            var p=Demo();var source=Path.Combine(folder,"background.dwg");DwgExporter.Save(source,p,Options(p));var original=DwgReader.Read(source);original.Header.InsUnits=UnitsType.Feet;original.Header.ModelSpaceInsertionBase=new(10,20,0);DwgWriter.Write(source,original);
            var output=Path.Combine(folder,"result.dwg");var report=DwgExporter.Save(output,p,Options(p) with {ExternalReferencesOnly=true,AllowDraft=true,ExternalReferences=[new(source){X=120,Y=-30,RotationDegrees=90,Scale=2}]});var d=DwgReader.Read(output);var insert=d.Entities.OfType<Insert>().Single();Near(24,insert.XScale);Near(120,insert.InsertPoint.X);Near(-30,insert.InsertPoint.Y);Near(Math.PI/2,insert.Rotation);Near(10,insert.Block.BlockEntity.BasePoint.X);
            var b=original.ModelSpace.GetBoundingBox();Near((b.Max.Y-b.Min.Y)*24,report.PlanWidthInches);Near(120-24*(b.Max.Y-20),d.Header.ModelSpaceExtMin.X);
        }));
        test("xref-only without attached drawings and unknown reference units reject clearly",()=>Folder(folder=>{
            var p=Demo();Throws<ArgumentException>(()=>DwgTransfer.Preview(p,DwgTransfer.Create(p) with {ExternalReferencesOnly=true}));var source=Path.Combine(folder,"source.dwg");DwgExporter.Save(source,p,Options(p));var d=DwgReader.Read(source);d.Header.InsUnits=UnitsType.Unitless;DwgWriter.Write(source,d);
            Throws<ArgumentException>(()=>DwgExporter.Preview(p,Options(p) with {ExternalReferences=[new(source)]}));Equal(1,DwgExporter.Preview(p,Options(p) with {ExternalReferences=[new(source){InchesPerUnit=1}]}).ExternalReferences.Length);
        }));
        test("missing references and nested dependencies do not publish a partial transfer",()=>Folder(folder=>{
            var p=Demo();var row=DwgTransfer.Create(p).Sheets[0];row.ExternalReferences=[new(Path.Combine(folder,"missing.dwg"))];Throws<FileNotFoundException>(()=>DwgTransfer.Save(folder,"Failed",p,new(){Sheets=[row]}));Equal(false,Directory.Exists(Path.Combine(folder,"Failed")));
            var source=Path.Combine(folder,"source.dwg");DwgExporter.Save(source,p,Options(p));var nested=Path.Combine(folder,"nested.dwg");DwgExporter.Save(nested,p,Options(p) with {ExternalReferences=[new(source)]});row.ExternalReferences=[new(nested)];Throws<ArgumentException>(()=>DwgTransfer.Save(folder,"Failed",p,new(){Sheets=[row]}));Equal(false,Directory.Exists(Path.Combine(folder,"Failed")));
        }));
        test("cancellation during writing removes staged drawings and preserves previous transfers",()=>Folder(folder=>{
            var p=Demo();var profile=DwgTransfer.Create(p);DwgTransfer.Save(folder,"Previous",p,profile);var before=File.ReadAllBytes(Path.Combine(folder,"Previous","TB1.dwg"));using var c=new CancellationTokenSource();
            Throws<OperationCanceledException>(()=>DwgTransfer.Save(folder,"Cancelled",p,profile,c.Token,s=>{if(s.StartsWith("Writing 2/"))c.Cancel();}));Equal(false,Directory.Exists(Path.Combine(folder,"Cancelled")));Equal(0,Directory.GetDirectories(folder,".jd-transfer-*").Length);Equal(true,before.SequenceEqual(File.ReadAllBytes(Path.Combine(folder,"Previous","TB1.dwg"))));
        }));
        test("reference changes between preview and copying abort before publishing",()=>Folder(folder=>{
            var p=Demo();var source=Path.Combine(folder,"source.dwg");DwgExporter.Save(source,p,Options(p));var row=DwgTransfer.Create(p).Sheets[0];row.ExternalReferences=[new(source)];var changed=false;
            Throws<IOException>(()=>DwgTransfer.Save(folder,"Changed",p,new(){Sheets=[row,DwgTransfer.AdditionalSheet(1)]},progress:s=>{if(s.StartsWith("Checking 2/")&&!changed){File.AppendAllText(source,"changed");changed=true;}}));Equal(false,Directory.Exists(Path.Combine(folder,"Changed")));Equal(0,Directory.GetDirectories(folder,".jd-transfer-*").Length);
        }));
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var p=Demo();ProjectStorage.Save(Path.Combine(folder,"additional-pages-demo.joist.json"),p);
        var template=Path.GetFullPath(Path.Combine(folder,"synthetic-title-block.dwg"));CombinedTransferSpecs.Template(template);
        var source=Path.GetFullPath(Path.Combine(folder,"source-reference.dwg"));DwgExporter.Save(source,p,Options(p));
        foreach(var v in Enum.GetValues<DwgFileVersion>())
        {
            var plan=DwgTransfer.Create(p).Sheets[0];var page=DwgTransfer.AdditionalSheet(1);page.Title="JOIST SECTIONS";page.SheetNumber="JE4.0";
            var templated=DwgTransfer.AdditionalSheet(2);templated.Title="TEMPLATE PAGE";templated.Template=new(template,"StudyTitle");
            var profile=new DwgTransferProfile {Version=v,ShowPlanSize=true,AddOfficeAddress=true,CheckingDate="2026-10-27",UseDate="2026-10-28",Sheets=[plan with {FileName="Plan-Grouped"},plan with {FileName="Plan-Above",DimensionLabels=DwgDimensionLabels.Above},page,templated,plan with {FileName="Plan-WithReference",ExternalReferences=[new(source){X=24,Y=12,Scale=.5m}]}]};
            DwgTransfer.Save(folder,v.ToString(),p,profile);
            DwgTransfer.Save(folder,v+"-ReferencesOnly",p,profile with {ExternalReferencesOnly=true,Sheets=[plan with {FileName="Only-References",ExternalReferences=[new(source){X=120,Y=-30,RotationDegrees=90,Scale=.5m}]}]});
        }
    }
    private static void Folder(Action<string> action){var p=Path.Combine(Path.GetTempPath(),"jd-pages-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);try{action(p);}finally{Directory.Delete(p,true);}}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Near(double expected,double actual){if(Math.Abs(expected-actual)>1e-6)throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action)where T:Exception{try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
