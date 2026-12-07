using System.Collections.Immutable;
using System.Text.Json;
using ACadSharp.Entities;
using ACadSharp.IO;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;

internal static class TextBarSpecs
{
    private static PlanPoint P(decimal x,decimal y)=>new(new(x),new(y));
    internal static ProjectSnapshot Demo()
    {
        const string plan="Text and bars";
        var w=ProjectWorkspace.NewDrawing("Text and designation bars study",ProjectSettings.VideoWorkspaceDefaults.WithSample2Colors());
        w.SetPlan(new(Guid.NewGuid(),plan,"Synthetic text and designation bars","S-29",""){ReferenceSystemId=w.ReferenceSystems[0].Id});
        var bottom=new SupportElement(Guid.NewGuid(),plan,"B1",SupportKind.Beam,P(0,0),P(720,0),"1","W14x22",null,0);
        var top=bottom with {Id=Guid.NewGuid(),Name="B2",Start=P(0,360),End=P(720,360)};
        var definitions=new[]{"24LH09","24LH09","24K10","24K10","24K10","24K10","24LH09","24LH09","24LH09","24LH09","24LH09"};
        var joists=definitions.Select((name,i)=>new JoistInstance(Guid.NewGuid(),plan,"1","J"+(i+1),new(name,new(360),ReferenceLengthBasis.GridCenterToCenter,new(new(0)),new(new(0)),null,[]))
            {Label=MemberLabel.Defaults with {ShowMark=false,ShowSection=false},Placement=new(new(bottom.Id,0){DistanceFromStart=new(60*(i+1))},new(top.Id,0){DistanceFromStart=new(60*(i+1))})}).ToImmutableArray();
        var beams=Enumerable.Range(0,3).Select(i=>bottom with {Id=Guid.NewGuid(),Name="H"+i,Start=P(480,480+60*i),End=P(720,480+60*i),Section="W8x18"}).ToImmutableArray();
        var p=w.Project with {Supports=[bottom,top,..beams],Joists=joists};p.Validate();
        var bar=MemberDimensionChain.Create(p,plan,joists[0].Id,joists[^1].Id,P(660,130),true);
        var beamBar=MemberDimensionChain.Create(p,plan,beams[0].Id,beams[^1].Id,P(600,600),true);
        var low=DrawingClipboard.PlainText("W14x22(LOW)",plan) with {Start=P(25,80),TextRotationDegrees=90};
        var high=low with {Id=Guid.NewGuid(),Start=P(480,-24),Text="W14x22(HIGH)",TextRotationDegrees=0};
        var literal=DrawingClipboard.PlainText("TEST ONLY — NOT FOR CONSTRUCTION\nLiteral {braces}, \\P, 100% and %%d",plan) with {Start=P(0,-70),TextStyle=new(){Height=new(8),Bold=true,Italic=true,Underline=true}};
        p=p with {Annotations=[bar,beamBar,low,high,literal]};p.Validate();return p;
    }
    internal static void Run(Action<string,Action> test)
    {
        test("designation bars follow contiguous spatial runs and ignore individual piece marks",()=>{
            var p=Demo();var g=p.Annotations[0].Geometry(p);Equal("(2) 24LH09|(4) 24K10|(5) 24LH09",string.Join('|',g.Labels.Select(l=>l.Text)));Equal(3,g.Lines.Length);Equal(6,g.Triangles.Length);
            Equal(P(60,130),g.Lines[0].Start);Equal(P(120,130),g.Lines[0].End);
            var reordered=p.Annotations[0] with {Members=p.Annotations[0].Members.Reverse().ToImmutableArray()};Equal(string.Join('|',g.Labels),string.Join('|',reordered.Geometry(p).Labels));
        });
        test("designation arrows point outward and never exceed short spans",()=>{
            var p=Demo();var g=p.Annotations[0].Geometry(p);Equal(g.Lines[0].Start,g.Triangles[0].A);Equal(true,g.Triangles[0].B.X.Inches>g.Triangles[0].A.X.Inches);Equal(true,g.Triangles[1].B.X.Inches<g.Triangles[1].A.X.Inches);
            var a=p.Annotations[0] with {TextStyle=new(){Height=new(120)}};var h=a.Geometry(p);Equal(true,h.Triangles[0].B.X.Inches<=80);
        });
        test("horizontal members produce a vertical designation bar with rotated labels",()=>{
            var p=Demo();var g=p.Annotations[1].Geometry(p);Equal(1,g.Lines.Length);Equal(P(600,480),g.Lines[0].Start);Equal(P(600,600),g.Lines[0].End);Equal(90m,g.Labels[0].RotationDegrees);Equal("(3) W8x18",g.Labels[0].Text);
        });
        test("reversing member endpoints preserves ordered bar geometry",()=>{
            var p=Demo();var a=p.Annotations[1];var g=a.Geometry(p);var reversed=p with {Supports=p.Supports.Select(s=>s with {Start=s.End,End=s.Start}).ToImmutableArray()};Equal(string.Join('|',g.Lines),string.Join('|',a.Geometry(reversed).Lines));Equal(string.Join('|',g.Labels),string.Join('|',a.Geometry(reversed).Labels));
        });
        test("designation change splits bars live and retains singleton quantity without zero length arrows",()=>{
            var p=Demo();var j=p.Joists[1];var changed=p with {Joists=p.Joists.Replace(j,j with {Definition=j.Definition with {Designation="18K7"}})};changed.Validate();var g=changed.Annotations[0].Geometry(changed);Equal("(1) 24LH09",g.Labels[0].Text);Equal("(1) 18K7",g.Labels[1].Text);Equal(2,g.Lines.Length);Equal(4,g.Triangles.Length);
        });
        test("legacy piece mark bars retain original content until explicitly converted",()=>{
            var p=Demo();var old=p.Annotations[0] with {UseDesignationBars=false,TextStyle=null};var g=old.Geometry(p);Equal(1,g.Lines.Length);Equal(0,g.Triangles.Length);Equal(true,g.Labels[0].Text.Contains("J1 (24LH09)"));
        });
        test("text and designation styles survive save reopen and upgrade only new data to schema 15",()=>{
            var p=Demo() with {SchemaVersion=14};var saved=ProjectStorage.Deserialize(ProjectStorage.Serialize(p));Equal(15,saved.SchemaVersion);Equal(p.Annotations[4].TextStyle,saved.Annotations[4].TextStyle);Equal(p.Annotations[4].Text,saved.Annotations[4].Text);
            var old=p with {Annotations=p.Annotations.Select(a=>a with {UseDesignationBars=false,TextStyle=null}).ToImmutableArray()};Equal(14,ProjectStorage.Deserialize(ProjectStorage.Serialize(old)).SchemaVersion);
        });
        test("text style and bar edits are atomic undo redo operations without BOM changes",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var bom=JsonSerializer.Serialize(w.Bom);var a=w.Project.Annotations[2];w.ReplaceAnnotation(a with {Text="HIGH",TextStyle=a.TextStyle! with {Bold=true,Height=new(7),Justification=TextJustification.MiddleCenter}});w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();Equal("HIGH",w.Project.Annotations[2].Text);Equal(bom,JsonSerializer.Serialize(w.Bom));
        });
        test("invalid heights fonts justifications layers and incompatible annotations are rejected atomically",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var a=w.Project.Annotations[2];
            foreach(var style in new DrawingTextStyle[]{new(){Height=new(0)},new(){Height=new(121)},new(){Font="../font"},new(){Justification=(TextJustification)99},new(){Layer="MISSING"}})Throws<ArgumentException>(()=>w.ReplaceAnnotation(a with {TextStyle=style}));
            Throws<ArgumentException>(()=>w.ReplaceAnnotation(a with {UseDesignationBars=true}));Throws<ArgumentException>(()=>w.ReplaceAnnotation(a with {Text="\0"}));Throws<ArgumentException>(()=>w.ReplaceAnnotation(a with {Text=new('x',5001)}));Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("clipboard preserves literal multiline text rotation and formatting across plans",()=>{
            var p=Demo();var original=p.Annotations[4];var copied=DrawingClipboard.Decode(DrawingClipboard.Encode(original));Equal(original.Text,copied.Text);Equal(original.TextStyle,copied.TextStyle);
            var session=new DrawingPasteSession(p,"Other plan",copied);var preview=session.Preview(P(100,50));Equal("Other plan",preview.Plan);Equal(false,preview.Id==original.Id);Equal(preview.Id,session.Preview(P(200,60)).Id);Equal(P(100,50),preview.Start);Equal(original.TextStyle,preview.TextStyle);Equal(original.TextRotationDegrees,preview.TextRotationDegrees);
        });
        test("paste preview and cancel leave project untouched and prevent late commit",()=>{
            var p=Demo();var before=ProjectStorage.Serialize(p);var s=new DrawingPasteSession(p,"Text and bars",p.Annotations[2]);s.Preview(P(100,100));s.Cancel();Throws<InvalidOperationException>(()=>s.Pick(P(200,200)));Equal(before,ProjectStorage.Serialize(p));
        });
        test("one paste click creates one undo entry and stale source is rejected",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var source=w.Project;var s=new DrawingPasteSession(source,"Text and bars",source.Annotations[2]);var before=ProjectStorage.Serialize(source);var item=s.Pick(P(80,80));w.ApplyDetailing(w.PreviewCanvasDetail(source,item));Equal(6,w.Project.Annotations.Length);Throws<InvalidOperationException>(()=>s.Pick(P(90,90)));Throws<InvalidOperationException>(()=>w.PreviewCanvasDetail(source,item with {Id=Guid.NewGuid()}));w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));w.Redo();Equal(item.TextStyle,w.Project.Annotations.Last().TextStyle);
        });
        test("primitive clipboard translation preserves both endpoints without creating member links",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var original=DraftPrimitives.Create("Text and bars",AnnotationKind.DraftRectangle,P(10,20),P(80,90));var s=new DrawingPasteSession(w.Project,"Text and bars",DrawingClipboard.Decode(DrawingClipboard.Encode(original)));var item=s.Pick(P(100,200));Equal(P(170,270),item.End);w.ApplyDraftPrimitive(s.Source,item);w.Undo();Equal(5,w.Project.Annotations.Length);
        });
        test("clipboard rejects unsupported versions linked entities oversize and blank external text",()=>{
            var p=Demo();Throws<ArgumentException>(()=>DrawingClipboard.Encode(p.Annotations[0]));var text=DrawingClipboard.Encode(p.Annotations[2]);Throws<ArgumentException>(()=>DrawingClipboard.Decode(text.Replace("\"Version\":1","\"Version\":9")));Throws<ArgumentException>(()=>DrawingClipboard.Decode(new('x',100001)));
            Throws<ArgumentException>(()=>new DrawingPasteSession(p,"Text and bars",DrawingClipboard.PlainText(" ","Text and bars")));
            var linked=p.Annotations[2] with {Members=[p.Joists[0].Id]};Throws<ArgumentException>(()=>DrawingClipboard.Decode(DrawingClipboard.Encode(linked)));
        });
        test("Sample 2 colors preserve settings line patterns and undo exactly",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var before=ProjectStorage.Serialize(w.Project);var old=w.Settings;
            w.ReplaceSettings(old.WithSample2Colors());Equal("#FFFFFF",w.Settings.Layer("TEXT").ScreenColorHex);Equal("#D000A0",w.Settings.Layer("JOISTS").ScreenColorHex);Equal(old.Layer("GRID").LineType,w.Settings.Layer("GRID").LineType);Equal(old.DrawingScaleDenominator,w.Settings.DrawingScaleDenominator);w.Undo();Equal(before,ProjectStorage.Serialize(w.Project));
        });
        test("native sheet fitting includes long rotated text beyond its insertion point",()=>{
            var p=Demo();var a=p.Annotations[2] with {Text=new('W',100),Start=P(2000,2000),TextRotationDegrees=90};p=p with {Annotations=[a]};var report=DwgExporter.Preview(p,Options(p,DwgFileVersion.AutoCad2018));Equal(true,report.PlanHeightInches>3500);
        });
        test("text grip movement preserves rotation style and the rest of the drawing",()=>{
            var w=ProjectWorkspace.FromSample(Demo());var a=w.Project.Annotations[2];var moved=CanvasDetailing.MoveLabel(a,P(55,75));w.ApplyDetailing(w.PreviewCanvasDetail(w.Project,moved));Equal(a.TextStyle,moved.TextStyle);Equal(90m,moved.TextRotationDegrees);Equal(P(55,75),w.Project.Annotations[2].Start);w.Undo();Equal(a.Start,w.Project.Annotations[2].Start);
        });
        foreach(var version in Enum.GetValues<DwgFileVersion>())
        {
            test("native designation bars export filled triangles and live quantities "+version,()=>Folder(dir=>{
                var p=Demo();var path=Path.Combine(dir,"bars.dwg");DwgExporter.Save(path,p,Options(p,version));var doc=DwgReader.Read(path);Equal(8,doc.ModelSpace.Entities.OfType<Solid>().Count());Equal(true,doc.ModelSpace.Entities.OfType<MText>().Any(t=>t.Value=="(5) 24LH09"));Equal(true,doc.ModelSpace.Entities.OfType<Solid>().All(t=>t.Layer.Name=="MEMBER_LABELS"));
            }));
            foreach(var justify in Enum.GetValues<TextJustification>())
                test($"native text attachment {justify} and rotation survive {version}",()=>Folder(dir=>{
                    var p=Demo();var a=p.Annotations[2] with {TextStyle=new(){Justification=justify,Height=new(7.5m)},TextRotationDegrees=-30};p=p with {Annotations=[a]};var path=Path.Combine(dir,"text.dwg");DwgExporter.Save(path,p,Options(p,version));var text=DwgReader.Read(path).ModelSpace.Entities.OfType<MText>().Single();Equal((int)justify+1,(int)text.AttachmentPoint);Near(7.5,text.Height);Near(Math.Sqrt(3)/2,text.AlignmentPoint.X);Near(-.5,text.AlignmentPoint.Y);Equal("arial.ttf",text.Style.Filename);Near(0,text.RectangleWidth);
                }));
            foreach(var font in DrawingTextStyle.Fonts)
                test($"literal MTEXT and styled font {font} survive {version}",()=>Folder(dir=>{
                    var p=Demo();var a=p.Annotations[4] with {TextStyle=p.Annotations[4].TextStyle! with {Font=font}};p=p with {Annotations=[a]};var path=Path.Combine(dir,"text.dwg");DwgExporter.Save(path,p,Options(p,version));var text=DwgReader.Read(path).ModelSpace.Entities.OfType<MText>().Single();Equal("\\LTEST ONLY — NOT FOR CONSTRUCTION\\PLiteral \\{braces\\}, \\\\P, 100\\U+0025 and \\U+0025\\U+0025d\\l",text.Value);Equal(true,text.Style.Filename.EndsWith("bi.ttf"));
                }));
        }
    }
    private static DwgExportOptions Options(ProjectSnapshot p,DwgFileVersion v)=>new("Text and bars",p.ReferenceSystems[0].Id){Version=v};
    internal static void WriteSamples(string directory)
    {
        Directory.CreateDirectory(directory);var p=Demo();ProjectStorage.Save(Path.Combine(directory,"text-bars-demo.joist.json"),p);var reports=new Dictionary<string,DwgExportReport>();
        foreach(var version in Enum.GetValues<DwgFileVersion>())
        {var name="text-bars-"+version;reports[name]=DwgExporter.Save(Path.Combine(directory,name+".dwg"),p,Options(p,version));}
        File.WriteAllText(Path.Combine(directory,"export-reports.json"),JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Folder(Action<string> action){var path=Path.Combine(Path.GetTempPath(),"jd-text-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);try{action(path);}finally{Directory.Delete(path,true);}}
    private static void Equal<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
    private static void Near(double expected,double actual){if(Math.Abs(expected-actual)>1e-6)throw new Exception($"Expected {expected}; got {actual}");}
    private static void Throws<T>(Action action)where T:Exception{try{action();}catch(T){return;}throw new Exception("Expected "+typeof(T).Name);}
}
