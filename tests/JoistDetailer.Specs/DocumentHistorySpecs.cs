using JoistDetailer.Core;
using JoistDetailer.Workspace;

internal static class DocumentHistorySpecs
{
    internal static void Run(Action<string,Action> test)
    {
        test("new project starting date is injected once and survives edits undo and reopening",()=>Temp(dir=>
        {
            var date=new DateOnly(2026,11,11);
            foreach(var w in new[]{ProjectWorkspace.New("New",startingDate:date),ProjectWorkspace.NewDrawing("Drawing",ProjectSettings.VideoWorkspaceDefaults,startingDate:date)})
            {
                Eq<DateOnly?>(date,w.Project.Information.StartingDate);var draft=ProjectInformationDraft.From(w.Project);draft.Customer="Edited";w.ReplaceInformation("Renamed",draft.ToInformation());w.Undo();Eq<DateOnly?>(date,w.Project.Information.StartingDate);w.Redo();w.Save(Path.Combine(dir,w.Project.ProjectName+".json"));Eq<DateOnly?>(date,ProjectStorage.Load(w.FilePath!).Information.StartingDate);
            }
        }));
        test("template creation starts on the supplied date while legacy known and unknown dates stay intact",()=>Temp(dir=>
        {
            var old=new DateOnly(2018,3,9);var date=new DateOnly(2026,11,11);var p=new ProjectSnapshot(1,"Source",[]){Information=new(){StartingDate=old,Customer="Original"}};var template=ProjectTemplate.Capture(p,"Defaults");var w=ProjectWorkspace.FromTemplate(template,"New",startingDate:date);Eq<DateOnly?>(date,w.Project.Information.StartingDate);Eq<DateOnly?>(old,p.Information.StartingDate);Eq(false,w.CanUndo);
            foreach(var recorded in new DateOnly?[]{old,null}){var legacy=ProjectWorkspace.FromSample(p with {Information=p.Information with {StartingDate=recorded}});legacy.Save(Path.Combine(dir,recorded is null?"unknown.json":"known.json"),"0.40.0");Eq(recorded,ProjectWorkspace.Open(legacy.FilePath!).Project.Information.StartingDate);}
        }));
        test("new native documents record observed creation version without claiming a user save",()=>
        {
            foreach(var w in new[]{ProjectWorkspace.New("New",applicationVersion:"0.40.0"),ProjectWorkspace.NewDrawing("Drawing",ProjectSettings.VideoWorkspaceDefaults,applicationVersion:"0.40.0")})
            {Eq("0.40.0",w.Project.DocumentHistory!.CreatedApplicationVersion);Eq<string?>(null,w.Project.DocumentHistory.LastSavedApplicationVersion);Eq(false,w.CanUndo);Eq(false,w.IsDirty);}
        });
        test("legacy save records current writer while original creation remains unknown",()=>Temp(dir=>
        {
            var original=new ProjectSnapshot(1,"Legacy",[]);var w=ProjectWorkspace.FromSample(original);var path=Path.Combine(dir,"legacy.json");w.Save(path,"0.40.0");var loaded=ProjectWorkspace.Open(path);
            Eq(25,loaded.Project.SchemaVersion);Eq<string?>(null,loaded.Project.DocumentHistory!.CreatedApplicationVersion);Eq("0.40.0",loaded.Project.DocumentHistory.LastSavedApplicationVersion);Eq<ProjectDocumentHistory?>(null,original.DocumentHistory);Eq(false,w.IsDirty);Eq(false,w.CanUndo);
        }));
        test("save as retains creation version and advances only the successful save version",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("New",applicationVersion:"0.40.0");var first=Path.Combine(dir,"first.json");w.Save(first,"0.40.1");var bytes=File.ReadAllBytes(first);w.Save(Path.Combine(dir,"copy.json"),"0.41.0");
            Eq(new ProjectDocumentHistory("0.40.0","0.41.0"),w.Project.DocumentHistory);Eq(true,bytes.SequenceEqual(File.ReadAllBytes(first)));Eq("0.40.1",ProjectStorage.Load(first).DocumentHistory!.LastSavedApplicationVersion);
        }));
        test("failed save preserves project history file path dirty state and redo",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("New",applicationVersion:"0.40.0");w.Save(Path.Combine(dir,"good.json"),"0.40.0");w.ReplaceInformation("Edited",w.Project.Information);w.Undo();var before=w.Project;var path=w.FilePath;var dirty=w.IsDirty;var block=Path.Combine(dir,"existing-directory");Directory.CreateDirectory(block);
            Throws(()=>w.Save(block,"0.41.0"));Eq(true,ReferenceEquals(before,w.Project));Eq(path,w.FilePath);Eq(dirty,w.IsDirty);Eq(true,w.CanRedo);Eq(0,Directory.GetFiles(dir,"*.tmp").Length);Eq("0.40.0",ProjectStorage.Load(path!).DocumentHistory!.LastSavedApplicationVersion);
        }));
        test("undo redo change drafting content while retaining latest observed save history",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("Original",applicationVersion:"0.40.0");w.ReplaceInformation("One",w.Project.Information);w.ReplaceInformation("Two",w.Project.Information);w.Undo();w.Save(Path.Combine(dir,"saved.json"),"0.41.0");var saved=w.Project;
            Eq(true,w.CanRedo);w.Redo();Eq("Two",w.Project.ProjectName);Eq(saved.DocumentHistory,w.Project.DocumentHistory);w.Undo();Eq("One",w.Project.ProjectName);Eq(saved.DocumentHistory,w.Project.DocumentHistory);Eq(false,w.IsDirty);w.Undo();Eq("Original",w.Project.ProjectName);Eq(saved.DocumentHistory,w.Project.DocumentHistory);
        }));
        test("autosave recovery preserves observed history and never claims a normal user save",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("New",applicationVersion:"0.40.0");var at=new DateTimeOffset(2026,11,11,1,2,3,TimeSpan.Zero);
            ProjectRecovery Roundtrip()=>ProjectRecoveryStorage.Deserialize(ProjectRecoveryStorage.Serialize(new(1,at,w.FilePath,w.Project)));
            var before=Roundtrip();Eq<string?>(null,before.Project.DocumentHistory!.LastSavedApplicationVersion);Eq(at,before.SavedAtUtc);w.Save(Path.Combine(dir,"normal.json"),"0.40.1");w.ReplaceInformation("Unsaved edits",w.Project.Information);var after=Roundtrip();Eq("0.40.1",after.Project.DocumentHistory!.LastSavedApplicationVersion);Eq(w.FilePath,after.OriginalProjectPath);Eq("Unsaved edits",ProjectWorkspace.Recover(after).Project.ProjectName);
        }));
        test("templates start independent document history rather than inheriting source versions",()=>Temp(dir=>
        {
            var w=ProjectWorkspace.New("Source",applicationVersion:"0.12.0");w.Save(Path.Combine(dir,"source.json"),"0.39.0");var template=ProjectTemplate.Capture(w.Project,"Defaults");var json=ProjectTemplateStorage.Serialize(template);Eq(false,json.Contains("CreatedApplicationVersion"));Eq<ProjectDocumentHistory?>(null,template.CreateProject("Neutral").DocumentHistory);
            var next=ProjectWorkspace.FromTemplate(ProjectTemplateStorage.Deserialize(json),"New project","0.40.0");Eq(new ProjectDocumentHistory("0.40.0",null),next.Project.DocumentHistory);
        }));
        test("mixed clipboard paste keeps target provenance and cannot overwrite creation history",()=>
        {
            var a=new DrawingAnnotation(Guid.NewGuid(),"Drawing",AnnotationKind.DraftLine,default,new(new(12),new(24)),"","",1,null,[]);var source=new ProjectSnapshot(25,"Source",[]){DocumentHistory=new("0.12.0","0.39.0"),Annotations=[a]};
            var packet=SelectionClipboard.Decode(SelectionClipboard.Encode(SelectionClipboard.Capture(source,[a.Id],"Drawing")));var target=ProjectWorkspace.New("Target",applicationVersion:"0.40.0");target.ApplyDetailing(target.PreviewClipboardPaste(packet,"Target",default));Eq(new ProjectDocumentHistory("0.40.0",null),target.Project.DocumentHistory);Eq(1,target.Project.Annotations.Length);target.Undo();Eq(new ProjectDocumentHistory("0.40.0",null),target.Project.DocumentHistory);
        });
        test("document history validation and draft edits reject fabricated or malformed versions atomically",()=>Temp(dir=>
        {
            var p=new ProjectSnapshot(1,"Legacy",[]);foreach(var h in new[]{new ProjectDocumentHistory(),new("bad",null),new(" 0.40.0",null),new(null,"")})Throws(()=>(p with {DocumentHistory=h}).Validate());
            var session=new ProjectSession(p);Throws(()=>session.ApplyEdit(p with {DocumentHistory=new("0.1.0",null)}));Eq(p,session.Current);var w=ProjectWorkspace.FromSample(p);Throws(()=>w.Save(Path.Combine(dir,"bad.json"),"invalid"));Eq(0,Directory.GetFiles(dir).Length);Eq(p,w.Project);
        }));
        test("history promotes storage schema without source mutation and history-free storage remains legacy",()=>
        {
            var legacy=new ProjectSnapshot(1,"Legacy",[]);Eq(1,ProjectStorage.Deserialize(ProjectStorage.Serialize(legacy)).SchemaVersion);var p=legacy with {DocumentHistory=new("0.40.0",null)};var json=ProjectStorage.Serialize(p);Eq(1,p.SchemaVersion);Eq(25,ProjectStorage.Deserialize(json).SchemaVersion);Eq(p.DocumentHistory,ProjectStorage.Deserialize(json).DocumentHistory);
        });
        test("plain storage and save APIs never invent an application version",()=>Temp(dir=>
        {
            var p=new ProjectSnapshot(1,"Legacy",[]);var w=ProjectWorkspace.FromSample(p);w.Save(Path.Combine(dir,"plain.json"));Eq<ProjectDocumentHistory?>(null,w.Project.DocumentHistory);Eq(1,ProjectStorage.Load(w.FilePath!).SchemaVersion);var tracked=p with {DocumentHistory=new("0.12.0","0.39.0")};ProjectStorage.Save(Path.Combine(dir,"export.json"),tracked);Eq(tracked.DocumentHistory,ProjectStorage.Load(Path.Combine(dir,"export.json")).DocumentHistory);
        }));
        test("local diagnostic trace distinguishes recorded provenance from unknown legacy history",()=>
        {
            var p=new ProjectSnapshot(25,"Trace",[]){DocumentHistory=new("0.12.0","0.40.0")};var trace=ProjectDocumentTrace.Create(p,"0.41.0","Review");Eq(true,trace.Contains("Creation application version: 0.12.0"));Eq(true,trace.Contains("Last saved application version: 0.40.0"));Eq(true,ProjectDocumentTrace.Create(p with {DocumentHistory=null},"0.41.0","").Contains("Creation application version: Unknown"));
        });
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException){return;}throw new Exception("Expected rejection.");}
    private static void Temp(Action<string> action){var dir=Path.Combine(Path.GetTempPath(),"history-spec-"+Guid.NewGuid());Directory.CreateDirectory(dir);try{action(dir);}finally{Directory.Delete(dir,true);}}
}
