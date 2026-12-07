using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class ManualDeckLabelSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        var bundle=new DeckBundle(Guid.NewGuid(),"2","D1",5,new(195));var page=new DeckSchedulePage(Guid.NewGuid(),"Entered supplier","P3615 16 GALV","1",new(36),[bundle],[]);
        var data=new DeckLabelData("P2432 COMPOSITE",new(144),10,"1","D2"){ShowGauge=true,Gauge="22"};
        var label=new DrawingAnnotation(Guid.NewGuid(),"Deck labels",AnnotationKind.ManualDeckLabel,P(10,20),default,"","",1,null,[]){DeckLabel=data,DetailTextHeight=new(6)};
        var linked=label with {Id=Guid.NewGuid(),Start=P(220,20),TextRotationDegrees=90,DeckLabel=data with {BundleId=bundle.Id,ShowGauge=false,UseAtAbbreviation=true}};
        var p=new ProjectSnapshot(1,"Manual deck labels — synthetic",[]){Plans=[new(Guid.NewGuid(),"Deck labels","Entered deck labels","D1","")],DeckSchedule=new([page]),Annotations=[label,linked]};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("manual deck label retains entered fields and has no quantity effect",()=>{var p=Demo();var a=p.Annotations[0];Eq("P2432 COMPOSITE / 22 GA\n10 PCS 12'-0\"\nBundle 1 / Mark D2",DeckLabels.Text(p,a.DeckLabel!));Eq(5,p.DeckSchedule!.Pages[0].Bundles[0].Quantity);Eq(1,a.Quantity);Eq(0,BomProjection.BuildDraft(p).Count());});
        test("linked deck label follows current bundle product quantity length and mark",()=>{var p=Demo();var page=p.DeckSchedule!.Pages[0];var b=page.Bundles[0];var next=p with {DeckSchedule=p.DeckSchedule with {Pages=[page with {Product="Changed type",Bundles=[b with {Quantity=7,Length=new(120),Mark="D7"}]}]}};next.Validate();var text=DeckLabels.Text(next,p.Annotations[1].DeckLabel!);Eq(true,text.Contains("Changed type"));Eq(true,text.Contains("7 @ 10'-0\""));Eq(true,text.Contains("Mark D7"));});
        test("hidden deck label remains stored but exports no label geometry",()=>{var p=Demo();var a=p.Annotations[0] with {DeckLabel=p.Annotations[0].DeckLabel! with {Visible=false}};Eq(0,a.Geometry(p).Labels.Length);Eq(true,DeckLabels.Text(p,a.DeckLabel!).Contains("P2432"));});
        test("deck labels reject unknown links and missing displayed gage",()=>{var p=Demo();var a=p.Annotations[0];Throws(()=>(p with {Annotations=[a with {DeckLabel=a.DeckLabel! with {BundleId=Guid.NewGuid()}}]}).Validate());Throws(()=>(p with {Annotations=[a with {DeckLabel=a.DeckLabel! with {Gauge=""}}]}).Validate());Throws(()=>(p with {DeckSchedule=null}).Validate());});
        test("manual deck label rotation positioning and edit undo survive storage",()=>{var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var a=w.Project.Annotations[0];var moved=CanvasDetailing.MoveLabel(a,P(100,150)) with {TextRotationDegrees=45};w.ApplyDetailing(w.PreviewCanvasDetail(w.Project,moved));Eq(P(100,150),w.Project.Annotations[0].Geometry(w.Project).Labels[0].At);Eq(45m,w.Project.Annotations[0].Geometry(w.Project).Labels[0].RotationDegrees);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));Eq(before,ProjectStorage.Serialize(ProjectStorage.Deserialize(before)));});
        test("deck label plan copy retains project-wide bundle reference without duplicating quantities",()=>{var w=ProjectWorkspace.FromSample(Demo());var next=w.PreviewCopyPlan("Deck labels","Copied deck").Result;var linked=next.Annotations.Single(a=>a.Plan=="Copied deck" && a.DeckLabel?.BundleId is not null);Eq(w.Project.Annotations[1].DeckLabel!.BundleId,linked.DeckLabel!.BundleId);Eq(1,next.DeckSchedule!.Pages[0].Bundles.Length);Eq(true,DeckLabels.Text(next,linked.DeckLabel).Contains("5 @"));});
        foreach(var version in Enum.GetValues<DwgFileVersion>())test("manual deck labels export native rotated editable text "+version,()=>Temp(dir=>{var p=Demo();var file=Path.Combine(dir,"deck-label.dwg");DwgExporter.Save(file,p,new("Deck labels",null){Version=version,AllowDraft=true});var doc=DwgReader.Read(file);Eq(true,doc.ModelSpace.Entities.OfType<MText>().Any(t=>t.Value.Contains("P3615") && Math.Abs(t.Rotation-Math.PI/2)<.000001));Eq(true,doc.ModelSpace.Entities.OfType<MText>().Any(t=>t.Value.Contains("P2432")));}));
    }
    internal static void WriteSamples(string directory){Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"manual-deck-labels-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"manual-deck-labels.xlsx"),p);var reports=new Dictionary<string,DwgExportReport>();foreach(var v in Enum.GetValues<DwgFileVersion>())reports["manual-deck-labels-"+v]=DwgExporter.Save(Path.Combine(directory,"manual-deck-labels-"+v+".dwg"),p,new("Deck labels",null){Version=v,AllowDraft=true});File.WriteAllText(Path.Combine(directory,"export-reports.json"),System.Text.Json.JsonSerializer.Serialize(reports,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
    private static void Temp(Action<string> action){var dir=Path.Combine(Path.GetTempPath(),"decklabel-spec-"+Guid.NewGuid());Directory.CreateDirectory(dir);try{action(dir);}finally{Directory.Delete(dir,true);}}
}
