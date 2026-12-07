using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace JoistDetailer.Core;
public enum DrawingCategory {All,Columns,Beams,ConcreteWalls,Joists,Girders,Bridging,Axes,Dimensions,Construction,Text,Details}
public sealed record DrawingSelectionQuery
{
    public string Plan {get;init;}="";
    public DrawingCategory Category {get;init;}
    public Guid? ReferenceSystem {get;init;}
    public Length? Level {get;init;}
    public string Division {get;init;}="";
    public string SystemMark {get;init;}="";
    public string Section {get;init;}="";
    public string ErectionMark {get;init;}="";
    public string Designation {get;init;}="";
    public string DesignMark {get;init;}="";
    public string LeftSection {get;init;}="";
    public string RightSection {get;init;}="";
    public string Note {get;init;}="";
    public string BridgingType {get;init;}="";
    public string Material {get;init;}="";
    public string Paint {get;init;}="";
    public Guid? AttachedTo {get;init;}
    public Length? LevelDifference {get;init;}
    public bool MissingSection {get;init;}
    public bool MissingDesignation {get;init;}
    public bool MissingErectionMark {get;init;}
    public bool MissingDesignMark {get;init;}
    public bool MissingLevelDifference {get;init;}
    public bool MissingSmartSections {get;init;}
    public bool MissingBridgingType {get;init;}
    public bool IncludeHidden {get;init;}
}
public sealed record DrawingSelectionItem(Guid Id,DrawingCategory Category,string Label,string Plan,string Division);
public static class DrawingSelection
{
    public static string CategoryLabel(DrawingCategory c)=>c switch{DrawingCategory.ConcreteWalls=>"Concrete walls",DrawingCategory.Text=>"Text / notes",DrawingCategory.Details=>"Drawing items / details",_=>c.ToString()};
    public static bool Matches(string? value,string pattern)
    {
        if(pattern.Length>256)throw new ArgumentException("Selection patterns support at most 256 characters.");
        return pattern.Length==0 || value is not null && Regex.IsMatch(value,"^"+Regex.Escape(pattern).Replace("\\*",".*").Replace("\\?",".")+"$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
    }
    public static ImmutableArray<DrawingSelectionItem> Find(ProjectSnapshot p,DrawingSelectionQuery q)
    {
        if(!Enum.IsDefined(q.Category))throw new ArgumentException("Choose an existing item category.");
        foreach(var pattern in new[]{q.Division,q.SystemMark,q.Section,q.ErectionMark,q.Designation,q.DesignMark,q.LeftSection,q.RightSection,q.Note,q.BridgingType,q.Material,q.Paint}){ArgumentNullException.ThrowIfNull(pattern);_ = Matches("",pattern);}
        if(q.ReferenceSystem is {} requestedReference && !p.ReferenceSystems.Any(s=>s.Id==requestedReference))throw new ArgumentException("Choose an existing reference system.");
        var result=ImmutableArray.CreateBuilder<DrawingSelectionItem>();
        void Add(Guid id,DrawingCategory category,string label,string plan,string division,string layer,string? systemMark=null,string? section=null,string? erection=null,string? designation=null,string? design=null,string? left=null,string? right=null,IEnumerable<string>? notes=null,IEnumerable<Guid>? attachments=null,IEnumerable<Guid>? references=null,Length? rise=null,string? bridgeType=null,bool joistOrGirder=false,bool support=false,string? material=null,string? paint=null)
        {
            if(q.Plan.Length>0 && plan!=q.Plan || q.Category!=DrawingCategory.All && q.Category!=category || !q.IncludeHidden && (!DrawingLayers.Visible(p,layer)||!DrawingVisibility.Visible(p,id,plan)))return;
            if(q.Level is {} level && DrawingPlans.Find(p,plan)?.Elevation!=level)return;
            var linkedReferences=references?.ToArray()??[];
            if(q.ReferenceSystem is {} rs && !(linkedReferences.Length>0?linkedReferences:[DrawingPlans.Find(p,plan)?.ReferenceSystemId??Guid.Empty]).Contains(rs))return;
            if(!Matches(division,q.Division) || !Matches(systemMark,q.SystemMark) || !Matches(section,q.Section) || !Matches(erection,q.ErectionMark) || !Matches(designation,q.Designation) || !Matches(design,q.DesignMark) || !Matches(left,q.LeftSection) || !Matches(right,q.RightSection) || !Matches(bridgeType,q.BridgingType) || !Matches(material,q.Material) || !Matches(paint,q.Paint))return;
            if(q.Note.Length>0 && !(notes??[]).Any(n=>Matches(n,q.Note)))return;
            if(q.AttachedTo is {} at && !(attachments??[]).Contains(at))return;
            if(q.LevelDifference is {} diff && rise!=diff)return;
            if(q.MissingSection && (!support || !string.IsNullOrEmpty(section)) || q.MissingErectionMark && (category is not (DrawingCategory.Joists or DrawingCategory.Girders) || !string.IsNullOrEmpty(erection)))return;
            if(q.MissingDesignation && (!joistOrGirder || !string.IsNullOrEmpty(designation)) || q.MissingDesignMark && (!joistOrGirder || !string.IsNullOrEmpty(design)))return;
            if(q.MissingSmartSections && (!joistOrGirder || !string.IsNullOrEmpty(left) && !string.IsNullOrEmpty(right)) || q.MissingLevelDifference && (!joistOrGirder || rise is not null))return;
            if(q.MissingBridgingType && (category!=DrawingCategory.Bridging || !string.IsNullOrEmpty(bridgeType)))return;
            result.Add(new(id,category,label,plan,division));
        }
        var axisSystems=p.ReferenceSystems.SelectMany(r=>r.Axes.Select(a=>(a.Id,System:r.Id))).ToDictionary(x=>x.Id,x=>x.System);
        var supportReferences=p.Supports.ToDictionary(s=>s.Id,s=>new[]{s.StartGrid?.ReferenceSystemId,s.EndGrid?.ReferenceSystemId,
            s.Intersection is {} a && axisSystems.TryGetValue(a.FirstId,out var first)?first:(Guid?)null,
            s.Intersection is {} b && axisSystems.TryGetValue(b.SecondId,out var second)?second:(Guid?)null}.OfType<Guid>().Distinct().ToArray());
        IEnumerable<Guid> Refs(SupportElement s)=>supportReferences[s.Id];
        foreach(var s in p.Supports)
        {
            var category=s.Kind switch {SupportKind.Column=>DrawingCategory.Columns,SupportKind.Beam=>DrawingCategory.Beams,SupportKind.ConcreteWall=>DrawingCategory.ConcreteWalls,_=>DrawingCategory.Girders};
            Add(s.Id,category,s.Name,s.PlanId,s.DivisionId,DrawingLayers.For(s),s.Name,s.Section,s.GirderMark?.PieceMark,s.Kind==SupportKind.JoistGirder?s.Section:null,s.DesignMark,
                s.GirderDetail?.LeftSection?.Reference.Name,s.GirderDetail?.RightSection?.Reference.Name,s.GirderDetail?.Notes.Select(n=>n.Code),new[]{s.StartColumn?.ColumnId,s.EndColumn?.ColumnId}.OfType<Guid>(),Refs(s),joistOrGirder:s.Kind==SupportKind.JoistGirder,support:true);
        }
        foreach(var j in p.Joists)
        {
            var bearingIds=j.Placement is {} at?new[]{at.Start.SupportId,at.End.SupportId}:[];
            Add(j.Id,DrawingCategory.Joists,j.PieceMark,j.PlanId,j.SequenceId,"JOISTS","P-"+j.Id.ToString("N"),null,j.IsTemporaryMark?null:j.PieceMark,j.Definition.Designation,j.DesignMark,j.Definition.LeftTemplate?.Name,j.Definition.RightTemplate?.Name,j.Definition.Notes.Select(n=>n.Code),bearingIds,bearingIds.SelectMany(id=>supportReferences.TryGetValue(id,out var refs)?refs:[]),j.Definition.SlopeGeometry?.Rise,joistOrGirder:true);
        }
        foreach(var a in p.Annotations)
        {
            var kind=a.IsBridging?DrawingCategory.Bridging:a.IsLinkedDimension?DrawingCategory.Dimensions:a.Kind is AnnotationKind.MemberDimensions or AnnotationKind.SupportDimensions or AnnotationKind.PointDimension?DrawingCategory.Dimensions:a.Kind is AnnotationKind.Note or AnnotationKind.LeaderNote?DrawingCategory.Text:DrawingCategory.Details;
            Add(a.Id,kind,a.Text,a.Plan,a.Division,a.Kind==AnnotationKind.GroupMark?"MEMBER_LABELS":DrawingLayers.All.Contains(a.Layer)?a.Layer:"OTHER",a.Text,erection:a.IsBridging?a.Text:null,attachments:a.Members,bridgeType:a.BridgingStyle?.TypeCode,material:a.IsBridging?a.Material:null,paint:a.BridgingDetail?.Paint);
        }
        foreach(var c in p.ConstructionLines)if(q.IncludeHidden || c.Visible)Add(c.Id,DrawingCategory.Construction,c.Name,c.PlanId,"","CONSTRUCTION",c.Name);
        // A reference system can be shared. Scope its axes to the requested plan when linked there;
        // legacy unassigned systems remain selectable, matching the visible reference picker.
        foreach(var r in p.ReferenceSystems)
        {
            var owners=p.Plans.Where(x=>x.ReferenceSystemId==r.Id).Select(x=>x.Name).ToArray();
            if(q.Plan.Length>0 && owners.Length>0 && !owners.Contains(q.Plan))continue;
            var plan=q.Plan.Length>0?q.Plan:owners.FirstOrDefault()??"";
            foreach(var a in r.Axes)if(q.IncludeHidden || a.State==GridAxisDisplayState.Visible)Add(a.Id,DrawingCategory.Axes,a.Name,plan,"","GRID",a.Name,references:[r.Id]);
            foreach(var d in p.GridDimensions.Where(d=>d.ReferenceSystemId==r.Id))Add(d.Id,DrawingCategory.Dimensions,"Grid dimension",plan,"","DIMENSIONS",references:[r.Id]);
        }
        return result.ToImmutable();
    }
    public static ImmutableHashSet<Guid> Combine(IEnumerable<Guid> existing,IEnumerable<DrawingSelectionItem> found,bool add)=>
        (add?existing:[]).Concat(found.Select(i=>i.Id)).ToImmutableHashSet();
}
