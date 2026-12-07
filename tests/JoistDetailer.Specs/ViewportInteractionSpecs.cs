using System.Diagnostics;
using System.Text.Json;
using JoistDetailer.Core;

internal static class ViewportInteractionSpecs
{
    private static Guid Id(int i)=>new(i,0,0,new byte[8]);
    private static ViewportHitTarget Target(int id,int kind,double x,double y,double endX,double endY,ViewportBounds? label=null)=>new(Id(id),kind,[new(new(x,y),new(endX,endY))],label);
    internal static void Run(Action<string,Action> test)
    {
        test("viewport wheel zoom preserves the world point under the cursor",()=>{
            var camera=new ViewportCamera(-735.125,508.5,.875);var cursor=new ViewportPoint(1327.5,53.25);var before=camera.World(cursor,1600,900);
            foreach(var delta in new[]{-1200,-120,-15,0,15,120,1200}){var next=camera.Zoom(cursor,1600,900,delta);Near(before.X,next.World(cursor,1600,900).X);Near(before.Y,next.World(cursor,1600,900).Y);}
        });
        test("high resolution wheel steps accumulate rather than jumping a notch each event",()=>{
            var original=new ViewportCamera(70,-25,2);var cursor=new ViewportPoint(403,298);var small=original;for(var i=0;i<8;i++)small=small.Zoom(cursor,800,600,15);
            var notch=original.Zoom(cursor,800,600,120);Near(notch.Scale,small.Scale);Near(notch.CenterX,small.CenterX);Near(notch.CenterY,small.CenterY);
            var back=notch.Zoom(cursor,800,600,-120);Near(original.Scale,back.Scale);Near(original.CenterX,back.CenterX);Near(original.CenterY,back.CenterY);Eq(original,original.Zoom(cursor,800,600,0));
        });
        test("viewport zoom clamps retain cursor anchor and pan maps exactly to pointer delta",()=>{
            var camera=new ViewportCamera(500,900,199);var cursor=new ViewportPoint(33,42);var world=camera.World(cursor,800,600);var maximum=camera.Zoom(cursor,800,600,1200);Eq(200d,maximum.Scale);Near(world.X,maximum.World(cursor,800,600).X);
            var minimum=(camera with {Scale=.002}).Zoom(cursor,800,600,-1200);Eq(.002,minimum.Scale);
            var before=camera.Screen(new(100,200),800,600);var after=camera.Pan(17.25,-32.5).Screen(new(100,200),800,600);Near(before.X+17.25,after.X);Near(before.Y-32.5,after.Y);
        });
        test("nearby member selection ranks supports and joists together at ten DIP tolerance",()=>{
            var index=new ViewportHitIndex([Target(1,2,0,0,100,0),Target(2,1,0,8,100,8)]);
            var hits=index.Query(new(50,7));Eq(Id(2),hits[0].Id);Eq(Id(1),hits[1].Id);Eq(2,hits.Count);Eq(1,index.Query(new(50,-9)).Count);Eq(0,index.Query(new(50,-10.01)).Count);
        });
        test("nearby selection includes endpoints labels column centers and curved segments",()=>{
            var curve=new ViewportHitTarget(Id(3),1,[new(new(0,100),new(50,130)),new(new(50,130),new(100,100))]);
            var index=new ViewportHitIndex([Target(1,2,0,0,100,0,new(40,40,90,60)),Target(2,1,200,200,200,200),curve]);
            Eq(Id(1),index.Query(new(90,55))[0].Id);Eq(Id(1),index.Query(new(106,0))[0].Id);Eq(Id(2),index.Query(new(206,204))[0].Id);Eq(Id(3),index.Query(new(50,133))[0].Id);Eq(0,index.Query(new(50,100),5).Count);
        });
        test("nearby selection cycles deterministically both ways without losing stable IDs",()=>{
            var a=Target(1,2,0,0,100,0);var b=Target(2,1,0,0,100,0);var index=new ViewportHitIndex([b,a]);var hits=index.Query(new(30,0));Eq(Id(1),hits[0].Id);
            Eq(Id(2),ViewportHitIndex.Cycle(hits,Id(1))!.Value.Id);Eq(Id(1),ViewportHitIndex.Cycle(hits,Id(2))!.Value.Id);Eq(Id(2),ViewportHitIndex.Cycle(hits,Id(1),true)!.Value.Id);Eq(Id(1),ViewportHitIndex.Cycle(hits,null)!.Value.Id);Eq(null,ViewportHitIndex.Cycle([],Id(1)));
        });
        test("spatial hit index matches brute force for 600 members at every tested cursor position",()=>{
            var targets=Targets();var index=new ViewportHitIndex(targets);var random=new Random(42);
            for(var i=0;i<1200;i++){var at=new ViewportPoint(random.NextDouble()*2200-100,random.NextDouble()*1500-100);var expected=targets.Select(t=>new ViewportHit(t.Id,t.Kind,ViewportHitIndex.Distance(t,at))).Where(h=>h.Distance<=10).OrderBy(h=>h.Distance).ThenBy(h=>h.Id).Select(h=>h.Id);var actual=index.Query(at).Select(h=>h.Id);if(!actual.SequenceEqual(expected))throw new Exception("Indexed picking differs from brute force.");}
        });
        test("spatial index bounds storage for very long offscreen members without dropping hits",()=>{
            var index=new ViewportHitIndex([Target(1,1,-1e12,-1e12,1e12,1e12),Target(2,2,30,30,30,30)]);Eq(2,index.Query(new(30,30)).Count);Eq(Id(1),index.Query(new(-900000,-900000))[0].Id);
        });
    }
    private static ViewportHitTarget[] Targets()=>Enumerable.Range(0,600).Select(i=>
    {var column=i%30;var row=i/30;var x=column*64d;var y=row*64d;return Target(i+1,i%5==0?1:2,x,y,x+50,y+(i%7==0?40:0),new(x+18,y-10,x+38,y));}).ToArray();
    internal static void WritePerformanceReport(string directory)
    {
        Directory.CreateDirectory(directory);var targets=Targets();var random=new Random(42);var points=Enumerable.Range(0,10000).Select(_=>new ViewportPoint(random.NextDouble()*2100,random.NextDouble()*1400)).ToArray();
        var clock=Stopwatch.StartNew();var index=new ViewportHitIndex(targets);var build=clock.Elapsed.TotalMilliseconds;foreach(var point in points.Take(100))_=index.Query(point);
        clock.Restart();long indexedHits=0;foreach(var point in points)indexedHits+=index.Query(point).Count;var indexed=clock.Elapsed.TotalMilliseconds;
        clock.Restart();long linearHits=0;foreach(var point in points)linearHits+=targets.Count(t=>ViewportHitIndex.Distance(t,point)<=10);var linear=clock.Elapsed.TotalMilliseconds;
        if(indexedHits!=linearHits)throw new Exception("Performance fixture pick totals differ.");
        File.WriteAllText(Path.Combine(directory,"viewport-hit-performance.json"),JsonSerializer.Serialize(new{scope="Pure screen-space selection; not WPF frame rate or Windows interaction acceptance",members=targets.Length,queries=points.Length,indexBuildMs=build,indexedQueryMs=indexed,linearQueryMs=linear,indexedHits,linearHits,environment=System.Runtime.InteropServices.RuntimeInformation.OSDescription},new JsonSerializerOptions{WriteIndented=true}));
    }
    private static void Eq<T>(T expected,T actual){if(!EqualityComparer<T>.Default.Equals(expected,actual))throw new Exception($"Expected {expected}; got {actual}.");}
    private static void Near(double a,double b){if(Math.Abs(a-b)>1e-8)throw new Exception($"Expected {a}; got {b}.");}
}
