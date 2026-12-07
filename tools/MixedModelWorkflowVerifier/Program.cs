using System.Collections.Immutable;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;

if(args.Length!=2)throw new ArgumentException("Pass repository root and output report path.");
var root=Path.GetFullPath(args[0]);var output=Path.GetFullPath(args[1]);var artifacts=Path.Combine(Path.GetDirectoryName(output)!,"mixed-model-artifacts");Directory.CreateDirectory(artifacts);
var measurements=new List<object>();
T Measure<T>(string name,Func<T> action){var watch=Stopwatch.StartNew();var result=action();measurements.Add(new{name,elapsedMs=watch.Elapsed.TotalMilliseconds});return result;}
void Action(string name,System.Action action)=>Measure(name,()=>{action();return true;});
void Check(bool valid,string message){if(!valid)throw new InvalidOperationException(message);}
string Snapshot(ProjectSnapshot p)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ProjectStorage.Serialize(p))));
object Distribution(string name,int repeats,System.Action action)
{
    action();var times=new List<double>();for(var i=0;i<repeats;i++){var clock=Stopwatch.StartNew();action();times.Add(clock.Elapsed.TotalMilliseconds);}times.Sort();
    return new{name,repeats,minimumMs=times[0],medianMs=times[times.Count/2],p95Ms=times[Math.Min(times.Count-1,(int)Math.Ceiling(times.Count*.95)-1)],maximumMs=times[^1]};
}
var p=Measure("Create 500-joist mixed project",()=>MixedModelStudy.Create());
var input=Path.Combine(artifacts,"mixed-model-initial.joist.json");Action("Initial project file write",()=>ProjectStorage.Save(input,p));
var w=Measure("Open mixed project",()=>ProjectWorkspace.Open(input));var initial=Snapshot(w.Project);
Check(w.Project.Joists.Length==500&&w.Supports.Count(s=>s.Kind==SupportKind.JoistGirder)==5,"The benchmark must retain the complete mixed workload.");
Check(w.Bom.Sum(r=>r.Quantity)==500&&!w.Bom.Any(r=>r.NeedsRemark),"Initial BOM or marks are inconsistent.");
var distributions=new List<object>{
    Distribution("Read cached BOM and engineering status",1000,()=>{_=w.Bom;_=w.EngineeringStatus;}),
    Distribution("Select every visible object",20,()=>{_=DrawingSelection.Find(w.Project,new(){Plan="Mixed roof"});}),
    Distribution("Exact duplicate geometry scan",20,()=>{Check(DrawingDuplicates.Find(w.Project).IsEmpty,"Initial fixture overlaps.");}),
    Distribution("Generate all annotation geometry",5,()=>{foreach(var a in w.Project.Annotations)_=a.Geometry(w.Project);})};
