using System.Collections.Immutable;
using System.Text.Json;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
using JoistDetailer.Export;
internal static class BridgingReferenceSpecs
{
    internal static readonly BridgingReferenceRequest Inputs=new(new(.5m),"Synthetic test chord r_y — not manufacturer data","Synthetic study: SJI span explicitly equals 360 in bearing reference length",true);
    private static ProjectSnapshot Bay()
    {
        var p=BeamWorkflowSpecs.Demo();return p with {ProjectName="Bridging reference — SYNTHETIC TEST ONLY",Supports=p.Supports.Select(s=>s with {BeamDetail=null}).ToImmutableArray()};
    }
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(Bay());w.ApplyDetailing(w.PreviewReferenceBridging(w.Project.Joists.Select(j=>j.Id),Inputs,"BR","Entered test material — capacity unchecked"));
        return CombinedPieceMarker.Preview(w.Project,new(){Girders=false}).Result;
    }
    internal static void Run(Action<string,Action> test)
    {
        var p=Demo();var ids=p.Joists.Select(j=>j.Id).ToArray();var a=p.Annotations[0];var r=a.BridgingReference!;
        test("bridging table K bands use inclusive upper endpoints and depth branches",()=>{
            Eq(1,BridgingReferences.MinimumRows("24K10",new(264)));Eq(2,BridgingReferences.MinimumRows("24K10",new(264.000001m)));Eq(2,BridgingReferences.MinimumRows("24K10",new(456)));Eq(3,BridgingReferences.MinimumRows("24K10",new(456.000001m)));
            Eq(2,BridgingReferences.MinimumRows("26K10",new(576)));Eq(3,BridgingReferences.MinimumRows("26K10",new(576.001m)));Throws(()=>BridgingReferences.MinimumRows("24K10",new(576.001m)));});
        test("bridging lookup rejects special lowercase missing and invalid spans",()=>{foreach(var name in new[]{"24KSP","24K300/200","24k10","99K10"})Throws(()=>BridgingReferences.MinimumRows(name,new(360)));Throws(()=>BridgingReferences.MinimumRows("24K10",new(0)));Throws(()=>BridgingReferences.MinimumRows("24K10",new(721)));});
        test("bridging force groups preserve published diagonal rounding",()=>{
            foreach(var (section,h,d) in new[]{(18,2350,585),(25,4770,1195)}){var name=ApprovedDesignations.Records.First(x=>x.Series=="DLH" && x.Designation.EndsWith("DLH"+section)).Designation;var f=BridgingReferences.MinimumForces(name);Eq(h,f.Horizontal);Eq(d,f.Diagonal);}});
        test("bridging LH and DLH terminal bands remain bounded to the series",()=>{var name=ApprovedDesignations.Records.First(x=>x.Series=="DLH" && x.Designation.EndsWith("DLH18")).Designation;Eq(9,BridgingReferences.MinimumRows(name,new(240*12)));Throws(()=>BridgingReferences.MinimumRows(name,new(240*12+.01m)));});
        test("bridging spacing uses feet for span inches for depth and chord ry",()=>{var x=BridgingReferences.Evaluate("24K10",new(360),new(.5m));Eq(2,x.TableRows);Eq(4,x.Rows);Eq(new Length(81.24m),x.MaximumSpacing);Eq(new Length(72),x.DrawingSpacing);Eq(450,x.HorizontalForcePounds);Eq(113,x.DiagonalForcePounds);});
        test("bridging spacing limit applies the 170 ry cap",()=>Eq(new Length(85),BridgingReferences.Evaluate("24K10",new(120),new(.5m)).MaximumSpacing));
        test("bridging spacing validates missing negative and impractically small chord properties",()=>{foreach(var v in new[]{0m,-1m,.000001m})Throws(()=>BridgingReferences.Evaluate("24K10",new(360),new(v)));});
        test("bridging table minimum still controls for a large chord radius",()=>Eq(2,BridgingReferences.Evaluate("24K10",new(360),new(2)).Rows));
        test("bridging rounded stations keep every support interval within the limit",()=>{var x=BridgingReferences.Evaluate("24K10",new(359.123456m),new(.51327m));Eq(true,x.DrawingSpacing.Inches<=x.MaximumSpacing.Inches);Eq(true,359.123456m-x.DrawingSpacing.Inches*x.Rows<=x.MaximumSpacing.Inches);});
        test("reference layout produces four both chord rows linked to all three joists",()=>{Eq(4,p.Annotations.Length);Eq(true,p.Annotations.All(x=>x.BridgingPlane==BridgingPlane.Both && x.Quantity==4 && x.BridgingStyle!.AffectsPieceMarks));Eq(true,p.Annotations.Select(x=>x.BridgingStations[0].Inches).SequenceEqual(new[]{72m,144m,216m,288m}));Eq(true,p.Annotations.All(x=>BridgingReferences.IsCurrent(p,x)));});
        test("reference layout preview cancel apply and undo are atomic",()=>{var w=ProjectWorkspace.FromSample(Bay());var before=ProjectStorage.Serialize(w.Project);var preview=w.PreviewReferenceBridging(w.Project.Joists.Select(j=>j.Id).ToArray(),Inputs,"BR","test");Eq(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Eq(4,w.Project.Annotations.Length);w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));w.Redo();Eq(4,w.Project.Annotations.Length);});
        test("reference layout rejects unconfirmed or unsourced inputs",()=>{var w=ProjectWorkspace.FromSample(Bay());foreach(var request in new[]{Inputs with {ConfirmLevel=false},Inputs with {PropertySource=""},Inputs with {SpanBasis=""},Inputs with {PropertySource=new string('a',501)}})Throws(()=>w.PreviewReferenceBridging(w.Project.Joists.Select(j=>j.Id),request,"BR","test"));Eq(false,w.CanUndo);});
        test("reference layout rejects unequal designations and explicit nonzero span adjustments",()=>{var b=Bay();var j=b.Joists[0];foreach(var d in new[]{j.Definition with {Designation="26K10"},j.Definition with {TableInputs=new(new(-4),true,360,"Different SJI span")},j.Definition with {Slope="curved"}}){var w=ProjectWorkspace.FromSample(b with {Joists=b.Joists.SetItem(0,j with {Definition=d})});Throws(()=>w.PreviewReferenceBridging(w.Project.Joists.Select(x=>x.Id),Inputs,"BR","test"));}});
        test("reference layout rejects duplicate rows before mutation",()=>{var w=ProjectWorkspace.FromSample(p);Throws(()=>w.PreviewReferenceBridging(p.Joists.Select(j=>j.Id),Inputs,"BR","test"));Eq(false,w.CanUndo);});
        test("reference layout handles reversed joist bearing stations",()=>{var w=ProjectWorkspace.FromSample(Bay());w.ApplyDetailing(w.PreviewReverseJoistEnds([w.Project.Joists[1].Id]));var preview=w.PreviewReferenceBridging(w.Project.Joists.Select(j=>j.Id),Inputs,"BR","test");Eq(new Length(288),preview.Result.Annotations[0].BridgingStations[1]);});
        test("reference layout stale preview is rejected",()=>{var w=ProjectWorkspace.FromSample(Bay());var preview=w.PreviewReferenceBridging(w.Project.Joists.Select(j=>j.Id),Inputs,"BR","test");w.SetPlan(w.Project.Plans[0] with {Elevation=new(150)});Throws(()=>w.ApplyDetailing(preview));Eq(0,w.Project.Annotations.Length);});
        test("reference layout save reopen preserves current provenance and schema 23",()=>{var q=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Eq(23,q.SchemaVersion);Eq(r,q.Annotations[0].BridgingReference);Eq(true,q.Annotations.All(x=>BridgingReferences.IsCurrent(q,x)));});
        test("reference run all rows become stale after one station changes",()=>{var q=p with {Annotations=p.Annotations.SetItem(0,a with {BridgingStations=a.BridgingStations.Select(s=>s+new Length(1)).ToImmutableArray()})};Eq(true,q.Annotations.All(x=>!BridgingReferences.IsCurrent(q,x)));Eq(4,BridgingReferences.Warnings(q).Count());});
        test("reference run deletion invalidates remaining rows",()=>{var q=p with {Annotations=p.Annotations.RemoveAt(0)};Eq(true,q.Annotations.All(x=>!BridgingReferences.IsCurrent(q,x)));});
        test("reference run tags and label styling do not invalidate engineering inputs",()=>{var q=p with {Annotations=p.Annotations.SetItem(0,a with {Text="NEW",BridgingStyle=a.BridgingStyle! with {TextHeight=new(16)}})};Eq(true,q.Annotations.All(x=>BridgingReferences.IsCurrent(q,x)));});
        test("reference run material and plane edits invalidate the complete run",()=>{foreach(var row in new[]{a with {Material="other"},a with {BridgingPlane=BridgingPlane.Top},a with {Quantity=8}}){var q=p with {Annotations=p.Annotations.SetItem(0,row)};Eq(true,q.Annotations.All(x=>!BridgingReferences.IsCurrent(q,x)));}});
        test("reference run follows beam geometry but requires recalculation and supports undo",()=>{var w=ProjectWorkspace.FromSample(p);var b=w.Supports[1];w.ApplyDetailing(w.PreviewBeamProperties(w.Project,b with {Start=new(new(0),new(384)),End=new(new(120),new(384))}));Eq(true,w.Project.Annotations.All(x=>!BridgingReferences.IsCurrent(w.Project,x)));w.Undo();Eq(true,w.Project.Annotations.All(x=>BridgingReferences.IsCurrent(w.Project,x)));});
        test("reference run regeneration replaces all rows and undo restores them",()=>{var w=ProjectWorkspace.FromSample(p);var before=ProjectStorage.Serialize(p);w.ApplyDetailing(w.PreviewReferenceBridging(p.Joists.Select(j=>j.Id),Inputs with {TopChordRy=new(1)},"NEW","test",r.RunId));Eq(2,w.Project.Annotations.Length);Eq(true,w.Project.Annotations.All(x=>BridgingReferences.IsCurrent(w.Project,x)));w.Undo();Eq(before,ProjectStorage.Serialize(w.Project));});
        test("reference run invalid replacement cannot delete another selection",()=>{var w=ProjectWorkspace.FromSample(p);Throws(()=>w.PreviewReferenceBridging(p.Joists.Take(2).Select(j=>j.Id),Inputs,"BR","test",r.RunId));Throws(()=>w.PreviewReferenceBridging(p.Joists.Select(j=>j.Id),Inputs,"BR","test",Guid.NewGuid()));Eq(4,w.Project.Annotations.Length);});
        test("reference stored calculation rejects tampering",()=>{var bad=r with {Result=r.Result with {MaximumSpacing=new(999)}};Throws(()=>(p with {Annotations=p.Annotations.SetItem(0,a with {BridgingReference=bad})}).Validate());});
        test("reference whole plan copy retains evidence and flags copied coordinates",()=>{var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCopyPlan("Beam study","Copy"));Eq(true,w.Project.Annotations.Where(x=>x.Plan=="Copy").All(x=>!BridgingReferences.IsCurrent(w.Project,x)));});
        test("copied reference runs regenerate independently and preserve the original",()=>{var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCopyPlan("Beam study","Copy"));Eq(true,w.Project.Annotations.Where(x=>x.Plan=="Beam study").All(x=>BridgingReferences.IsCurrent(w.Project,x)));var row=w.Project.Annotations.First(x=>x.Plan=="Copy");Eq(false,r.RunId==row.BridgingReference!.RunId);w.ApplyDetailing(w.PreviewReferenceBridging(row.Members,Inputs,"BR","test",row.BridgingReference.RunId));Eq(true,w.Project.Annotations.All(x=>BridgingReferences.IsCurrent(w.Project,x)));});
        test("copying one reference row leaves the original run current",()=>{var w=ProjectWorkspace.FromSample(p);var copied=w.CopyAnnotation(a.Id,new(new(0),new(1)));Eq(false,BridgingReferences.IsCurrent(w.Project,copied));Eq(true,w.Project.Annotations.Where(x=>x.BridgingReference!.RunId==r.RunId).All(x=>BridgingReferences.IsCurrent(w.Project,x)));});
        test("reference native export blocks stale layout unless explicitly draft",()=>{var q=p with {Annotations=p.Annotations.RemoveAt(0)};var report=DwgExporter.Preview(q,new("Beam study",null));Eq(false,report.CanExport);Eq(true,report.Warnings.Any(x=>x.Contains("STALE reference")));Eq(true,DwgExporter.Preview(q,new("Beam study",null){AllowDraft=true}).CanExport);});
    }
    internal static void WriteSamples(string path)
    {
        Directory.CreateDirectory(path);var p=Demo();ProjectStorage.Save(Path.Combine(path,"bridging-reference-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(path,"bridging-reference.xlsx"),p,ExcelBomLayout.SampleSchedule);
        var reports=new Dictionary<string,DwgExportReport>();foreach(var v in Enum.GetValues<DwgFileVersion>())reports["bridging-reference-"+v]=DwgExporter.Save(Path.Combine(path,"bridging-reference-"+v+".dwg"),p,new("Beam study",null){Version=v,AllowDraft=true});File.WriteAllText(Path.Combine(path,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Eq<T>(T e,T a){if(!EqualityComparer<T>.Default.Equals(e,a))throw new Exception($"Expected {e}; got {a}");}
    private static void Throws(Action a){try{a();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or OverflowException){return;}throw new Exception("Expected validation failure.");}
}
