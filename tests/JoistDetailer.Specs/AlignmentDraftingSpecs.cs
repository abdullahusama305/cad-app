using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
internal static class AlignmentDraftingSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static void Run(Action<string,Action> test)
    {
        test("ordered grid picks promote the last reference and never mix axes with dimensions",()=>
        {
            var a=Guid.NewGuid();var b=Guid.NewGuid();var c=Guid.NewGuid();var s=new OrderedGridSelection();
            s.Pick(GridSelectionKind.Axis,a,false);s.Pick(GridSelectionKind.Axis,b,true);s.Pick(GridSelectionKind.Axis,a,true);
            Equal(2,s.Ids.Count);Equal(a,s.Reference);Equal(b,s.Ids[0]);
            s.Pick(GridSelectionKind.Dimension,c,true);Equal(1,s.Ids.Count);Equal(c,s.Reference);
            s.Retain([]);Equal(null,s.Reference);
        });
        foreach(var side in Enum.GetValues<GridAlignmentSide>())
        foreach(var rotation in new[]{0,180})
            test($"{side} alignment at {rotation} degrees uses last selected extent and preserves grid data",()=>
            {
                var w=ProjectWorkspace.NewDrawing("Align",ProjectSettings.VideoWorkspaceDefaults);var s=w.ReferenceSystems[0];
                var family=side is GridAlignmentSide.Left or GridAlignmentSide.Right?GridAxisFamily.Y:GridAxisFamily.X;
                var axis=s.Axes.First(a=>a.Family==family) with {Transform=new(rotation,default),Start=new(0),End=new(600)};
                var b=axis with {Id=Guid.NewGuid(),Name="Target",Coordinate=new(120),Start=new(30),End=new(650),StartBubbleOffset=P(5,8),EndBubbleOffset=P(10,12)};
                s=s with {Axes=s.Axes.Replace(s.Axes.First(a=>a.Family==family),axis).Add(b)};w.ReplaceReferenceSystem(s);
                var before=ProjectStorage.Serialize(w.Project);var order=new OrderedGridSelection();order.Pick(GridSelectionKind.Axis,b.Id,false);order.Pick(GridSelectionKind.Axis,axis.Id,true);
                w.AlignSelectedGrid(order,s.Id,side);var result=w.ReferenceSystems[0].Axes.Single(a=>a.Id==b.Id);
                var e=GridGeometry.Ends(axis);var r=GridGeometry.Ends(result);
                decimal Target((PlanPoint Start,PlanPoint End) v)=>side switch {GridAlignmentSide.Left=>Math.Min(v.Start.X.Inches,v.End.X.Inches),GridAlignmentSide.Right=>Math.Max(v.Start.X.Inches,v.End.X.Inches),GridAlignmentSide.Bottom=>Math.Min(v.Start.Y.Inches,v.End.Y.Inches),_=>Math.Max(v.Start.Y.Inches,v.End.Y.Inches)};
                Equal(Target(e),Target(r));Equal(b.Coordinate,result.Coordinate);Equal(b.StartBubbleOffset,result.StartBubbleOffset);Equal(b.EndBubbleOffset,result.EndBubbleOffset);
                w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();w.Project.Validate();
            });
        test("dimension alignment preserves both label offsets custom text and measurements with one undo",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var old=w.GridDimensions[0];var selection=new OrderedGridSelection();
            foreach(var d in w.GridDimensions)selection.Pick(GridSelectionKind.Dimension,d.Id,true);
            w.AlignSelectedGrid(selection,w.ReferenceSystems[0].Id);
            Equal(740m,w.GridDimensions[0].LineCoordinate.Inches);Equal(old.LabelNormalOffset,w.GridDimensions[0].LabelNormalOffset);Equal(old.TextOverride,w.GridDimensions[0].TextOverride);
            Equal(120m,GridDimensionOperations.Measure(w.ReferenceSystems[0],w.GridDimensions[0]).Inches);
            w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
            w.RemoveGridDimensions(selection.Ids);Equal(0,w.GridDimensions.Length);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("incompatible alignment or extents invalidating a linked column reject the entire transaction",()=>
        {
            var w=ProjectWorkspace.FromSample(ReviewImprovementSpecs.Demo());var original=w.Project;var system=w.ReferenceSystems[0];var axes=system.Axes.Where(a=>a.Family==GridAxisFamily.X).ToArray();
            var reference=axes[0] with {Id=Guid.NewGuid(),Name="Short reference",Coordinate=new(-100),Start=new(100),End=new(400)};
            w.ReplaceReferenceSystem(system with {Axes=system.Axes.Add(reference)});var before=ProjectStorage.Serialize(w.Project);
            Throws<ArgumentException>(()=>w.AlignGridEnds(system.Id,axes.Select(a=>a.Id),reference.Id,true,true));Equal(before,ProjectStorage.Serialize(w.Project));
            var selection=new OrderedGridSelection();foreach(var a in system.Axes.Take(2))selection.Pick(GridSelectionKind.Axis,a.Id,true);
            Throws<ArgumentException>(()=>w.AlignSelectedGrid(selection,system.Id,GridAlignmentSide.Right));Equal(before,ProjectStorage.Serialize(w.Project));
            w.Undo();Equal(ProjectStorage.Serialize(original),ProjectStorage.Serialize(w.Project));
        });
        test("construction targets keep original axes and exact signed offsets even with existing axis names",()=>
        {
            var w=ProjectWorkspace.FromSample(Demo());var s=w.ReferenceSystems[0];var before=ProjectStorage.Serialize(w.Project);
            var request=new GridOffsetRequest(s.Axes[0].Id,new(12),2,OffsetDirection.Negative,"X",1,"");
            w.OffsetAxisToConstruction(s.Id,request,"Drafting");Equal(s,w.ReferenceSystems[0]);
            Equal(-12m,w.Project.ConstructionLines[^2].Start.X.Inches);Equal(-24m,w.Project.ConstructionLines[^1].Start.X.Inches);
            w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
            var line=w.Project.ConstructionLines[0];w.OffsetConstructionLine(line.Id,new(7.5m),2,OffsetDirection.Positive);
            Equal(line.Start.X.Inches-7.5m,w.Project.ConstructionLines[^2].Start.X.Inches);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
        });
        foreach(var kind in new[]{AnnotationKind.DraftLine,AnnotationKind.DraftRectangle,AnnotationKind.DraftEllipse,AnnotationKind.DraftPoint})
            test($"{kind} placement preview cancel stale source edit copy and undo preserve the BOM",()=>
            {
                var w=ProjectWorkspace.FromSample(Demo());var original=ProjectStorage.Serialize(w.Project);var bom=JsonSerializer.Serialize(w.Bom);var s=new DraftPrimitiveSession(w.Project,"Drafting",kind);
                if(kind!=AnnotationKind.DraftPoint){Equal(null,s.Pick(P(10,20)));Throws<ArgumentException>(()=>s.Preview(P(10,20)));}
                var preview=s.Preview(P(40,60));Equal(original,ProjectStorage.Serialize(w.Project));
                var item=s.Pick(P(40,60))!;w.ApplyDraftPrimitive(s.Source,item);Equal(bom,JsonSerializer.Serialize(w.Bom));
                var edited=DraftPrimitives.Move(item,P(3.25m,-4.5m));w.ApplyDraftPrimitive(w.Project,edited);Equal(item.Start.X.Inches+3.25m,w.Project.Annotations[^1].Start.X.Inches);
                var copy=w.CopyAnnotation(item.Id,P(20,30));Equal(edited.Start.X.Inches+20,copy.Start.X.Inches);Equal(item.PointDiameter,copy.PointDiameter);
                w.Undo();w.Undo();w.Undo();Equal(original,ProjectStorage.Serialize(w.Project));
                var cancelled=new DraftPrimitiveSession(w.Project,"Drafting",kind);cancelled.Cancel();Throws<InvalidOperationException>(()=>cancelled.Pick(P(1,2)));
                var stale=new DraftPrimitiveSession(w.Project,"Drafting",kind);w.AddConstructionLine(new(Guid.NewGuid(),"Drafting","New",P(0,0),P(1,1)));var before=ProjectStorage.Serialize(w.Project);
                Throws<InvalidOperationException>(()=>w.ApplyDraftPrimitive(stale.Source,item));Equal(before,ProjectStorage.Serialize(w.Project));
            });
        test("draft rectangle ellipse and dot geometry uses exact corners and persistent snap points",()=>
        {
            var p=Demo();var rect=p.Annotations.First(a=>a.Kind==AnnotationKind.DraftRectangle);var ellipse=p.Annotations.First(a=>a.Kind==AnnotationKind.DraftEllipse);
            Equal(4,rect.Geometry(p).Lines.Length);var e=ellipse.Geometry(p).Ellipses.Single();Equal(P(240,110),e.Center);Equal(60m,e.RadiusX.Inches);Equal(30m,e.RadiusY.Inches);
            Equal(true,DraftPrimitives.Snaps(p,"Drafting").Any(s=>s.Point==P(40,80)));
            Equal(0,DraftPrimitives.Snaps(p with {HiddenDrawingLayers=["OTHER"]},"Drafting").Count());
            var w=ProjectWorkspace.FromSample(p);foreach(var line in p.ConstructionLines)w.RemoveConstructionLine(line.Id);
            Equal(4,w.Project.Annotations.Count(a=>a.Kind==AnnotationKind.DraftPoint));Equal(rect,w.Project.Annotations.Single(a=>a.Id==rect.Id));
            Throws<ArgumentException>(()=>DraftPrimitives.Create("Drafting",AnnotationKind.DraftPoint,P(0,0),default,new(0)));
            Throws<ArgumentException>(()=>DraftPrimitives.SetGrip(rect,1,P(40,80)));
        });
        test("schema 13 roundtrip and plan copies preserve primitives and displaced text while schema 12 still loads",()=>
        {
            var p=Demo();var saved=ProjectStorage.Deserialize(ProjectStorage.Serialize(p with {SchemaVersion=1}));Equal(13,saved.SchemaVersion);
            Equal(ProjectStorage.Serialize(p with {SchemaVersion=13}),ProjectStorage.Serialize(saved));
            var legacy=InteractionParitySpecs.Demo() with {SchemaVersion=12};Equal(12,ProjectStorage.Deserialize(ProjectStorage.Serialize(legacy)).SchemaVersion);
            var w=ProjectWorkspace.FromSample(p);w.ApplyDetailing(w.PreviewCopyPlan("Drafting","Copy"));
            Equal(p.Annotations.Length,w.Project.Annotations.Count(a=>a.Plan=="Copy"));
            Equal(ProjectSnapshot.CurrentSchemaVersion,ProjectStorage.Deserialize(ProjectStorage.Serialize(w.Project)).SchemaVersion);
        });
        test("native displaced grid text follows local axes through quarter turns and both axis families",()=>WithFolder(folder=>
        {
            foreach(var family in Enum.GetValues<GridAxisFamily>())foreach(var degrees in new[]{0,90,180,270})
            {
                var w=ProjectWorkspace.NewDrawing("Rotated text",ProjectSettings.VideoWorkspaceDefaults);var system=w.ReferenceSystems[0];
                var axis=system.Axes.First(a=>a.Family==family);w.AddOffsetAxes(system.Id,new(axis.Id,new(120),1,OffsetDirection.Positive,"Test",1,""));
                system=w.ReferenceSystems[0];w.ReplaceReferenceSystem(system with {Axes=system.Axes.Select(a=>a with {Transform=new(degrees,P(100,200))}).ToImmutableArray()});system=w.ReferenceSystems[0];
                var dim=new GridDimension(Guid.NewGuid(),system.Id,axis.Id,system.Axes[^1].Id,new(700),new(12)){LabelNormalOffset=new(36)};w.AddGridDimension(dim);
                var geometry=GridGeometry.Dimension(system,dim);var path=Path.Combine(folder,"rotated.dwg");DwgExporter.Save(path,w.Project,new(null,system.Id));
                var entity=DwgReader.Read(path).Entities.OfType<DimensionLinear>().Single();var gap=entity.Style.DimensionLineGap+entity.Style.TextHeight*.5;
                Near((double)geometry.Label.X.Inches,entity.TextMiddlePoint.X+Math.Sin(entity.Rotation)*gap);
                Near((double)geometry.Label.Y.Inches,entity.TextMiddlePoint.Y-Math.Cos(entity.Rotation)*gap);Near(120,entity.Measurement);
            }
        }));
        foreach(var version in Enum.GetValues<DwgFileVersion>())
            test($"{version} native ellipses filled dots and displaced dimensions survive save reopen",()=>WithFolder(folder=>
            {
                var p=Demo();var path=Path.Combine(folder,"draft.dwg");DwgExporter.Save(path,p,Options(p,version));var doc=DwgReader.Read(path);
                var ellipses=doc.Entities.OfType<Ellipse>().ToArray();Equal(2,ellipses.Length);
                Near(.5,ellipses[0].RadiusRatio);Near(.3,ellipses[1].RadiusRatio);Near(50,ellipses[1].MajorAxisEndPoint.Y);
                var dots=doc.Entities.OfType<LwPolyline>().Where(l=>l.Vertices.Count==2 && l.ConstantWidth==3).ToArray();Equal(4,dots.Length);
                Equal(true,dots.All(d=>d.IsClosed && d.Vertices.All(v=>v.Bulge==1)));
                var dim=doc.Entities.OfType<DimensionLinear>().Single(d=>d.Text=="EQ.");Near(120,dim.Measurement);
                Near(672.64,dim.TextMiddlePoint.Y);var before=dim.TextMiddlePoint;dim.UpdateBlock();Near(before.Y,dim.TextMiddlePoint.Y);
                DwgWriter.Write(path,doc);Near(before.Y,DwgReader.Read(path).Entities.OfType<DimensionLinear>().Single(d=>d.Text=="EQ.").TextMiddlePoint.Y);
            }));
    }
    internal static ProjectSnapshot Demo()
    {
        var w=ProjectWorkspace.NewDrawing("Alignment and drafting study",ProjectSettings.VideoWorkspaceDefaults);var s=w.ReferenceSystems[0];
        w.AddOffsetAxes(s.Id,new(s.Axes[0].Id,new(120),2,OffsetDirection.Positive,"X",1,""));s=w.ReferenceSystems[0];
        w.ReplaceReferenceSystem(s with {Axes=s.Axes.Select((a,i)=>a.Family==GridAxisFamily.X && i>0?a with {Start=new(20*i),End=new(600+20*i)}:a).ToImmutableArray()});s=w.ReferenceSystems[0];
        w.SetPlan(new(Guid.NewGuid(),"Drafting","Alignment / independent line work","S-26",""){ReferenceSystemId=s.Id});
        var dims=w.AddGridDimensionChain(s.Id,s.Axes[0].Id,s.Axes[3].Id,new(700));
        w.ReplaceGridDimension(dims[0] with {TextOverride="EQ.",LabelOffset=new(8),LabelNormalOffset=new(-36)});
        w.ReplaceGridDimension(dims[1] with {LineCoordinate=new(740)});
        foreach(var x in new[]{40,100})w.AddConstructionLine(new(Guid.NewGuid(),"Drafting","CL-X"+x,P(x,20),P(x,220)));
        foreach(var y in new[]{80,140})w.AddConstructionLine(new(Guid.NewGuid(),"Drafting","CL-Y"+y,P(0,y),P(400,y)));
        void Add(AnnotationKind kind,PlanPoint start,PlanPoint end)=>w.ApplyDraftPrimitive(w.Project,DraftPrimitives.Create("Drafting",kind,start,end));
        Add(AnnotationKind.DraftRectangle,P(40,80),P(100,140));Add(AnnotationKind.DraftLine,P(40,110),P(100,110));
        Add(AnnotationKind.DraftEllipse,P(180,80),P(300,140));Add(AnnotationKind.DraftEllipse,P(330,80),P(360,180));
        foreach(var x in new[]{40,100})foreach(var y in new[]{80,140})Add(AnnotationKind.DraftPoint,P(x,y),P(x,y));
        return w.Project;
    }
    internal static ProjectSnapshot Aligned(ProjectSnapshot p)
    {
        var w=ProjectWorkspace.FromSample(p);var selection=new OrderedGridSelection();var s=w.ReferenceSystems[0];
        foreach(var a in s.Axes.Where(a=>a.Family==GridAxisFamily.X).Reverse())selection.Pick(GridSelectionKind.Axis,a.Id,true);
        w.AlignSelectedGrid(selection,s.Id,GridAlignmentSide.Top);w.AlignSelectedGrid(selection,s.Id,GridAlignmentSide.Bottom);
        foreach(var d in w.GridDimensions)selection.Pick(GridSelectionKind.Dimension,d.Id,true);w.AlignSelectedGrid(selection,s.Id);
        return w.Project;
    }
    private static DwgExportOptions Options(ProjectSnapshot p,DwgFileVersion version)=>new("Drafting",p.ReferenceSystems[0].Id){Version=version};
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var reports=new Dictionary<string,DwgExportReport>();var original=Demo();
        foreach(var pair in new[]{(Name:"drafting-before",Project:original),(Name:"drafting-aligned",Project:Aligned(original))})
        {
            ProjectStorage.Save(Path.Combine(directory,pair.Name+".joist.json"),pair.Project);ExcelBomExporter.Save(Path.Combine(directory,pair.Name+".xlsx"),pair.Project);
            foreach(var version in Enum.GetValues<DwgFileVersion>()){var name=pair.Name+"-"+version;reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),pair.Project,Options(pair.Project,version));}
        }
        File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void WithFolder(Action<string> action){var p=Path.Combine(Path.GetTempPath(),"jd-draft-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);try{action(p);}finally{Directory.Delete(p,true);}}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Near(double expected,double actual){if(Math.Abs(expected-actual)>.000001)throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action)where T:Exception{try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