var source=w.Project.Joists[0];
Action("Copy joist twice with stable source and fabrication marks",()=>
{
    var preview=w.PreviewModelTransform([source.Id],MixedModelStudy.Point(6,0),true,2,false);Check(preview.NewIds.Length==2,"Two copies were not created.");w.ApplyDetailing(preview);
    Check(w.Project.Joists.Length==502&&w.Project.Joists.Select(j=>j.Id).Distinct().Count()==502,"Copies reused an identity.");Check(w.Project.Joists.Single(j=>j.Id==source.Id)==source,"Copy changed source.");Check(!w.Bom.Any(r=>r.NeedsRemark),"Copy produced conflicting fabrication marks.");
    Check(w.Undo()&&Snapshot(w.Project)==initial,"Copy Undo is not exact.");Check(w.Redo()&&w.Project.Joists.Length==502,"Copy Redo failed.");Check(w.Undo()&&Snapshot(w.Project)==initial,"Copy second Undo failed.");
});
var selected=w.Project.Joists.Take(50).Select(j=>j.Id).ToImmutableArray();var states=new List<string>{initial};var moves=new List<double>();
for(var i=0;i<20;i++)
{
    var before=w.Project;var row=before.Annotations.First(a=>a.IsLinkedBridging);var points=LinkedBridging.Points(before,row);var delta=MixedModelStudy.Point(i%2==0?6:-6,0);var clock=Stopwatch.StartNew();
    w.ApplyDetailing(w.PreviewModelTransform(selected,delta,false,1,false));moves.Add(clock.Elapsed.TotalMilliseconds);
    var current=w.Project.Joists.ToDictionary(j=>j.Id);Check(before.Joists.All(j=>current[j.Id].PieceMark==j.PieceMark&&current[j.Id].Definition.Designation==j.Definition.Designation&&current[j.Id].Label==j.Label),"Move lost identity, mark, designation or label.");
    var shifted=LinkedBridging.Points(w.Project,w.Project.Annotations.Single(a=>a.Id==row.Id));Check(points.Zip(shifted).All(pair=>pair.Second==MixedModelStudy.Point(pair.First.X.Inches+delta.X.Inches,pair.First.Y.Inches)),"Linked bridging failed to follow moved joists.");
    Check(w.Bom.Sum(r=>r.Quantity)==500&&!w.Bom.Any(r=>r.NeedsRemark),"Move corrupted BOM.");states.Add(Snapshot(w.Project));
}
Action("Undo and redo 20 multi-member moves exactly",()=>
{
    for(var i=states.Count-2;i>=0;i--)Check(w.Undo()&&Snapshot(w.Project)==states[i],"Accumulated Undo mismatch.");
    for(var i=1;i<states.Count;i++)Check(w.Redo()&&Snapshot(w.Project)==states[i],"Accumulated Redo mismatch.");
});
Action("Batch change designation and division for 100 joists",()=>{var ids=w.Project.Joists.Take(100).Select(j=>j.Id).ToArray();w.BulkEdit(ids,new(new(),new(){Designation=new("18K5"),Sequence=new("02"),UnverifiedReason="Synthetic performance workload: entered designation, not a structural selection."}));Check(w.Project.Joists.Take(100).All(j=>j.Definition.Designation=="18K5"&&j.SequenceId=="02"),"Batch properties were not applied.");Check(!w.Bom.Any(r=>r.NeedsRemark),"Batch left conflicting marks.");});
Action("Add linked bridging row across 50 joists",()=>w.ApplyDetailing(w.PreviewBridgingRows(selected,AnnotationKind.HorizontalBridging,BridgingPlane.Both,"BR-ADDED","Entered benchmark material","02",1,new(180),new(0),1)));
Action("Edit labels for 50 selected joists",()=>w.SetMemberLabels(selected,MemberLabel.Defaults with {Offset=MixedModelStudy.Point(6,12)}));
Action("Add linked support dimension",()=>{var support=w.Supports.First(s=>s.Kind==SupportKind.Beam);w.AddAnnotation(new(Guid.NewGuid(),support.PlanId,AnnotationKind.PointDimension,MixedModelStudy.Point(0,-72),default,"","",1,null,[support.Id]){DetailAnchors=[new(support.Id,LabelAnchor.Start,default),new(support.Id,LabelAnchor.End,default)]});});
Action("Change drawing sheet properties",()=>w.SetPlan(w.Project.Plans[0] with {Title="Mixed framing — review",Revision="A",ScaleDenominator=480}));
var finalPath=Path.Combine(artifacts,"mixed-model-final.joist.json");Action("Save completed workflow",()=>w.Save(finalPath,"0.42.0"));var final=Snapshot(w.Project);
Action("Reopen saved drawing and compare exact state",()=>{var reopened=ProjectWorkspace.Open(finalPath);Check(Snapshot(reopened.Project)==final&&!reopened.IsDirty,"Saved project did not reopen exactly.");});
Action("Recovery save and restore exact state",()=>{var path=Path.Combine(artifacts,"mixed-model-recovery.json");ProjectRecoveryStorage.Save(path,new(1,DateTimeOffset.UtcNow,finalPath,w.Project));Check(Snapshot(ProjectRecoveryStorage.Load(path).Project)==final,"Recovery changed state.");});
var excel=Path.Combine(artifacts,"mixed-model.xlsx");Action("Export complete audit workbook",()=>ExcelBomExporter.Save(excel,w.Project));
var dwg=Path.Combine(artifacts,"mixed-model-AutoCad2018.dwg");var report=Measure("Export editable native DWG",()=>DwgExporter.Save(dwg,w.Project,new("Mixed roof",w.Project.ReferenceSystems[0].Id){Version=DwgFileVersion.AutoCad2018,AllowDraft=true}));
Check(report.GridAxes==13&&report.Dimensions==21&&report.FitsSheet,"Stress drawing export omitted its grid/dimensions or clipped the sheet.");
File.WriteAllText(Path.Combine(artifacts,"export-reports.json"),JsonSerializer.Serialize(new Dictionary<string,DwgExportReport>{{"mixed-model-AutoCad2018",report}},new JsonSerializerOptions{WriteIndented=true}));
Check(w.Project.Joists.Length==500&&w.Bom.Sum(r=>r.Quantity)==500&&DrawingDuplicates.Find(w.Project).IsEmpty,"Completed workflow changed quantities or created duplicate geometry.");
var result=new{status="passed",runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,host=System.Runtime.InteropServices.RuntimeInformation.OSDescription,
    scope="Synthetic 500-joist mixed model: core/workspace edit, geometry, copy, batch designation, linked bridging, labels, dimensions, sheet, native DWG, workbook, save/reopen/recovery. Timings are actual measurements, not Windows pan/zoom or UI acceptance; no structural design approval.",
    workload=new{joists=500,girders=p.Supports.Count(s=>s.Kind==SupportKind.JoistGirder),beams=p.Supports.Count(s=>s.Kind==SupportKind.Beam),columns=p.Supports.Count(s=>s.Kind==SupportKind.Column),axes=p.ReferenceSystems.Sum(r=>r.Axes.Length),bridgingRows=p.Annotations.Count(a=>a.IsLinkedBridging),dimensions=p.GridDimensions.Length+p.Annotations.Count(a=>a.Kind==AnnotationKind.PointDimension),deckZones=p.Annotations.Count(a=>a.DeckZone is not null),deckSheets=p.DeckSchedule!.Pages.Sum(page=>page.Bundles.Sum(b=>b.Quantity))},
    multiEdit=new{committedMoves=20,joistsPerMove=50,undoRedoPairs=20,minimumMs=moves.Min(),medianMs=moves.Order().ElementAt(moves.Count/2),maximumMs=moves.Max()},measurements,distributions,
    files=Directory.GetFiles(artifacts).Order().Select(path=>new{file=Path.GetRelativePath(root,path),sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(),bytes=new FileInfo(path).Length}),finalSnapshotSha256=final};
Directory.CreateDirectory(Path.GetDirectoryName(output)!);var json=JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true});File.WriteAllText(output,json+"\n");Console.WriteLine(json);
