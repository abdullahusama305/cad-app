using System.Collections.Immutable;
namespace JoistDetailer.Core;

public static class MemberDimensionChain
{
    public static IEnumerable<(Guid Id,PlanPoint Start,PlanPoint End)> Members(ProjectSnapshot p,string plan) =>
        p.Supports.Where(s=>s.PlanId==plan && s.Kind!=SupportKind.Column && DrawingLayers.Visible(p,DrawingLayers.For(s))).Select(s=>(s.Id,s.Start,s.End))
        .Concat(p.Joists.Where(j=>j.PlanId==plan && j.Placement is not null && DrawingLayers.Visible(p,"JOISTS")).Select(j=>{var e=PlacementOperations.Resolve(j.Placement!,p.Supports,plan);return(j.Id,e.Start,e.End);}));
    public static DrawingAnnotation Create(ProjectSnapshot p,string plan,Guid firstId,Guid lastId,PlanPoint line,bool group=false,bool pieceMarks=false,bool groupEqualSpacing=false)
    {
        var members=Members(p,plan).ToArray();var first=members.Single(m=>m.Id==firstId);var last=members.Single(m=>m.Id==lastId);
        if(firstId==lastId)throw new ArgumentException("Choose two different parallel members.");
        var (ux,uy)=DimensionGeometry.Unit(first.Start,first.End);var nx=uy;var ny=-ux;
        decimal Station(PlanPoint pt)=>JoistGeometry.Round(pt.X.Inches*nx+pt.Y.Inches*ny);
        decimal Along(PlanPoint pt)=>pt.X.Inches*ux+pt.Y.Inches*uy;
        bool Parallel(PlanPoint a,PlanPoint b){var (x,y)=DimensionGeometry.Unit(a,b);return decimal.Abs(ux*y-uy*x)<.00000001m;}
        if(!Parallel(last.Start,last.End))throw new ArgumentException("The first and last members must be parallel.");
        var low=decimal.Min(Station(first.Start),Station(last.Start));var high=decimal.Max(Station(first.Start),Station(last.Start));var along=Along(line);
        var ids=members.Where(m=>Parallel(m.Start,m.End) && Station(m.Start)>=low && Station(m.Start)<=high &&
            (m.Id==firstId || m.Id==lastId || along>=decimal.Min(Along(m.Start),Along(m.End))-.000001m && along<=decimal.Max(Along(m.Start),Along(m.End))+.000001m))
            .OrderBy(m=>Station(m.Start)).Select(m=>m.Id).ToImmutableArray();
        var item=new DrawingAnnotation(Guid.NewGuid(),plan,group?AnnotationKind.GroupMark:AnnotationKind.MemberDimensions,line,default,"","",1,null,ids) {GroupEqualSpacing=!group && groupEqualSpacing,UseDesignationBars=group,UsePieceMarkBars=group && pieceMarks,TextStyle=group?new(){Bold=pieceMarks}:null};
        (p with {Annotations=p.Annotations.Add(item)}).Validate();return item;
    }
}
