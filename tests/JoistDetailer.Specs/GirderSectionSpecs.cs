using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
internal static class GirderSectionSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static EndDetailTemplate Template(string code,string name,SmartSectionBasis basis=SmartSectionBasis.Centerline)
    {
        var c=SmartSections.Conditions.Single(c=>c.Code==code);var detail=new EndDetail(new(2),"F",new(4),new(5),c.HasShoeHole?new(1.5m):null,new(2)){
            SectionParameters=new(new(1.25m),new(-.5m),c.Girder?new(6):null,c.Girder?"Entered-A":null,c.Girder?"Near":null,c.Girder?new(4):null)};
        return new(Guid.NewGuid(),name,"Synthetic entered section; not a structural connection approval","r1",true,detail){ConditionCode=code,ApplicableSupports=[c.Bearing],SmartSection=new(detail,detail){Basis=basis}};
    }
    internal static ProjectSnapshot Fixture()
    {
        var p=ConditionAttachmentSpecs.Demo();var g=p.Supports.Single(s=>s.Name=="G1");g=g with {GirderDetail=new(new(36),new(new(0)),new(new(0)),[new("P1",new(300),null,null)],[])};
        var g2=g with {Id=Guid.NewGuid(),Name="G2",Start=P(0,900),End=P(1000,900)};
        p=p with {ProjectName="Edge and girder section study — synthetic",Supports=p.Supports.Replace(p.Supports.Single(s=>s.Id==g.Id),g).Add(g2),EndDetailLibrary=p.EndDetailLibrary.AddRange(new[]{Template("609","EDGE"),Template("700a","G-WALL",SmartSectionBasis.FacePenetration),Template("707","G-COLUMN",SmartSectionBasis.FaceGap),Template("SP-GIRDER","G-SPECIAL")})};p.Validate();return p;
    }
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.FromSample(Fixture());var edge=w.EndDetailLibrary.Single(t=>t.Name=="EDGE");var j=w.Project.Joists[2];
        w.ApplyDetailing(w.PreviewEndAssignment([j.Id],edge.Id,false,true,true));
        foreach(var g in w.Supports.Where(s=>s.GirderDetail is not null).ToArray())
        {
            w.ApplyDetailing(w.PreviewGirderSectionAssignment([g.Id],w.EndDetailLibrary.Single(t=>t.Name=="G-WALL").Id,true,false,SupportKind.ConcreteWall,g.Name=="G1",new(6)));
            w.ApplyDetailing(w.PreviewGirderSectionAssignment([g.Id],w.EndDetailLibrary.Single(t=>t.Name=="G-COLUMN").Id,false,true,SupportKind.Column,g.Name=="G1",null,new(3)));
        }
        w.ApplyMarks(w.PreviewMarks(new()));w.ApplyGirderMarks(w.PreviewGirderMarks(new()));
        w.AddGirderDiagram(w.Supports.Single(s=>s.Name=="G1").Id,P(0,-180));
        w.AddAnnotation(new(Guid.NewGuid(),"Demo",AnnotationKind.JoistEndDiagram,P(0,-700),default,"","",1,null,[j.Id]){DetailTextHeight=new(4)});
        return w.Project;
    }
    internal static void Run(Action<string,Action> test)
    {
        foreach(var c in SmartSections.Conditions.Where(c=>c.Girder))test("girder picture validates entered profile and resolves "+c.Code,()=>{
            var t=Template(c.Code,c.Code);var p=Fixture() with {Joists=[],Supports=[],EndDetailLibrary=[t]};p.Validate();Equal(t.Detail,SmartSections.ResolveGirder(t));Throws<ArgumentException>(()=>SmartSections.Resolve(t,"24K10"));
        });
        test("girder profiles reject different K LH storage and invalid reference choices",()=>{var t=Template("707","T");var p=Fixture() with {EndDetailLibrary=[t],Joists=[],Supports=[]};Throws<ArgumentException>(()=>(p with {EndDetailLibrary=[t with {SmartSection=t.SmartSection! with {LH=t.Detail with {BearingDepth=new(6)}}}]}).Validate());Throws<ArgumentException>(()=>(p with {EndDetailLibrary=[t with {SmartSection=t.SmartSection! with {Basis=null}}]}).Validate());});
        test("section parameters preserve exact zeros signed offset and unknowns",()=>{var q=new SectionParameters(new(0),new(-.125m),new(6),"T","Near",new(3));q.Validate();Equal(q.Signature(),(q with {TH=new(6.00m)}).Signature());Equal(false,q.Signature()==(q with {Edge=null}).Signature());foreach(var bad in new[]{q with {Edge=new(-1)},q with {TH=new(-1)},q with {TH2=new(-1)},q with {Side="\n"}})Throws<ArgumentException>(bad.Validate);});
        test("edge fields survive end draft and detach changed joist template",()=>{var p=Demo();var j=p.Joists[2];var d=JoistDraft.From(j);Equal(j.Definition.Right.SectionParameters,d.ToInstance(j.Id).Definition.Right.SectionParameters);d.Right.SectionParameters=d.Right.SectionParameters! with {Edge=new(2)};var edited=d.ToInstance(j.Id);Equal(null,edited.Definition.RightTemplate);Equal(false,PieceIdentity.Signature(j)==PieceIdentity.Signature(edited));});
        test("manual parameter marks canonicalize numeric scale without changing overall length",()=>{var p=Demo();var j=p.Joists[2];var q=j.Definition.Right.SectionParameters!;var d=j.Definition with {Right=j.Definition.Right with {SectionParameters=q with {Edge=new(1.2500m)}}};Equal(PieceIdentity.Signature(j),PieceIdentity.Signature(j with {Definition=d}));Equal(d.HorizontalOverallLength,(d with {Right=d.Right with {SectionParameters=q with {Offset=new(5)}}}).HorizontalOverallLength);});
        test("girder assignment preview undo redo and stale guard are atomic",()=>{var w=ProjectWorkspace.FromSample(Fixture());var g=w.Supports.Single(s=>s.Name=="G1");var t=w.EndDetailLibrary.Single(t=>t.Name=="G-WALL");var before=ProjectStorage.Serialize(w.Project);var preview=w.PreviewGirderSectionAssignment([g.Id],t.Id,true,false,SupportKind.ConcreteWall,true,new(6));Equal(before,ProjectStorage.Serialize(w.Project));w.ApplyDetailing(preview);Equal(new Length(996),GirderDetailing.Overall(w.Supports.Single(s=>s.Id==g.Id)));Throws<InvalidOperationException>(()=>w.ApplyDetailing(preview));w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();Equal("G-WALL",w.Supports.Single(s=>s.Id==g.Id).GirderDetail!.LeftSection!.Reference.Name);});
        test("joist and girder assignment entry points reject wrong member family",()=>{var w=ProjectWorkspace.FromSample(Fixture());var g=w.Supports.Single(s=>s.Name=="G1");var j=w.Project.Joists[0];var gt=w.EndDetailLibrary.Single(t=>t.Name=="G-WALL");Throws<ArgumentException>(()=>w.PreviewEndAssignment([j.Id],gt.Id,true,false,true,new(6)));Throws<ArgumentException>(()=>w.AssignEndDetail(j.Id,gt.Id,true,new(6)));Throws<ArgumentException>(()=>w.PreviewGirderSectionAssignment([g.Id],w.EndDetailLibrary[0].Id,true,false,SupportKind.Beam,true));});
        test("girder assignment checks bearing kind face distance and linked columns",()=>{var w=ProjectWorkspace.FromSample(Fixture());var g=w.Supports.Single(s=>s.Name=="G1");var t=w.EndDetailLibrary.Single(t=>t.Name=="G-WALL");var before=ProjectStorage.Serialize(w.Project);Throws<ArgumentException>(()=>w.PreviewGirderSectionAssignment([g.Id],t.Id,true,false,SupportKind.Column,true,new(6)));Throws<ArgumentException>(()=>w.PreviewGirderSectionAssignment([g.Id],t.Id,true,false,SupportKind.ConcreteWall,true));Throws<ArgumentException>(()=>w.PreviewGirderSectionAssignment([g.Id],t.Id,true,false,SupportKind.ConcreteWall,true,new(-1)));Equal(false,GirderSections.Applicable(g with {StartColumn=new(Guid.NewGuid(),default)},t,true,SupportKind.ConcreteWall));Equal(before,ProjectStorage.Serialize(w.Project));});
        test("girder invalid batch selection leaves every selected member untouched",()=>{var w=ProjectWorkspace.FromSample(Fixture());var before=ProjectStorage.Serialize(w.Project);var t=w.EndDetailLibrary.Single(t=>t.Name=="G-WALL");foreach(var ids in new[]{Array.Empty<Guid>(),new[]{w.Supports.Single(s=>s.Name=="G1").Id,Guid.NewGuid()},new[]{w.Project.Joists[0].Id}})Throws<ArgumentException>(()=>w.PreviewGirderSectionAssignment(ids,t.Id,true,false,SupportKind.ConcreteWall,true,new(6)));Equal(before,ProjectStorage.Serialize(w.Project));});
        test("girder revisions update followers retain fixed ends and preserve issued snapshots",()=>{var w=ProjectWorkspace.FromSample(Demo());w.RecordIssue("A","Test","Synthetic section archive");var archive=w.Project.Issues[0].SnapshotJson;var t=w.EndDetailLibrary.Single(t=>t.Name=="G-WALL");var d=t.Detail with {TopExtension=new(3)};var revision=t with {Id=Guid.NewGuid(),Revision="r2",Detail=d,SmartSection=t.SmartSection! with {K=d,LH=d}};w.ApplyDetailing(w.PreviewEndRevision(t.Id,revision));var g1=w.Supports.Single(s=>s.Name=="G1");var g2=w.Supports.Single(s=>s.Name=="G2");Equal(new Length(992),GirderDetailing.Overall(g1));Equal(new Length(991),GirderDetailing.Overall(g2));Equal("r2",g1.GirderDetail!.LeftSection!.Reference.Revision);Equal("r1",g2.GirderDetail!.LeftSection!.Reference.Revision);Equal(true,GirderDetailing.NeedsRemark(w.Project,g1));Equal(archive,w.Project.Issues[0].SnapshotJson);w.Undo();Equal(new Length(991),GirderDetailing.Overall(w.Supports.Single(s=>s.Name=="G1")));});
        test("incompatible girder picture revision rejects library and follower changes",()=>{var w=ProjectWorkspace.FromSample(Demo());var t=w.EndDetailLibrary.Single(t=>t.Name=="G-WALL");var next=SmartSections.ChangePicture(t,"707") with {Id=Guid.NewGuid(),Revision="r2"};next=next with {SmartSection=next.SmartSection! with {Basis=SmartSectionBasis.FaceGap}};var before=ProjectStorage.Serialize(w.Project);Throws<ArgumentException>(()=>w.PreviewEndRevision(t.Id,next));Equal(before,ProjectStorage.Serialize(w.Project));});
        test("girder assigned section revisions cannot be deleted",()=>{var w=ProjectWorkspace.FromSample(Demo());Throws<InvalidOperationException>(()=>w.RemoveEndDetailTemplate(w.EndDetailLibrary.Single(t=>t.Name=="G-WALL").Id));w.RemoveEndDetailTemplate(w.EndDetailLibrary.Single(t=>t.Name=="G-SPECIAL").Id);});
        test("manual connection edit detaches only selected girder end and preserves parameters",()=>{var w=ProjectWorkspace.FromSample(Demo());var g=w.Supports.Single(s=>s.Name=="G1");w.ApplyDetailing(w.PreviewConnections([g.Id],true,false,null));var d=w.Supports.Single(s=>s.Id==g.Id).GirderDetail!;Equal(null,d.LeftSection);Equal(g.GirderDetail!.RightSection,d.RightSection);Equal(g.GirderDetail.Left.SectionParameters,d.Left.SectionParameters);});
        test("girder revision and parameter fields participate in shared marking while follow policy does not",()=>{var p=Demo();var g=p.Supports.Single(s=>s.Name=="G1");var d=g.GirderDetail!;Equal(GirderDetailing.Signature(g),GirderDetailing.Signature(g with {GirderDetail=d with {LeftSection=d.LeftSection! with {Follow=false}}}));Equal(false,GirderDetailing.Signature(g)==GirderDetailing.Signature(g with {GirderDetail=d with {Left=d.Left with {SectionParameters=d.Left.SectionParameters! with {Edge=new(2)}}}}));Equal(1,GirderDetailing.Rows(p).Length);Equal(2,GirderDetailing.Rows(p)[0].Quantity);});
        test("unresolved fixed girder sections block normal output without discarding references",()=>{var p=Demo();var g=p.Supports.Single(s=>s.Name=="G2");var d=g.GirderDetail!;g=g with {GirderDetail=d with {LeftSection=d.LeftSection! with {Reference=new("MISSING","r1")}}};p=p with {Supports=p.Supports.Replace(p.Supports.Single(s=>s.Id==g.Id),g)};p.Validate();Equal(true,GirderDetailing.OutputIssues(p).Any(s=>s.Contains("unresolved section")));Throws<InvalidOperationException>(()=>GirderDetailing.EnsureReady(p));});
        test("schema 19 saves girder sections parameters and preserves legacy fingerprints",()=>{var p=Demo();var reopened=ProjectStorage.Deserialize(ProjectStorage.Serialize(p with {SchemaVersion=18}));Equal(19,reopened.SchemaVersion);Equal(p.Supports.Single(s=>s.Name=="G1").GirderDetail!.LeftSection,reopened.Supports.Single(s=>s.Name=="G1").GirderDetail!.LeftSection);Equal(p.Joists[2].Definition.Right.SectionParameters,reopened.Joists[2].Definition.Right.SectionParameters);var old=ConditionAttachmentSpecs.Demo();var before=old.Joists.Select(PieceIdentity.Signature).ToArray();var round=ProjectStorage.Deserialize(ProjectStorage.Serialize(old with {SchemaVersion=18}));Equal(18,round.SchemaVersion);Equal(true,before.SequenceEqual(round.Joists.Select(PieceIdentity.Signature)));});
        test("girder assembly copies retain assignments and require their own marks",()=>{var w=ProjectWorkspace.FromSample(Demo());var g=w.Supports.Single(s=>s.Name=="G2");w.ApplyDetailing(w.PreviewModelTransform([g.Id],P(0,500),true,1,false));var copy=w.Supports.Last();Equal(g.GirderDetail!.LeftSection,copy.GirderDetail!.LeftSection);Equal(null,copy.GirderMark);w.Project.Validate();});
        test("mirrored connection detaches an unresolved fixed girder reference",()=>{
            var p=Demo();var g=p.Supports.Single(s=>s.Name=="G2");var d=g.GirderDetail!;
            var c=new SeatConnection(new(8),new(6),new(.375m),new(4),null,new(new(.1875m),new(4),FilletWeldSides.Near,"TEST",InstallationLocation.Shop),"SYNTHETIC","");
            // Imported fixed references may be retained with their dimensions when the library is unavailable.
            // Live smart profiles prohibit fabricated connections; manual connection editing detaches them.
            var imported=g with {GirderDetail=d with {Left=d.Left with {Connection=c},LeftSection=d.LeftSection! with {Reference=new("IMPORTED-MISSING","r1"),Follow=false}}};
            p=p with {Supports=p.Supports.Replace(g,imported)};p.Validate();var w=ProjectWorkspace.FromSample(p);
            w.ApplyDetailing(w.PreviewAssemblyTransform([g.Id],new(AssemblyTransform.MirrorVertical,default,default),false,true,false));
            var result=w.Supports.Single(s=>s.Id==g.Id).GirderDetail!;
            Equal(SeatConnections.Mirrored(c),result.Left.Connection);Equal(null,result.LeftSection);
            Equal(imported.GirderDetail!.RightSection,result.RightSection);Equal(d.Left.SectionParameters,result.Left.SectionParameters);
            w.Undo();Equal(imported.GirderDetail,w.Supports.Single(s=>s.Id==g.Id).GirderDetail);
        });
        test("rigid girder transforms retain unchanged section references",()=>{
            foreach(var op in new[]{AssemblyTransform.Rotate90,AssemblyTransform.MirrorHorizontal})
            {
                var w=ProjectWorkspace.FromSample(Demo());var g=w.Supports.Single(s=>s.Name=="G2");
                w.ApplyDetailing(w.PreviewAssemblyTransform([g.Id],new(op,default,default),false,true,false));
                Equal(g.GirderDetail,w.Supports.Single(s=>s.Id==g.Id).GirderDetail);w.Project.Validate();
            }
        });
        test("new section names appear at girder ends and diagram lists recorded parameters",()=>{var p=Demo();var g=p.Supports.Single(s=>s.Name=="G1");var labels=GirderSections.Labels(p,g);Equal(2,labels.Length);Equal(P(18,726),labels[0].At);Equal("G-WALL",labels[0].Text);Equal(P(982,726),labels[1].At);var diagram=p.Annotations.Single(a=>a.Kind==AnnotationKind.GirderElevation).Geometry(p);Equal(true,diagram.Labels.Any(l=>l.Text.Contains("Edge 1 1/4\"")));Equal(true,diagram.Labels.Any(l=>l.Text.Contains("Sections: G-WALL / G-COLUMN")));});
        foreach(var v in Enum.GetValues<DwgFileVersion>())test("native edge and girder section DWG "+v,()=>Folder(dir=>{var p=Demo();var file=Path.Combine(dir,"section.dwg");DwgExporter.Save(file,p,Options(v));var cad=DwgReader.Read(file);var text=cad.Entities.OfType<TextEntity>().Select(t=>t.Value).ToArray();Equal(2,text.Count(t=>t=="G-WALL"));Equal(2,text.Count(t=>t=="G-COLUMN"));Equal(true,text.Any(t=>t.Contains("TH type Entered-A")));}));
    }
    private static DwgExportOptions Options(DwgFileVersion v)=>new("Demo",null){Version=v,AllowDraft=true};
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"edge-girder-sections-demo.joist.json"),p);ExcelBomExporter.Save(Path.Combine(directory,"edge-girder-sections.xlsx"),p);
        var reports=new Dictionary<string,DwgExportReport>();foreach(var v in Enum.GetValues<DwgFileVersion>()){var name="edge-girder-sections-"+v;reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,Options(v));}File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Equal<T>(T e,T a){if(!EqualityComparer<T>.Default.Equals(e,a))throw new Exception($"Expected {e}; got {a}");}
    private static void Throws<T>(Action a)where T:Exception{try{a();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
    private static void Folder(Action<string> a){var p=Path.Combine(Path.GetTempPath(),"jd-section-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);try{a(p);}finally{Directory.Delete(p,true);}}
}
