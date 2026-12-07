using System.Collections.Immutable;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

/// <summary>Observed Charlotte JE3.03 placement, using BOM values independently transcribed in the existing source fixture.</summary>
internal static class CustomerReplaySpecs
{
    internal const string Plan="Charlotte car wash";
    internal static readonly decimal[] Stations=[6,36,66,127.25m,188.5m,249.75m,311,372.25m,433.5m,494.75m,524.75m,554.75m];
    internal static readonly string[] Marks=["J15","J16","J17","J18","J18","J18","J18","J18","J18","J17","J16","J15"];
    private static Guid Id(int n)=>Guid.Parse($"51000000-0000-0000-0000-{n:000000000000}");
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    private static SupportElement Wall(int n,string name,PlanPoint a,PlanPoint b)=>new(Id(n),Plan,name,SupportKind.ConcreteWall,a,b,"01",null,new(8),0)
        {Label=new(LabelAnchor.Midpoint,false,false,true,0,default)};
    private static SupportAttachment At(SupportElement s,decimal station,decimal offset)=>new(s.Id,0){DistanceFromStart=new(station),NormalOffset=new(offset)};

    internal static ProjectSnapshot Fixture()
    {
        var source=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"charlotte-observed.joist.json"));
        var w=ProjectWorkspace.FromSample(source with {SchemaVersion=1,ProjectName="Charlotte car-wash observed placement replay — software review",Joists=[],
            Supports=[],Plans=[],Annotations=[],Information=new(){Location="Charlotte, NC",ProjectNumber="JE3.03-REPLAY"}});
        // The four supports are wall CENTERLINES. Their 8-inch width gives the observed outside envelope.
        var west=Wall(1,"West 8-inch wall",P(-4,-4),P(-4,564.75m));
        var east=Wall(2,"East 8-inch wall",P(324.75m,-4),P(324.75m,564.75m));
        foreach(var wall in new[]{west,east,Wall(3,"South 8-inch wall",P(-4,-4),P(324.75m,-4)),Wall(4,"North 8-inch wall",P(-4,564.75m),P(324.75m,564.75m))})w.AddSupport(wall);
        w.SetPlan(new(Id(5),Plan,"CHARLOTTE CAR WASH — OBSERVED PLACEMENT REPLAY","JE3.03-R","TEST"){ScaleDenominator=48});
        for(var i=0;i<Stations.Length;i++)
        {
            var observed=source.Joists.First(j=>j.PieceMark==Marks[i]);
            var j=observed with {Id=Id(100+i),PlanId=Plan,PieceMark="P"+(i+1),DesignMark=Marks[i],IsTemporaryMark=true,AutomaticMark=null,Placement=null,
                Definition=observed.Definition with {ReferenceBasis=ReferenceLengthBasis.InsideWallFaces},
                Label=new(LabelAnchor.Start,true,false,false,0,P(-60,8))};
            w.Add(j);
            // Source tag is on the right: start at the east inside face. Station origin is the wall centerline corner, 4 inches below the clear-space origin.
            w.PlaceJoist(j.Id,new(At(east,Stations[i]+4,4),At(west,Stations[i]+4,-4)));
        }
        w.ApplyCombinedMarks(w.PreviewCombinedMarks(new(){Joists=true,Girders=false,UseDesignMarks=true}));
        var dimensions=new[]{
            Dimension(200,P(0,0),P(320.75m,0),P(0,-30),DimensionDirection.Horizontal),
            Dimension(201,P(-8,-8),P(328.75m,-8),P(0,-55),DimensionDirection.Horizontal),
            Dimension(202,P(0,0),P(0,560.75m),P(-35,0),DimensionDirection.Vertical),
            Dimension(203,P(-8,-8),P(-8,568.75m),P(-65,0),DimensionDirection.Vertical)};
        var notes=new[]{
            Note(210,P(-65,610),"SOFTWARE REPLAY — 12 OBSERVED CAR-WASH JOISTS; NOT A CONSTRUCTION ISSUE"),
            Note(211,P(-65,650),"Source: Charlotte IFC PDF page 4 / JE3.03; BOM page 2, J15–J18. Dimensions and mark order transcribed from visible source."),
            Note(212,P(-65,690),"Observed slope note: 5/16 inch : 12 inch. Numeric rise is unassigned; source BOM slope is blank."),
            Note(213,P(-65,730),"H2 bridging / 400 end attachments appear in the source. Exact row stations and connection fabrication values remain unverified and are not reconstructed.")};
        var result=w.Project with {Annotations=dimensions.Concat(notes).ToImmutableArray()};result.Validate();return result;
    }
    private static DrawingAnnotation Dimension(int id,PlanPoint a,PlanPoint b,PlanPoint line,DimensionDirection direction)=>new(Id(id),Plan,AnnotationKind.PointDimension,line,line,"","",1,null,[])
        {DetailAnchors=[new(null,LabelAnchor.Start,a),new(null,LabelAnchor.End,b)],DimensionDirection=direction,DetailTextHeight=new(4)};
    private static DrawingAnnotation Note(int id,PlanPoint at,string text)=>new(Id(id),Plan,AnnotationKind.Note,at,at,text,"",1,null,[]){TextStyle=new(){Height=new(5)}};

    internal static void Run(Action<string,Action> test)
    {
        test("Charlotte observed inside faces resolve from physical centered walls",()=>{
            var p=Fixture();Equal(12,p.Joists.Length);Equal(4,p.Supports.Length);
            for(var i=0;i<12;i++)
            {
                var j=p.Joists[i];var endpoints=PlacementOperations.Resolve(j.Placement!,p.Supports,Plan);
                Equal(P(320.75m,Stations[i]),endpoints.Start);Equal(P(0,Stations[i]),endpoints.End);Equal(Marks[i],j.PieceMark);
                Equal(new Length(320.75m),j.Definition.ReferenceLength);Equal(new Length(330.75m),j.Definition.HorizontalOverallLength);
                Equal(null,j.Definition.SlopeGeometry);Equal(null,j.Definition.Slope);
            }
            var rows=BomProjection.Build(p);Equal(4,rows.Length);Equal(12,rows.Sum(r=>r.Quantity));
            foreach(var mark in new[]{"J15","J16","J17","J18"})Equal(mark=="J18"?6:2,p.Joists.Count(j=>j.PieceMark==mark));
            // Drawing chains are independent of support centerline coordinates.
            Equal(560.75m,6+30+30+7*61.25m+30+30+6);Equal(336.75m,320.75m+8+8);Equal(576.75m,560.75m+8+8);
        });
        test("normal offset zero stays legacy while exact nonzero promotes schema 24",()=>{
            var legacy=ProjectStorage.Load(Path.Combine(AppContext.BaseDirectory,"charlotte-observed.joist.json"));
            Equal(false,ProjectStorage.Serialize(legacy).Contains("NormalOffset"));
            var p=Fixture();var loaded=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Equal(24,loaded.SchemaVersion);
            Equal(p.Joists[0].Placement,loaded.Joists[0].Placement);
        });
        test("signed normal offsets follow directed horizontal vertical and diagonal supports",()=>{
            foreach(var (end,expected) in new[]{(P(10,0),P(5,2)),(P(-10,0),P(-5,-2)),(P(0,10),P(-2,5)),(P(0,-10),P(2,-5)),(P(6,8),P(1.4m,5.2m))})
            {var s=Wall(1,"W",P(0,0),end);Equal(expected,PlacementOperations.AttachmentPoint(s,new(s.Id,.5m){NormalOffset=new(2)}));}
            var precise=Wall(1,"W",P(0,0),P(10,0));Equal(new Length(.000000000001m),PlacementOperations.AttachmentPoint(precise,new(precise.Id,.5m){NormalOffset=new(.000000000001m)}).Y);
            var diagonal=Wall(1,"W",P(0,0),P(10,10));Equal(P(3.585786m,6.414214m),PlacementOperations.AttachmentPoint(diagonal,new(diagonal.Id,.5m){NormalOffset=new(2)}));
        });
        test("column offsets and invalid stations reject rather than guessing a face",()=>{
            var s=Wall(1,"W",P(0,0),P(0,10));var column=s with {Kind=SupportKind.Column,End=s.Start,Thickness=null};
            Throws(()=>PlacementOperations.AttachmentPoint(column,new(column.Id,0){NormalOffset=new(1)}));
            foreach(var station in new[]{-1m,11m})Throws(()=>PlacementOperations.AttachmentPoint(s,At(s,station,4)));
        });
        test("placement and joist buffers retain exact face offsets",()=>{
            var p=Fixture();var j=p.Joists[0];Equal(j.Placement,PlacementDraft.From(j.Placement,p.Supports).ToPlacement());
            Equal(j.Placement,JoistDraft.From(j).ToInstance(j.Id).Placement);
            Equal(j.Placement!.Start,JoistAttachmentEditing.AtStation(p,Plan,j.Placement.Start.SupportId,j.Placement.Start.DistanceFromStart!.Value,new(4)));
            var draft=PlacementDraft.From(j.Placement,p.Supports);draft.StartNormalOffset="-1/32\"";Equal(new Length(-.03125m),draft.ToPlacement().Start.NormalOffset);
        });
        test("normal offset changing a face-bound section requires face reconfirmation",()=>{
            var p=ConditionAttachmentSpecs.Demo();var j=p.Joists[0];var d=JoistDraft.From(j);var section=p.EndDetailLibrary.Single(t=>t.Name=="W-PEN");
            d.SelectEndTemplate(section,false,true,j.Definition.RightTemplate!.FaceDistance);Equal(true,d.RightFaceConfirmed);
            d.SetPlacement(j.Placement! with {End=j.Placement!.End with {NormalOffset=new(1)}});Equal(false,d.RightFaceConfirmed);
            Throws(()=>JoistAttachmentEditing.Reattach(p,j,d.ToInstance(j.Id)));d.SelectEndTemplate(section,false,true,j.Definition.RightTemplate.FaceDistance);
            Equal(new Length(1),JoistAttachmentEditing.Reattach(p,j,d.ToInstance(j.Id),rightFaceConfirmed:d.RightFaceConfirmed).Placement!.End.NormalOffset);
        });
        test("Charlotte support edit re-marks derives span and undo restores source",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var before=ProjectStorage.Serialize(w.Project);var east=w.Supports.Single(s=>s.Name.StartsWith("East"));
            w.ReplaceSupport(east with {Start=P(336.75m,-4),End=P(336.75m,564.75m)});Equal(true,w.Bom.All(r=>r.NeedsRemark));
            Equal(true,w.Project.Joists.All(j=>j.Definition.ReferenceLength==new Length(332.75m) && j.Placement!.Start.NormalOffset==new Length(4)));
            w.ApplyCombinedMarks(w.PreviewCombinedMarks(new(){Joists=true,Girders=false,UseDesignMarks=true}));Equal(false,w.Bom.Any(r=>r.NeedsRemark));
            w.Undo();w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("joist end reversal exchanges face offsets while retaining physical bearings",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var j=w.Project.Joists[0];var pair=PlacementOperations.Resolve(j.Placement!,w.Supports,Plan);
            w.ApplyDetailing(w.PreviewReverseJoistEnds([j.Id]));var next=w.Project.Joists[0];var after=PlacementOperations.Resolve(next.Placement!,w.Supports,Plan);
            Equal(pair.Start,after.End);Equal(pair.End,after.Start);Equal(new Length(-4),next.Placement!.Start.NormalOffset);Equal(new Length(4),next.Placement.End.NormalOffset);
        });
        test("reversing a support direction uses the documented left side convention",()=>{
            var s=Wall(1,"W",P(0,0),P(0,20));var a=At(s,5,4);Equal(P(-4,5),PlacementOperations.AttachmentPoint(s,a));
            Equal(P(4,15),PlacementOperations.AttachmentPoint(s with {Start=s.End,End=s.Start},a));
        });
        foreach(var operation in Enum.GetValues<AssemblyTransform>())test("assembly copy transforms normal offsets without changing physical geometry "+operation,()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var source=w.Project;var t=new OrthogonalTransform(operation,P(0,0),P(1500,1500));
            w.ApplyDetailing(w.PreviewAssemblyTransform([source.Joists[0].Id],t,true,true,true));var copies=w.Project.Joists.Where(j=>!source.Joists.Any(o=>o.Id==j.Id)).ToArray();Equal(12,copies.Length);
            for(var i=0;i<12;i++){var old=PlacementOperations.Resolve(source.Joists[i].Placement!,source.Supports,Plan);var next=PlacementOperations.Resolve(copies[i].Placement!,w.Supports,Plan);Equal(t.Point(old.Start),next.Start);Equal(t.Point(old.End),next.End);Equal(source.Joists[i].Definition.ReferenceLength,copies[i].Definition.ReferenceLength);}
        });
        test("plan copy retains bearing offsets and remaps support links",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());w.ApplyDetailing(w.PreviewCopyPlan(Plan,"Copied review"));var copies=w.Project.Joists.Where(j=>j.PlanId=="Copied review").ToArray();Equal(12,copies.Length);
            for(var i=0;i<12;i++){Equal(P(320.75m,Stations[i]),PlacementOperations.Resolve(copies[i].Placement!,w.Supports,"Copied review").Start);Equal(new Length(-4),copies[i].Placement!.End.NormalOffset);}
        });
        test("move and repeated copy along bearing walls preserve the entered normal offset",()=>{
            var w=ProjectWorkspace.FromSample(Fixture());var original=w.Project.Joists[0];
            w.ApplyDetailing(w.PreviewModelTransform([original.Id],P(0,10),true,2,false));
            var copies=w.Project.Joists.Where(j=>j.Id!=original.Id && j.Placement!.Start.DistanceFromStart is {Inches:20 or 30}).ToArray();Equal(2,copies.Length);
            foreach(var copy in copies){Equal(new Length(4),copy.Placement!.Start.NormalOffset);Equal(new Length(-4),copy.Placement.End.NormalOffset);Equal(new Length(320.75m),copy.Definition.ReferenceLength);}
            w.Undo();var before=ProjectStorage.Serialize(w.Project);Throws(()=>w.PreviewModelTransform([original.Id],P(1,0),false,1,false));Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("repeated joist entry applies face offsets to every independent station",()=>{
            var p=Fixture();var w=ProjectWorkspace.FromSample(p with {Joists=[],Annotations=[]});var east=w.Supports[1];var west=w.Supports[0];
            var d=new JoistRunDraft(){StartSupportId=east.Id,EndSupportId=west.Id,UseStations=true,StartStation="10\"",EndStation="10\"",StartStep="30\"",EndStep="30\"",StartNormalOffset="4\"",EndNormalOffset="-4\"",Count="3",Designation="18KCS2"};
            var added=w.AddJoistRun(d.ToRequest(w.Project));Equal(3,added.Length);Equal(true,added.All(j=>j.Definition.ReferenceLength==new Length(320.75m)));
            Equal(P(320.75m,66),PlacementOperations.Resolve(added[2].Placement!,w.Supports,Plan).Start);w.Undo();Equal(0,w.Project.Joists.Length);
        });
        foreach(var version in Enum.GetValues<DwgFileVersion>())test("Charlotte native DWG reference endpoints dimensions and mark labels "+version,()=>Folder(dir=>{
            var p=Fixture();var file=Path.Combine(dir,"car-wash.dwg");var report=DwgExporter.Save(file,p,new(Plan,null){Version=version});
            Equal(true,report.CanExport);Equal(12,report.PlacedJoists);Equal(0,report.UnplacedJoists);Equal(0,report.PendingMarks);
            var cad=DwgReader.Read(file);var lines=cad.ModelSpace.Entities.OfType<Line>().Where(l=>l.Layer.Name=="JOISTS").ToArray();Equal(12,lines.Length);
            foreach(var y in Stations)Equal(true,lines.Any(l=>Near(l.StartPoint.X,320.75) && Near(l.EndPoint.X,0) && Near(l.StartPoint.Y,(double)y) && Near(l.EndPoint.Y,(double)y)));
            var dims=cad.ModelSpace.Entities.OfType<DimensionLinear>().Select(d=>d.Measurement).Order().ToArray();Equal(4,dims.Length);foreach(var value in new[]{320.75,336.75,560.75,576.75})Equal(true,dims.Any(d=>Near(d,value)));
            var labels=cad.ModelSpace.Entities.OfType<TextEntity>().Select(t=>t.Value).ToArray();foreach(var mark in Marks.Distinct())Equal(true,labels.Contains(mark));
        }));
        test("Charlotte save reopen package source BOM and every file hash reconcile",()=>Folder(dir=>{
            var p=Fixture();var file=Path.Combine(dir,"saved.joist.json");ProjectStorage.Save(file,p);var reopened=ProjectStorage.Load(file);Equal(ProjectStorage.Serialize(p),ProjectStorage.Serialize(reopened));
            var preview=DeliverablePackage.Preview(reopened);Equal(true,preview.CanExport);var target=Path.Combine(dir,"Package");var manifest=DeliverablePackage.Save(target,preview);
            Equal(1,manifest.Sheets.Length);foreach(var f in manifest.Files)Equal(f.Sha256,Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(target,f.Name)))));
            CheckWorkbook(Path.Combine(target,"Joist-BOM.xlsx"));Equal(ProjectStorage.Serialize(reopened),ProjectStorage.Serialize(ProjectStorage.Load(Path.Combine(target,"Source.joist.json"))));
        }));
    }
    private static void CheckWorkbook(string path)
    {
        using var zip=ZipFile.OpenRead(path);XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var sheets=zip.Entries.Where(e=>e.FullName.StartsWith("xl/worksheets/")).Select(e=>{using var s=e.Open();return XDocument.Load(s);}).ToArray();
        var print=sheets.Single(x=>x.Descendants(ns+"t").Any(t=>t.Value.Contains("JOIST BILL OF MATERIAL")));
        Equal(12,print.Descendants(ns+"c").Where(c=>c.Attribute("r")!.Value.StartsWith("E") && c.Element(ns+"f") is not null).Sum(c=>int.Parse(c.Element(ns+"v")!.Value)));
        foreach(var mark in Marks.Distinct())Equal(true,print.Descendants(ns+"t").Any(t=>t.Value==mark));
    }
    internal static void WriteSamples(string dir)
    {
        Directory.CreateDirectory(dir);var p=Fixture();ProjectStorage.Save(Path.Combine(dir,"charlotte-car-wash-replay.joist.json"),p);
        ExcelBomExporter.Save(Path.Combine(dir,"charlotte-car-wash-bom.xlsx"),p,ExcelBomLayout.SampleSchedule);CheckWorkbook(Path.Combine(dir,"charlotte-car-wash-bom.xlsx"));
        var reports=new Dictionary<string,DwgExportReport>();foreach(var v in Enum.GetValues<DwgFileVersion>())reports["charlotte-car-wash-"+v]=DwgExporter.Save(Path.Combine(dir,"charlotte-car-wash-"+v+".dwg"),p,new(Plan,null){Version=v});
        File.WriteAllText(Path.Combine(dir,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
        var package=Path.Combine(dir,"Package");if(!Directory.Exists(package))DeliverablePackage.Save(package,DeliverablePackage.Preview(p));
        var packageReports=DeliverablePackage.Preview(p).Sheets.ToDictionary(s=>Path.GetFileNameWithoutExtension(s.FileName),s=>s.Report);
        File.WriteAllText(Path.Combine(dir,"package-export-reports.json"),JsonSerializer.Serialize(packageReports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static bool Near(double a,double b)=>Math.Abs(a-b)<.000001;
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Expected validation error.");}
    private static void Folder(Action<string> action){var dir=Path.Combine(Path.GetTempPath(),"jd-customer-replay-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{action(dir);}finally{Directory.Delete(dir,true);}}
}
