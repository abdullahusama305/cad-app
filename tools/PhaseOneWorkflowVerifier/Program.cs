using System.Collections.Immutable;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

if (args.Length!=2)throw new ArgumentException("Pass repository root and output report path.");
var root=Path.GetFullPath(args[0]);var output=Path.GetFullPath(args[1]);
var prototype=ProjectStorage.Load(Path.Combine(root,"samples/beam-workflows-demo.joist.json"));
ProjectWorkspace Create(int count)
{
    var length=new Length(count*60m);
    var supports=prototype.Supports.Select(s=>s with {End=new(length,s.End.Y),BeamDetail=null}).ToImmutableArray();
    var template=prototype.Joists[0];
    var joists=Enumerable.Range(0,count).Select(i=>template with {Id=Guid.NewGuid(),PieceMark="P"+(i+1),AutomaticMark=null,IsTemporaryMark=true,
        Placement=new(new(supports[0].Id,(decimal)i/count),new(supports[1].Id,(decimal)i/count))}).ToImmutableArray();
    var p=prototype with {Joists=joists,Supports=supports,Catalog=BuiltInReferenceCatalog.Sji2020ExtendedAsd,AutomaticMarking=new()};
    return ProjectWorkspace.FromSample(AutomaticMarking.Update(p,p));
}
string Snapshot(ProjectSnapshot p)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ProjectStorage.Serialize(p))));
void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
void Move(ProjectWorkspace w,Length amount)
{
    var b=w.Supports[1];
    w.ApplyDetailing(w.PreviewBeamProperties(w.Project,b with {Start=new(b.Start.X,b.Start.Y+amount),End=new(b.End.X,b.End.Y+amount)}));
}
void Consistent(ProjectWorkspace w,int count,Length span)
{
    Check(w.Project.Joists.All(j=>j.Definition.ReferenceLength==span),"Support edit did not propagate to every member.");
    Check(w.Bom.Sum(r=>r.Quantity)==count && w.Bom.All(r=>!r.NeedsRemark),"Live BOM quantity/automatic marks are stale.");
    Check(w.EngineeringStatus.Length==count,"Engineering review lost members.");
}
var sizes=new List<object>();
foreach(var count in new[]{100,1000,2000})
{
    var watch=Stopwatch.StartNew();var w=Create(count);var initializeMs=watch.Elapsed.TotalMilliseconds;
    var before=ProjectStorage.Serialize(w.Project);watch.Restart();Move(w,new(12));var editMs=watch.Elapsed.TotalMilliseconds;
    Consistent(w,count,new(372));watch.Restart();w.Undo();Check(ProjectStorage.Serialize(w.Project)==before,"Undo mismatch.");var undoMs=watch.Elapsed.TotalMilliseconds;
    var recovery=new ProjectRecovery(1,DateTimeOffset.UtcNow,null,w.Project);watch.Restart();var json=ProjectRecoveryStorage.Serialize(recovery);
    Check(ProjectStorage.Serialize(ProjectRecoveryStorage.Deserialize(json).Project)==before,"Recovery round-trip mismatch.");
    sizes.Add(new{count,initializeMs,editMs,undoMs,recoveryMs=watch.Elapsed.TotalMilliseconds,recoveryBytes=System.Text.Encoding.UTF8.GetByteCount(json)});
}
var temporary=Path.Combine(Path.GetTempPath(),"jd-workflow-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temporary);
object session;
try
{
    var w=Create(100);var initial=Snapshot(w.Project);var states=new List<string>{initial};var clock=Stopwatch.StartNew();var checkpoints=0;
    for(var i=0;i<120;i++)
    {
        Move(w,new(.125m));Consistent(w,100,new(360+(i+1)*.125m));var expected=Snapshot(w.Project);states.Add(expected);
        if(i%10!=9)continue;
        Check(w.Undo(),"Missing Undo.");Check(Snapshot(w.Project)==states[^2],"Undo history corrupted.");
        Check(w.Redo(),"Missing Redo.");Check(Snapshot(w.Project)==expected,"Redo history corrupted.");
        var projectPath=Path.Combine(temporary,"session.joist.json");var recoveryPath=Path.Combine(temporary,"recovery.json");
        ProjectStorage.Save(projectPath,w.Project);Check(Snapshot(ProjectStorage.Load(projectPath))==expected,"File save mismatch.");
        var savedAt=DateTimeOffset.UtcNow;ProjectRecoveryStorage.Save(recoveryPath,new(1,savedAt,projectPath,w.Project));
        var reopened=ProjectRecoveryStorage.Load(recoveryPath);Check(Snapshot(reopened.Project)==expected && reopened.SavedAtUtc==savedAt && reopened.OriginalProjectPath==projectPath,"Recovery file mismatch.");
        Check(!Directory.EnumerateFiles(temporary,"*.tmp").Any(),"Temporary files remained after successful atomic saves.");checkpoints++;
    }
    for(var i=states.Count-2;i>=0;i--){Check(w.Undo(),"Missing accumulated Undo.");Check(Snapshot(w.Project)==states[i],"Accumulated Undo mismatch.");}
    Check(!w.CanUndo && w.CanRedo,"Undo/Redo history boundary incorrect.");
    for(var i=1;i<states.Count;i++){Check(w.Redo(),"Missing accumulated Redo.");Check(Snapshot(w.Project)==states[i],"Accumulated Redo mismatch.");}
    Check(!w.CanRedo,"Redo history boundary incorrect.");
    session=new{joists=100,committedEdits=120,undoRedoPairs=132,saveRecoveryCheckpoints=checkpoints,elapsedMs=clock.Elapsed.TotalMilliseconds};
}
finally{Directory.Delete(temporary,true);}
var report=new{status="passed",runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,host=System.Runtime.InteropServices.RuntimeInformation.OSDescription,
    scope="Core/workspace sustained edit, BOM, engineering projection, history, file save and recovery; no Windows UI or AutoCAD execution; timings are measurements, not performance acceptance thresholds.",sizes,session};
Directory.CreateDirectory(Path.GetDirectoryName(output)!);var result=JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true});File.WriteAllText(output,result+"\n");Console.WriteLine(result);
