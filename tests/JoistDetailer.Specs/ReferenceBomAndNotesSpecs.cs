using System.Collections.Immutable;
using System.IO.Compression;
using System.Xml.Linq;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class ReferenceBomAndNotesSpecs
{
    internal static ProjectSnapshot Fixture()
    {
        var p=FileWorkflowSpecs.Lists();
        return p with {NoteLibrary=p.NoteLibrary.Add(new(Guid.NewGuid(),"TYP1","SHOP PAINT PER CONTRACT DOCUMENTS",ProjectNoteType.TypicalJoist,"r1",true))};
    }
    private static NoteLibraryRow[] Rows(ProjectWorkspace w)=>w.NoteLibrary.Where(n=>n.IsCurrent).Select(NoteLibraryRow.From).ToArray();
    internal static void Run(Action<string,Action> test)
    {
        test("reference BOM default contains only the requested list and observed column order",()=>Folder(dir=>{
            var p=Fixture();var before=ProjectStorage.Serialize(p);var file=Path.Combine(dir,"reference.xlsx");ExcelListExporter.Save(file,p,new(["A","B"]){ListByDivision=false});using var zip=ZipFile.OpenRead(file);
            Equal("Joist BOM Print",string.Join(",",Xml(zip,"xl/workbook.xml").Descendants().Where(e=>e.Name.LocalName=="sheet").Select(e=>e.Attribute("name")!.Value)));
            var s=Xml(zip,"xl/worksheets/sheet1.xml");Equal("NOTES:",Value(s,"A1"));Equal("SHOP PAINT PER CONTRACT DOCUMENTS",Value(s,"A2"));Equal("(N1) Note for selected joists",Value(s,"A3"));Equal("QTY",Value(s,"E7"));Equal("MARK",Value(s,"F7"));Equal("EXTL",Value(s,"I7"));Equal("C/C OR CLEAR",Value(s,"J7"));Equal("FL / TYPE",Value(s,"L7"));Equal("OAL",Value(s,"V7"));Equal("NOTES",Value(s,"W7"));Equal("3",Value(s,"E9"));Equal("J1",Value(s,"F9"));Equal("SUM(E9:E9)",s.Descendants().Single(e=>e.Name.LocalName=="f").Value);Equal("3",Value(s,"E29"));
            Equal(false,s.ToString().Contains("SECRET-JOB"));Equal(false,s.ToString().Contains("engineering review"));Equal(false,s.ToString().Contains("Unselected note"));Equal(before,ProjectStorage.Serialize(p));
        }));
        test("single-division reference leaves sequence body empty and uses source total-cell boundaries",()=>Folder(dir=>{
            var p=Fixture();var path=Path.Combine(dir,"single.xlsx");ExcelListExporter.Save(path,p,new(["B"]));using(var zip=ZipFile.OpenRead(path)){var s=Xml(zip,"xl/worksheets/sheet1.xml");Equal("B",Value(s,"A8"));Equal("----",Value(s,"A9"));Equal("2",Value(s,"E9"));var merges=s.Descendants().Where(e=>e.Name.LocalName=="mergeCell").Select(e=>e.Attribute("ref")!.Value).ToArray();Equal(true,merges.Contains("F29:G29"));Equal(true,merges.Contains("H29:W29"));Equal(false,merges.Contains("F29:W29"));}ExcelListExporter.Save(path,p,new(["B"]){ReferenceAppearance=false});using(var zip=ZipFile.OpenRead(path))Equal("2",Value(Xml(zip,"xl/worksheets/sheet1.xml"),"A6"));
        }));
        test("clean BOM normalizes legacy designation presentation without rewriting audit evidence",()=>Folder(dir=>{
            var p=Fixture();p=p with {Joists=p.Joists.Select(j=>j with {Definition=j.Definition with {Designation="18k4"}}).ToImmutableArray()};var before=ProjectStorage.Serialize(p);var path=Path.Combine(dir,"clean.xlsx");ExcelListExporter.Save(path,p,new(["A"]));using(var zip=ZipFile.OpenRead(path))Equal("18K4",Value(Xml(zip,"xl/worksheets/sheet1.xml"),"G9"));var row=new ExcelListOptions(["A"]).Rows(p)[0];Equal("18K4",ReferenceJoistList.Values(p,row,false)[1]);Equal("18k4",ReferenceJoistList.Values(p,row,false,false)[1]);ExcelBomExporter.Save(Path.Combine(dir,"audit.xlsx"),p);using(var zip=ZipFile.OpenRead(Path.Combine(dir,"audit.xlsx")))Equal(true,Xml(zip,"xl/worksheets/sheet1.xml").ToString().Contains("18k4"));Equal(before,ProjectStorage.Serialize(p));
        }));
        test("reference table preserves signed exact lengths and unknown versus entered zero",()=>Folder(dir=>{
            var p=Fixture();var d=p.Joists[0].Definition;d=d with {Left=d.Left with {Clearance=Length.Zero},Right=d.Right with {Clearance=null}};p=p with {Joists=p.Joists.Select(j=>j.PieceMark=="J1"?j with {Definition=d}:j).ToImmutableArray()};var file=Path.Combine(dir,"values.xlsx");ExcelListExporter.Save(file,p,new(["A"]));using var zip=ZipFile.OpenRead(file);var s=Xml(zip,"xl/worksheets/sheet1.xml");Equal(d.Left.TopExtension.ToArchitecturalExact(),Value(s,"I9"));Equal(Length.Zero.ToArchitecturalExact(),Value(s,"M9"));Equal("----",Value(s,"O9"));Equal("----",Value(s,"P9"));Equal(d.HorizontalOverallLength.ToArchitecturalExact(),Value(s,"V9"));
        }));
        test("reference typical notes print without assignment and optional assigned notes can be omitted",()=>{
            var p=Fixture();var rows=new ExcelListOptions(["A"]).Rows(p);Equal("SHOP PAINT PER CONTRACT DOCUMENTS",string.Join("|",ReferenceJoistList.Notes(p,rows,false)));Equal(2,ReferenceJoistList.Notes(p,rows,true).Count);
        });
        test("seventeen reference notes create a plain separate notes list without audit columns",()=>Folder(dir=>{
            var p=Fixture() with {NoteLibrary=Enumerable.Range(1,17).Select(i=>new NoteDefinition(Guid.NewGuid(),"TYP"+i,"Typical note "+i,ProjectNoteType.TypicalJoist,"r1",true)).ToImmutableArray()};var file=Path.Combine(dir,"notes.xlsx");ExcelListExporter.Save(file,p,new(["A"]));using var zip=ZipFile.OpenRead(file);Equal("Division A,Notes",string.Join(",",Xml(zip,"xl/workbook.xml").Descendants().Where(e=>e.Name.LocalName=="sheet").Select(e=>e.Attribute("name")!.Value)));Equal("Refer to joist notes list",Value(Xml(zip,"xl/worksheets/sheet1.xml"),"A2"));var s=Xml(zip,"xl/worksheets/sheet2.xml");Equal("NOTES",Value(s,"A1"));Equal("Typical note 17",Value(s,"A18"));Equal(false,s.ToString().Contains("Revision"));Equal(false,s.ToString().Contains("TYP17"));
        }));
        test("reference continuation sequences each retain exact quantities",()=>Folder(dir=>{
            var p=Fixture();var d=p.Joists[0].Definition;p=p with {Joists=Enumerable.Range(1,6).Select(i=>new JoistInstance(Guid.NewGuid(),"Plan",i.ToString(),"J1",d)).ToImmutableArray()};var file=Path.Combine(dir,"six.xlsx");ExcelListExporter.Save(file,p,new(["1","2","3","4","5","6"]){ListByDivision=false});using var zip=ZipFile.OpenRead(file);var s=Xml(zip,"xl/worksheets/sheet1.xml");Equal("4,2",string.Join(",",s.Descendants().Where(e=>e.Name.LocalName=="f").Select(e=>e.Parent!.Elements().Single(x=>x.Name.LocalName=="v").Value)));
        }));
        test("explicit complete audit workbook retains review and note revision data",()=>Folder(dir=>{
            var path=Path.Combine(dir,"audit.xlsx");ExcelBomExporter.Save(path,Fixture());using var zip=ZipFile.OpenRead(path);var names=Xml(zip,"xl/workbook.xml").Descendants().Where(e=>e.Name.LocalName=="sheet").Select(e=>e.Attribute("name")!.Value).ToArray();Equal(true,names.Length>5);Equal(true,names.Contains("Note Library"));Equal(true,names.Contains("Reference Checks"));
        }));
        test("simple note library editing follows assigned current notes while retaining historical text",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var before=ProjectStorage.Serialize(w.Project);var rows=Rows(w);var row=rows.Single(r=>r.Code=="N1");row.Description="Changed connection note";w.UpdateNotesLibrary(rows);var n=w.NoteLibrary.Single(n=>n.Code=="N1"&&n.IsCurrent);Equal("Changed connection note",n.Description);Equal(false,n.Revision=="A");Equal("Note for selected joists",w.NoteLibrary.Single(n=>n.Code=="N1"&&n.Revision=="A").Description);Equal(true,w.Project.Joists.Where(j=>j.PieceMark=="J1").All(j=>j.Definition.Notes.Single().ContentRevision==n.Revision));Equal(true,w.Undo());Equal(before,ProjectStorage.Serialize(w.Project));Equal(true,w.Redo());Equal(n.Revision,w.Project.Joists[0].Definition.Notes.Single().ContentRevision);
        });
        test("note library edits persist exact current and historical records on reopen",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var rows=Rows(w);rows[0].Description="Reopened description";w.UpdateNotesLibrary(rows);var json=ProjectStorage.Serialize(w.Project);Equal(json,ProjectStorage.Serialize(ProjectStorage.Deserialize(json)));
        });
        test("no-op note library close creates no edit transaction",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var before=w.Project;w.UpdateNotesLibrary(Rows(w));Equal(true,ReferenceEquals(before,w.Project));Equal(false,w.CanUndo);
        });
        test("note library duplicate names and descriptions reject the entire edit atomically",()=>{
            foreach(var duplicateName in new[]{true,false}){var w=ProjectWorkspace.FromSample(Fixture());var before=ProjectStorage.Serialize(w.Project);var rows=Rows(w).ToList();rows.Add(new(){Code=duplicateName?"n1":"NEW",Description=duplicateName?"Other description":" note FOR selected joists ",Type=ProjectNoteType.JoistOnly});Throws<ArgumentException>(()=>w.UpdateNotesLibrary(rows));Equal(before,ProjectStorage.Serialize(w.Project));Equal(false,w.CanUndo);}
        });
        test("note library rejects deleting an assigned note and incompatible type changes",()=>{
            foreach(var remove in new[]{true,false}){var w=ProjectWorkspace.FromSample(Fixture());var before=ProjectStorage.Serialize(w.Project);var rows=Rows(w).ToList();var row=rows.Single(r=>r.Code=="N1");if(remove)rows.Remove(row);else row.Type=ProjectNoteType.DeckOnly;Throws<InvalidOperationException>(()=>w.UpdateNotesLibrary(rows));Equal(before,ProjectStorage.Serialize(w.Project));Equal(false,w.CanUndo);}
        });
        test("typical notes use hidden identifiers and need no entered note name",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var rows=Rows(w).ToList();rows.Add(new(){Description="New typical joist note",Type=ProjectNoteType.TypicalJoist});rows.Add(new());w.UpdateNotesLibrary(rows);var note=w.NoteLibrary.Single(n=>n.Description=="New typical joist note");Equal(true,note.IsCurrent);Equal("",NoteLibraryRow.From(note).Code);Equal(false,note.CanAssignToJoist);Equal(4,w.NoteLibrary.Count(n=>n.IsCurrent));
        });
        test("deleting an unassigned typical note hides it without erasing recorded history",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var old=w.NoteLibrary.Single(n=>n.Type==ProjectNoteType.TypicalJoist);w.UpdateNotesLibrary(Rows(w).Where(r=>r.OriginalId!=old.Id));Equal(false,w.NoteLibrary.Single(n=>n.Id==old.Id).IsCurrent);Equal(false,ReferenceJoistList.Notes(w.Project,new ExcelListOptions(["A"]).Rows(w.Project),false).Contains(old.Description));
        });
        test("renaming an assigned note retargets exact code and preserves original historical code",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var rows=Rows(w);rows.Single(r=>r.Code=="N1").Code="N8";w.UpdateNotesLibrary(rows);Equal("N8",w.Project.Joists[0].Definition.Notes.Single().Code);Equal(true,w.NoteLibrary.Any(n=>n.Code=="N1"&&!n.IsCurrent));Equal(true,w.NoteLibrary.Any(n=>n.Code=="N8"&&n.IsCurrent));
        });
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);var p=Fixture();ProjectStorage.Save(Path.Combine(folder,"reference-source.joist.json"),p);
        ExcelListExporter.Save(Path.Combine(folder,"reference-joist-list.xlsx"),p,new(["A","B","C"]){ListByDivision=false});
        ExcelListExporter.Save(Path.Combine(folder,"selected-division.xlsx"),p,new(["B"]));
        var many=p with {NoteLibrary=Enumerable.Range(1,17).Select(i=>new NoteDefinition(Guid.NewGuid(),"TYP"+i,"Typical note "+i,ProjectNoteType.TypicalJoist,"r1",true)).ToImmutableArray()};
        ExcelListExporter.Save(Path.Combine(folder,"separate-notes.xlsx"),many,new(["A"]));
        var charlotte=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"charlotte-observed.joist.json"));
        ExcelListExporter.Save(Path.Combine(folder,"charlotte-reference-list.xlsx"),charlotte,new(charlotte.Joists.Select(j=>j.SequenceId).Distinct().Order().ToImmutableArray()){ListByDivision=false});
    }
    private static XDocument Xml(ZipArchive zip,string path){using var s=zip.GetEntry(path)!.Open();return XDocument.Load(s);}
    private static string Value(XDocument s,string address){var c=s.Descendants().Single(e=>e.Name.LocalName=="c"&&e.Attribute("r")?.Value==address);return c.Descendants().First(e=>e.Name.LocalName is "t" or "v").Value;}
    private static void Folder(Action<string> f){var d=Path.Combine(Path.GetTempPath(),"reference-notes-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(d);try{f(d);}finally{Directory.Delete(d,true);}}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action a)where T:Exception{try{a();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
