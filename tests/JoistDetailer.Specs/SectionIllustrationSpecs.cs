using System.Xml.Linq;
using JoistDetailer.Core;

internal static class SectionIllustrationSpecs
{
    internal static void Run(Action<string,Action> test)
    {
        test("all 66 section choices have complete bounded vector artwork and standalone SVG",()=>
        {
            Eq(66,SmartSections.Conditions.Length);
            foreach(var c in SmartSections.Conditions)
            {
                var p=SectionIllustrations.For(c.Code);Eq(c.Code,p.Code);Eq(true,p.Captions.Any());Eq(c.Special,p.Strokes.IsEmpty);
                foreach(var stroke in p.Strokes){Eq(true,stroke.Points.Length>=2);foreach(var point in stroke.Points)Eq(true,point.X>=0&&point.X<=264&&point.Y>=0&&point.Y<=166);}
                var doc=XDocument.Parse(SectionIllustrations.Svg(c.Code));Eq("0 0 264 166",doc.Root!.Attribute("viewBox")!.Value);Eq(p.Strokes.Length,doc.Descendants().Count(x=>x.Name.LocalName=="polyline"));Eq(p.Captions.Length,doc.Descendants().Count(x=>x.Name.LocalName=="text"));
            }
        });
        test("shoe holes extended chords and paired seats change their corresponding artwork",()=>
        {
            Eq(true,Has("600","shoe hole"));Eq(false,Has("600b","shoe hole"));Eq(false,Has("600c","shoe hole"));
            var normal=SectionIllustrations.For("600").Strokes.Single(s=>s.Role=="top chord");var extended=SectionIllustrations.For("600a").Strokes.Single(s=>s.Role=="top chord");Eq(true,extended.Points[0].X<normal.Points[0].X);
            Eq(2,SectionIllustrations.For("601").Strokes.Count(s=>s.Role=="top chord"));Eq(1,SectionIllustrations.For("600").Strokes.Count(s=>s.Role=="top chord"));Eq(true,Has("600d","column under beam"));Eq(false,Has("600","column under beam"));
        });
        test("wall pocket face angle and top wall families have distinct concrete and bearing geometry",()=>
        {
            Eq(true,Has("604a","wall pocket"));Eq(true,Has("604a","pocket bearing angle"));Eq(false,Has("604c","pocket bearing angle"));Eq(false,Has("604b","wall pocket"));
            Eq(true,Has("700a","wall pocket"));Eq(true,Has("700b","face seat angle"));Eq(false,Has("700","face seat angle"));
            foreach(var code in new[]{"604a","604b","604c","605","605a","615","615a","700","700a","700b","701"})Eq(true,Has(code,"concrete hatch"));
        });
        test("column face edge I-column and lower beam flange conditions retain their unique features",()=>
        {
            foreach(var code in new[]{"606","606a","607","607a","704","704a","705","705a"})Eq(true,Has(code,"face seat angle"));
            foreach(var code in new[]{"612","613","708a","709a"}){Eq(true,Has(code,"I column web"));Eq(true,Has(code,"web seat"));}
            foreach(var c in SmartSections.Conditions.Where(c=>c.HasEdge))Eq(true,SectionIllustrations.For(c.Code).Captions.Any(t=>t.Text=="EDGE"));
            Eq(true,Has("616","lower flange seat"));Eq(false,Has("616","shoe hole"));
        });
        test("bottom-chord bearing and continuous bearing sketches have no generic seat placeholder",()=>
        {
            foreach(var code in new[]{"614","614a","615","615a"}){Eq(false,Has(code,"seat chord"));Eq(true,Has(code,"bottom chord"));Eq(true,SectionIllustrations.For(code).Captions.Any(t=>t.Text=="BD"));}
            Eq(true,Has("614a","continuous open web"));Eq(false,Has("614","continuous open web"));Eq(true,Has("615a","continuous open web"));Eq(true,SectionIllustrations.For("615").Captions.Any(t=>t.Text=="face of wall"));
        });
        test("six girder side plate variants have different flange plate or dimension paths",()=>
        {
            var signatures=new HashSet<string>();foreach(var c in SmartSections.Conditions.Where(c=>c.SidePlate)){Eq(true,Has(c.Code,"side connection plate"));Eq(false,Has(c.Code,"end diagonal"));signatures.Add(Geometry(c.Code));}
            Eq(6,signatures.Count);Eq(true,SectionIllustrations.For("703").Strokes.Any(s=>s.Role=="side member upper flange"&&s.Ink==SectionInk.Member));Eq(true,SectionIllustrations.For("702").Strokes.Any(s=>s.Role=="side member upper flange"&&s.Ink==SectionInk.Support));
        });
        test("related condition variants remain distinguishable without relying on their title",()=>
        {
            foreach(var family in new[]{new[]{"600","600a","600b","600c","600d","600e"},new[]{"604a","604b","604c"},new[]{"608","608a","609","609a","609b","609c"},new[]{"614","614a","615","615a","616"},new[]{"700","700a","700b","701"},new[]{"704","704a","705","705a"},new[]{"706","706a","707","707a","707b"}})Eq(family.Length,family.Select(Geometry).Distinct().Count());
        });
        test("opposed short dimension captions stay apart and single girder bearings omit the opposite web",()=>
        {
            foreach(var condition in SmartSections.Conditions.Where(c=>c.Paired))foreach(var label in new[]{"EXT.","SH"})
            {var pair=SectionIllustrations.For(condition.Code).Captions.Where(c=>c.Text==label).OrderBy(c=>c.X).ToArray();if(pair.Length==2)Eq(true,pair[1].X-pair[0].X>=24);}
            foreach(var code in new[]{"603","603a","603b"}){var web=SectionIllustrations.For(code).Strokes.Single(s=>s.Role=="girder web");Eq(2,web.Points.Length);Eq(true,web.Points.All(p=>p.X>=94));}
            Eq(3,SectionIllustrations.For("602").Strokes.Single(s=>s.Role=="girder web").Points.Length);
        });
    }
    internal static void WriteSamples(string folder)
    {
        Directory.CreateDirectory(folder);foreach(var c in SmartSections.Conditions)File.WriteAllText(Path.Combine(folder,c.Code+".svg"),SectionIllustrations.Svg(c.Code));
        File.WriteAllText(Path.Combine(folder,"index.html"),"<!doctype html><meta charset=\"utf-8\"><title>Recorded section gallery</title><style>body{font:14px Arial;background:#eee}main{display:grid;grid-template-columns:repeat(4,264px);gap:10px}figure{margin:0}img{width:264px;height:166px;border:1px solid #888}figcaption{padding:4px}</style><h1>Recorded section gallery — visual review</h1><p>Unitless selection illustrations. No fabrication dimensions or structural approval are implied.</p><main>"+string.Join("",SmartSections.Conditions.Select(c=>$"<figure><img src=\"{c.Code}.svg\" alt=\"Section {c.Code}\"><figcaption>{System.Net.WebUtility.HtmlEncode(c.Description)}</figcaption></figure>"))+"</main>");
    }
    private static bool Has(string code,string role)=>SectionIllustrations.For(code).Strokes.Any(s=>s.Role==role);
    private static string Geometry(string code)=>string.Join("|",SectionIllustrations.For(code).Strokes.Select(s=>$"{s.Ink}:{string.Join(';',s.Points)}"))+"|"+string.Join('|',SectionIllustrations.For(code).Captions.Where(t=>!t.Text.StartsWith("Section ")).Select(t=>$"{t.Text}:{t.X}:{t.Y}"));
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}");}
}
