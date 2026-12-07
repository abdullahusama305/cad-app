namespace JoistDetailer.Core;

// Screen coordinates only. Project geometry continues to use exact Length/PlanPoint values.
public readonly record struct ViewportPoint(double X,double Y);
public readonly record struct ViewportSegment(ViewportPoint Start,ViewportPoint End);
public readonly record struct ViewportBounds(double Left,double Top,double Right,double Bottom)
{
    public bool Contains(ViewportPoint p)=>p.X>=Left&&p.X<=Right&&p.Y>=Top&&p.Y<=Bottom;
}
public readonly record struct ViewportCamera(double CenterX,double CenterY,double Scale)
{
    public ViewportPoint World(ViewportPoint screen,double width,double height)=>new(CenterX+(screen.X-width/2)/Scale,CenterY-(screen.Y-height/2)/Scale);
    public ViewportPoint Screen(ViewportPoint world,double width,double height)=>new(width/2+(world.X-CenterX)*Scale,height/2-(world.Y-CenterY)*Scale);
    public ViewportCamera Pan(double dx,double dy)=>this with {CenterX=CenterX-dx/Scale,CenterY=CenterY+dy/Scale};
    public ViewportCamera Zoom(ViewportPoint at,double width,double height,int wheelDelta)
    {
        if(wheelDelta==0)return this;
        var point=World(at,width,height);
        // One traditional wheel notch is 120; high resolution wheels contribute partial steps.
        var next=Math.Clamp(Scale*Math.Pow(1.15,Math.Clamp(wheelDelta/120d,-100,100)),.002,200);
        return new(point.X-(at.X-width/2)/next,point.Y+(at.Y-height/2)/next,next);
    }
}
public sealed record ViewportHitTarget(Guid Id,int Kind,IReadOnlyList<ViewportSegment> Segments,ViewportBounds? Label=null);
public readonly record struct ViewportHit(Guid Id,int Kind,double Distance);

/// <summary>A transient screen-space broad phase. Exact segment distances decide the result.</summary>
public sealed class ViewportHitIndex
{
    private const double Cell=64;
    private readonly Dictionary<(int X,int Y),HashSet<int>> cells=[];
    private readonly List<int> broad=[];
    private readonly ViewportHitTarget[] targets;
    public int Count=>targets.Length;
    public ViewportHitIndex(IEnumerable<ViewportHitTarget> source)
    {
        targets=source.ToArray();
        for(var i=0;i<targets.Length;i++)
        {
            var target=targets[i];
            foreach(var line in target.Segments)Add(i,new(Math.Min(line.Start.X,line.End.X),Math.Min(line.Start.Y,line.End.Y),Math.Max(line.Start.X,line.End.X),Math.Max(line.Start.Y,line.End.Y)));
            if(target.Label is {} box)Add(i,box);
        }
    }
    private static int Bucket(double n)=>(int)Math.Clamp(Math.Floor(n/Cell),int.MinValue+1d,int.MaxValue-1d);
    private void Add(int i,ViewportBounds box)
    {
        var left=Bucket(box.Left);var right=Bucket(box.Right);var top=Bucket(box.Top);var bottom=Bucket(box.Bottom);
        // Very long or far-off-screen members must not allocate an unbounded rectangle of cells.
        if(((double)right-left+1)*((double)bottom-top+1)>4096){if(!broad.Contains(i))broad.Add(i);return;}
        for(var x=left;x<=right;x++)for(var y=top;y<=bottom;y++)
        {if(!cells.TryGetValue((x,y),out var ids))cells[(x,y)]=ids=[];ids.Add(i);}
    }
    public IReadOnlyList<ViewportHit> Query(ViewportPoint at,double tolerance=10)
    {
        if(!double.IsFinite(at.X)||!double.IsFinite(at.Y)||!double.IsFinite(tolerance)||tolerance<0||tolerance>256)throw new ArgumentOutOfRangeException(nameof(tolerance));
        var candidates=new HashSet<int>(broad);
        for(var x=Bucket(at.X-tolerance);x<=Bucket(at.X+tolerance);x++)for(var y=Bucket(at.Y-tolerance);y<=Bucket(at.Y+tolerance);y++)
            if(cells.TryGetValue((x,y),out var ids))candidates.UnionWith(ids);
        return candidates.Select(i=>targets[i]).Select(t=>new ViewportHit(t.Id,t.Kind,Distance(t,at))).Where(h=>h.Distance<=tolerance)
            .OrderBy(h=>h.Distance).ThenBy(h=>h.Id).ToArray();
    }
    public static double Distance(ViewportHitTarget target,ViewportPoint at)=>target.Label is {} box&&box.Contains(at)?0:target.Segments.Select(s=>Distance(s,at)).DefaultIfEmpty(double.PositiveInfinity).Min();
    public static double Distance(ViewportSegment segment,ViewportPoint at)
    {
        var dx=segment.End.X-segment.Start.X;var dy=segment.End.Y-segment.Start.Y;var squared=dx*dx+dy*dy;
        var t=squared==0?0:Math.Clamp(((at.X-segment.Start.X)*dx+(at.Y-segment.Start.Y)*dy)/squared,0,1);
        return Math.Sqrt(Math.Pow(at.X-segment.Start.X-t*dx,2)+Math.Pow(at.Y-segment.Start.Y-t*dy,2));
    }
    public static ViewportHit? Cycle(IReadOnlyList<ViewportHit> hits,Guid? current,bool reverse=false)
    {
        if(hits.Count==0)return null;
        var index=-1;for(var i=0;i<hits.Count;i++)if(hits[i].Id==current){index=i;break;}
        return hits[index<0?(reverse?hits.Count-1:0):(index+(reverse?hits.Count-1:1))%hits.Count];
    }
}
