using System.Collections.Immutable;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.XData;
using JoistDetailer.Core;
using JoistDetailer.Export;

internal static class PdfLabelEmphasisSpecs
{
    internal static void Run(Action<string,Action> test)
    {
        test("automatic member typography emphasizes only the actual displayed mark prefix",()=>{
            Eq(2,DrawingLabelEmphasis.MemberPrefix(MemberLabel.Defaults,"J1","J1  24K10"));Eq(2,DrawingLabelEmphasis.MemberPrefix(MemberLabel.Defaults,"J1","J1 *  24K10"));
            Eq(0,DrawingLabelEmphasis.MemberPrefix(MemberLabel.Defaults with {ShowMark=false},"J1","24K10"));Eq(0,DrawingLabelEmphasis.MemberPrefix(MemberLabel.Defaults,"J1","J11  24K10"));Eq(0,DrawingLabelEmphasis.MemberPrefix(MemberLabel.Defaults,"","24K10"));
        });
        var p=BeamWorkflowSpecs.Demo();var ids=p.Joists.Select(j=>j.Id).ToImmutableArray();var plan=p.Joists[0].PlanId;var at=new PlanPoint(new(0),new(150));
        test("new source piece-mark bars are bold while designation bars and explicit user typography stay regular",()=>{
            var marks=MemberDimensionChain.Create(p,plan,ids[0],ids[^1],at,true,true);Eq(true,marks.TextStyle!.Bold);Eq(true,marks.Geometry(p).Labels.All(l=>l.Style!.Bold));
            var designations=MemberDimensionChain.Create(p,plan,ids[0],ids[^1],at,true);Eq(false,designations.Geometry(p).Labels[0].Style!.Bold);
            Eq(false,(marks with {TextStyle=marks.TextStyle with {Bold=false}}).Geometry(p).Labels[0].Style!.Bold);
            Eq(true,(marks with {TextStyle=null}).Geometry(p).Labels[0].Style!.Bold);
        });
        test("legacy group label ranges bold quantity and marks without changing designation characters",()=>{
            var group=new DrawingAnnotation(Guid.NewGuid(),plan,AnnotationKind.GroupMark,at,default,"","",1,null,ids);
            var label=group.Geometry(p).Labels.Single();Eq("3 - J1 (24K10)",label.Text);Eq(new DraftTextRange(0,6),label.BoldRanges.Single());Eq("3 - J1",label.Text.Substring(label.BoldRanges[0].Start,label.BoldRanges[0].Length));
            var explicitLabel=(group with {TextStyle=new(){Bold=false}}).Geometry(p).Labels.Single();Eq(false,explicitLabel.Style!.Bold);Eq(0,explicitLabel.BoldRanges.Length);
        });
        test("generated bridging labels carry the same bold Arial style into screen and native geometry",()=>{
            var bridge=BridgingDrawingSpecs.Demo();var labels=bridge.Annotations.Where(a=>a.BridgingStyle is not null).SelectMany(a=>a.Geometry(bridge).Labels).ToArray();Eq(true,labels.Length>0);Eq(true,labels.All(l=>l.Style is {Bold:true,Font:"Arial"}));
        });
        foreach(var version in Enum.GetValues<DwgFileVersion>())test($"native {version} marks are bold while combined designations and dimension styles stay regular",()=>WithFile(path=>{
            var group=new DrawingAnnotation(Guid.NewGuid(),plan,AnnotationKind.GroupMark,at,default,"","",1,null,ids);var q=p with {Annotations=[group]};
            DwgExporter.Save(path,q,new(plan,null){Version=version,AllowDraft=true});var doc=DwgReader.Read(path);
            var label=doc.ModelSpace.Entities.OfType<MText>().Single(t=>HasId(t,ids[0]));Eq("J1  24K10",label.PlainText);Eq("{\\fArial|b1|i0;J1}  24K10",label.Value);Eq("arial.ttf",label.Style.Filename);Eq(18,(int)label.LineWeight);
            var bar=doc.ModelSpace.Entities.OfType<MText>().Single(t=>HasId(t,group.Id));Eq("3 - J1 (24K10)",bar.PlainText);Eq("{\\fArial|b1|i0;3 - J1} (24K10)",bar.Value);
            Eq("arial.ttf",doc.DimensionStyles["JD_ARCH"].Style.Filename);Eq("arialbd.ttf",doc.TextStyles["JD_MARK"].Filename);
        }));
        test("native mark-only labels use bold text and hidden joists retain quantities without drawing labels",()=>WithFile(path=>{
            var q=p with {Joists=p.Joists.Select(j=>j with {Label=MemberLabel.Defaults with {ShowSection=false}}).ToImmutableArray(),ElementVisibility=[new(ids[0],[plan])]};
            DwgExporter.Save(path,q,new(plan,null){AllowDraft=true});var doc=DwgReader.Read(path);Eq(false,doc.Entities.Any(e=>HasId(e,ids[0])));
            var label=doc.Entities.OfType<TextEntity>().Single(t=>HasId(t,ids[1]));Eq("J1",label.Value);Eq("arialbd.ttf",label.Style.Filename);Eq(3,q.Joists.Length);
            Eq(2,doc.Entities.OfType<Line>().Count(l=>l.Layer.Name=="JOISTS"));
        }));
    }
    private static bool HasId(Entity e,Guid id)=>e.ExtendedData.Any(pair=>pair.Value.Records.OfType<ExtendedDataString>().Any(s=>s.Value==id.ToString("D")));
    private static void WithFile(Action<string> action){var folder=Path.Combine(Path.GetTempPath(),"jd-pdf-style-"+Guid.NewGuid());Directory.CreateDirectory(folder);try{action(Path.Combine(folder,"test.dwg"));}finally{Directory.Delete(folder,true);}}
    private static void Eq<T>(T a,T b){if(!EqualityComparer<T>.Default.Equals(a,b))throw new Exception($"Expected {a}; got {b}");}
}
