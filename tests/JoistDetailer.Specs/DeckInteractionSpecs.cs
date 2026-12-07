using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class DeckInteractionSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static ImmutableArray<DimensionReferenceLine> Boundary()=>[
        new(new(Guid.NewGuid()),"Bottom",P(-20,0),P(260,0)),new(new(Guid.NewGuid()),"Right",P(240,-20),P(240,140)),
        new(new(Guid.NewGuid()),"Top",P(260,120),P(-20,120)),new(new(Guid.NewGuid()),"Left",P(0,140),P(0,-20))];
    internal static ProjectSnapshot Demo()
    {
        var lines=Boundary();var w=ProjectWorkspace.FromSample(new ProjectSnapshot(1,"Deck canvas interactions — synthetic",[]){Plans=[new(Guid.NewGuid(),"Deck","Deck interactions","D3","")],
            ConstructionLines=lines.Select(l=>new ConstructionLine(l.Reference.ElementId,"Deck",l.Name,l.Start,l.End)).ToImmutableArray()});
        var data=DeckZoneSpecs.Rectangle() with {Boundary=DeckZoneInteractions.Perimeter(lines),BoundarySources=lines.Select(l=>l.Reference).ToImmutableArray(),EdgeOffsets=[new(4),new(0),new(-6),new(0)]};
        data=DeckZoneInteractions.Assign(data,["0:0","1:0"],"B2",true,"22",new("Bundle supplier","Bundle deck type","02"));
        var zone=DeckZones.Create("Deck","Picked perimeter",data);w.ApplyDetailing(w.PreviewDeckZone(w.Project,zone));
        w.AddAnnotation(DeckDrafting.CreateZoneEdge(w.Project,zone.Id,0,.25m));w.AddAnnotation(DeckDrafting.CreateZoneEdge(w.Project,zone.Id,1,.5m));w.AddAnnotation(DeckDrafting.CreateZoneEdge(w.Project,zone.Id,2,.75m,true));
        w.ApplyDetailing(w.PreviewDeckEdgeOffset(w.Project,zone.Id,0,new(12),new(2),false,.25m));return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("deck perimeter element selection intersects ordered lines and records source identities",()=>{var lines=Boundary();var boundary=DeckZoneInteractions.Perimeter(lines);Eq(true,boundary.SequenceEqual(new[]{P(0,0),P(240,0),P(240,120),P(0,120)}));var p=Demo();p.Validate();Eq(4,p.Annotations.Single(a=>a.DeckZone is not null).DeckZone!.BoundarySources.Length);});
        test("deck perimeter selection rejects repeated parallel and unordered edges without editing",()=>{var lines=Boundary();Throws(()=>DeckZoneInteractions.Perimeter(lines.Take(2)));Throws(()=>DeckZoneInteractions.Perimeter([lines[0],lines[2],lines[1],lines[3]]));Throws(()=>DeckZoneInteractions.Perimeter(lines.Add(lines[0])));});
        test("deck canvas sheet hit and rectangle selection use actual sheet polygons",()=>{var d=DeckZoneSpecs.Rectangle();var sheets=DeckZones.Layout(d).Sheets;Eq(true,DeckZoneInteractions.Contains(sheets[0],P(20,20)));Eq(false,DeckZoneInteractions.Contains(sheets[0],P(20,40)));Eq("0:0",string.Join(",",DeckZoneInteractions.InRectangle(d,P(-1,-1),P(241,37),false)));Eq("1:0",string.Join(",",DeckZoneInteractions.InRectangle(d,P(20,40),P(30,50),true)));Eq(0,DeckZoneInteractions.InRectangle(d,P(300,300),P(320,320),true).Length);});
        test("deck selected sheet reassignment preserves unselected memberships and quantity",()=>{var data=DeckZoneInteractions.Assign(DeckZoneSpecs.Rectangle(),["0:0","1:0"],"B2",true,"22");data=DeckZoneInteractions.Assign(data,["1:0","2:0"],"B3",false,"");var s=DeckZones.Layout(data).Sheets;Eq(4,s.Length);Eq("B2,B3,B3,1",string.Join(",",s.Select(x=>x.BundleNumber)));Eq(true,DeckZoneInteractions.Properties(data,"B2").ShowGauge);Throws(()=>DeckZoneInteractions.Assign(data,["missing"],"X",false,""));});
        test("deck offset dialog preview combines extension and linked EOD in one cancel and undo boundary",()=>{var w=ProjectWorkspace.FromSample(DeckZoneSpecs.Demo());var zone=w.Project.Annotations[0];var before=ProjectStorage.Serialize(w.Project);var preview=w.PreviewDeckEdgeOffset(w.Project,zone.Id,0,new(6),new(2),true,.25m);Eq(before,ProjectStorage.Serialize(w.Project));Eq(2,preview.Result.Annotations.Length);w.ApplyDetailing(preview);var dim=w.Project.Annotations.Single(a=>a.EdgeOfDeck is not null).Geometry(w.Project).Dimensions.Single();Eq(P(60,0),dim.Start);Eq(P(60,-6),dim.End);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("deck zone EOD resolves changed outward inward and zero offsets with stable captured length",()=>{var p=Demo();var edge=p.Annotations.Single(a=>a.EdgeOfDeck?.ZoneEdge?.EdgeIndex==0);Eq(new Length(4),edge.EdgeOfDeck!.Length);Eq(new Length(12),DeckDrafting.ZoneEdge(p,edge).Length);Eq(P(60,-12),edge.Geometry(p).Dimensions[0].End);var zero=p.Annotations.Single(a=>a.EdgeOfDeck?.ZoneEdge?.EdgeIndex==1).Geometry(p);Eq(0,zero.Dimensions.Length);Eq(true,zero.Labels.Single().Text.EndsWith("EOD"));var inward=p.Annotations.Single(a=>a.EdgeOfDeck?.ZoneEdge?.EdgeIndex==2).Geometry(p).Dimensions.Single();Eq(P(60,120),inward.Start);Eq(P(60,114),inward.End);Eq(true,inward.DisplayText.EndsWith("EOS"));});
        test("deck bundle gauge is literal and rendered only for the selected bundle",()=>{var p=Demo();var labels=p.Annotations.Single(a=>a.DeckZone is not null).Geometry(p).Labels;Eq(1,labels.Count(l=>l.Text.Contains("22 GA")));Eq(2,labels.Length);Eq(5,p.DeckSchedule!.Pages.SelectMany(p=>p.Bundles).Sum(b=>b.Quantity));Eq(2,p.DeckSchedule.Pages.Length);});
        test("deck interaction provenance and live zone dimensions survive storage without becoming member dependencies",()=>{var p=Demo();var text=ProjectStorage.Serialize(p);var restored=ProjectStorage.Deserialize(text);Eq(text,ProjectStorage.Serialize(restored));Eq(true,restored.Annotations.Where(a=>a.EdgeOfDeck is not null).All(a=>a.Members.IsEmpty));Eq(4,restored.Annotations.Single(a=>a.DeckZone is not null).DeckZone!.BoundarySources.Length);});
        foreach(var v in Enum.GetValues<DwgFileVersion>())test("deck interaction native output retains gauge editable live dimensions and zero witness "+v,()=>Temp(dir=>{var path=Path.Combine(dir,"deck.dwg");DwgExporter.Save(path,Demo(),new("Deck",null){Version=v,AllowDraft=true});var doc=DwgReader.Read(path);Eq(2,doc.ModelSpace.Entities.OfType<DimensionLinear>().Count(d=>d.Text.Contains("EOD")||d.Text.Contains("EOS")));Eq(true,doc.ModelSpace.Entities.OfType<MText>().Any(t=>t.Value.Contains("22 GA")));Eq(true,doc.ModelSpace.Entities.OfType<MText>().Any(t=>t.Value.Contains("EOD")));}));
    }
    internal static void WriteSamples(string directory)
    {Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"deck-interactions-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"deck-interactions.xlsx"),p);var reports=new Dictionary<string,DwgExportReport>();foreach(var v in Enum.GetValues<DwgFileVersion>())reports["deck-interactions-"+v]=DwgExporter.Save(Path.Combine(directory,"deck-interactions-"+v+".dwg"),p,new("Deck",null){Version=v,AllowDraft=true});File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));}
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception ex)when(ex is ArgumentException or InvalidOperationException){return;}throw new Exception("Expected rejection.");}
    private static void Temp(Action<string> action){var path=Path.Combine(Path.GetTempPath(),"deck-interaction-"+Guid.NewGuid());Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
}
