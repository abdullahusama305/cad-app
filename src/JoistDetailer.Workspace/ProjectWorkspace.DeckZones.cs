using System.Collections.Immutable;
using JoistDetailer.Core;
namespace JoistDetailer.Workspace;

/// <summary>Rebuilds only rows owned by an edited/copied zone. Manual rows and unrelated zones remain unchanged.</summary>
public static class DeckZoneWorkflows
{
    public static ProjectSnapshot Regenerate(ProjectSnapshot before,ProjectSnapshot candidate,IEnumerable<Guid> zoneIds)
    {
        var ids=zoneIds.ToHashSet();if(ids.Count==0)return candidate;
        var oldRows=(before.DeckSchedule?.Pages??[]).SelectMany(p=>p.Bundles).Where(b=>b.SourceZoneId is {} id&&ids.Contains(id)).ToArray();
        var schedule=candidate.DeckSchedule??new([]);var pages=schedule.Pages.Select(p=>p with {Bundles=p.Bundles.Where(b=>b.SourceZoneId is not {} id||!ids.Contains(id)).ToImmutableArray()}).ToList();
        foreach(var zone in candidate.Annotations.Where(a=>ids.Contains(a.Id)&&a.Kind==AnnotationKind.DeckZone))
        {
            var d=zone.DeckZone!;var pref=d.Preferences;var layout=DeckZones.Layout(d);
            foreach(var group in layout.Sheets.GroupBy(s=>(s.BundleNumber,s.CutLength)).OrderBy(g=>g.Key.BundleNumber,StringComparer.OrdinalIgnoreCase).ThenBy(g=>g.Key.CutLength.Inches))
            {
                var values=DeckZoneInteractions.Properties(d,group.Key.BundleNumber);
                var page=pages.FirstOrDefault(p=>!p.IsExtra&&Same(p.Supplier,values.Supplier)&&Same(p.Product,values.Product)&&Same(p.Division,values.Division));
                if(page is not null&&(!page.Bundles.IsEmpty||!page.Accessories.IsEmpty)&&(page.Width!=d.SheetWidth||page.WeightPsf!=d.WeightPsf||page.Ventilation!=pref.Ventilation||page.DomesticMaterial!=pref.DomesticMaterial||page.UnderwritersLaboratories!=pref.UnderwritersLaboratories||page.FactoryMutual!=pref.FactoryMutual))throw new ArgumentException("The destination supplier/product/division page has different width, weight or certification/ventilation entries. Reconcile these entered values or use a separate division.");
                page??=new(Guid.NewGuid(),values.Supplier,values.Product,values.Division,d.SheetWidth,[],[]){WeightPsf=d.WeightPsf,Ventilation=pref.Ventilation,DomesticMaterial=pref.DomesticMaterial,UnderwritersLaboratories=pref.UnderwritersLaboratories,FactoryMutual=pref.FactoryMutual};
                var original=page;page=page with {Width=d.SheetWidth,WeightPsf=d.WeightPsf,Ventilation=pref.Ventilation,DomesticMaterial=pref.DomesticMaterial,UnderwritersLaboratories=pref.UnderwritersLaboratories,FactoryMutual=pref.FactoryMutual};var marks=page.Bundles.Select(b=>b.Mark).ToHashSet(StringComparer.OrdinalIgnoreCase);var rows=page.Bundles.ToBuilder();
                var previous=oldRows.FirstOrDefault(b=>b.SourceZoneId==zone.Id&&Same(b.BundleNumber,group.Key.BundleNumber)&&b.Length==group.Key.CutLength);var mark=previous?.Mark;
                if(mark is null||!marks.Add(mark)){var index=1;do{mark=d.MarkPrefix+index++;}while(!marks.Add(mark));}
                rows.Add(new(previous?.Id??Guid.NewGuid(),group.Key.BundleNumber,mark,group.Count(),group.Key.CutLength){SourceZoneId=zone.Id});
                page=page with {Bundles=rows.ToImmutable()};var pageIndex=pages.IndexOf(original);if(pageIndex<0)pages.Add(page);else pages[pageIndex]=page;
            }
        }
        pages=pages.Where(p=>!p.Bundles.IsEmpty||!p.Accessories.IsEmpty).ToList();
        var result=candidate with {DeckSchedule=pages.Count==0?null:schedule with {Pages=pages.ToImmutableArray()}};
        var remaining=pages.SelectMany(p=>p.Bundles).Select(b=>b.Id).ToHashSet();
        result=result with {Annotations=result.Annotations.Select(a=>a.DeckLabel?.BundleId is {} id&&!remaining.Contains(id)&&DeckSchedules.FindBundle(before,id) is not null?a with {DeckLabel=DeckLabels.Resolve(before,a.DeckLabel) with {BundleId=null}}:a).ToImmutableArray()};
        return result;
    }
    public static ProjectSnapshot PruneDeletedZones(ProjectSnapshot before,ProjectSnapshot candidate)
    {
        var removed=before.Annotations.Where(a=>a.Kind==AnnotationKind.DeckZone&&!candidate.Annotations.Any(b=>b.Id==a.Id)).Select(a=>a.Id).ToHashSet();
        candidate=candidate with {Annotations=candidate.Annotations.Where(a=>a.EdgeOfDeck?.ZoneEdge is not {} edge||!removed.Contains(edge.ZoneId)).ToImmutableArray()};
        return Regenerate(before,candidate,removed);
    }
    public static ProjectSnapshot RemapCopiedLabels(ProjectSnapshot before,ProjectSnapshot candidate,IReadOnlyDictionary<Guid,Guid> ids)
    {
        var copies=before.Annotations.Where(a=>a.DeckLabel?.BundleId is not null&&ids.ContainsKey(a.Id)).ToDictionary(a=>ids[a.Id]);
        return candidate with {Annotations=candidate.Annotations.Select(a=>copies.TryGetValue(a.Id,out var old)&&DeckSchedules.FindBundle(before,old.DeckLabel!.BundleId!.Value) is {} prior&&prior.Bundle.SourceZoneId is {} owner&&ids.TryGetValue(owner,out var copiedOwner)?a with {DeckLabel=a.DeckLabel! with {BundleId=(candidate.DeckSchedule?.Pages??[]).SelectMany(p=>p.Bundles).Single(b=>b.SourceZoneId==copiedOwner&&b.BundleNumber==prior.Bundle.BundleNumber&&b.Length==prior.Bundle.Length).Id}}:a).ToImmutableArray()};
    }
    public static DeckSchedule? CaptureSchedule(ProjectSnapshot p,ISet<Guid> ids)
    {
        var pages=(p.DeckSchedule?.Pages??[]).Select(page=>page with {Bundles=page.Bundles.Where(b=>b.SourceZoneId is {} id&&ids.Contains(id)).ToImmutableArray(),Accessories=[]}).Where(page=>!page.Bundles.IsEmpty).ToImmutableArray();
        return pages.IsEmpty?null:new(pages);
    }
    private static bool Same(string a,string b)=>string.Equals(a.Trim(),b.Trim(),StringComparison.OrdinalIgnoreCase);
}
public sealed partial class ProjectWorkspace
{
    public DetailingPreview PreviewDeckZone(ProjectSnapshot source,DrawingAnnotation item)
    {
        if(!IsCurrent(source))throw new InvalidOperationException("The drawing changed. Reopen the deck zone.");
        if(item.Kind!=AnnotationKind.DeckZone||item.DeckZone is null)throw new ArgumentException("Choose a deck zone with entered sheet geometry.");
        var layout=DeckZones.Layout(item.DeckZone);item=item with {Start=layout.Outline[0],End=layout.Outline[1]};
        var old=Project.Annotations.FirstOrDefault(a=>a.Id==item.Id);if(old is not null&&old.Kind!=AnnotationKind.DeckZone)throw new ArgumentException("The selected item is not a deck zone.");
        var next=Project with {Annotations=old is null?Project.Annotations.Add(item):Project.Annotations.Replace(old,item)};
        if(old?.DeckZone is {} prior&&prior.Boundary.Length!=item.DeckZone.Boundary.Length)
            next=RemapDeckEdgeNodes(next,old,item);
        next=DeckZoneWorkflows.Regenerate(Project,next,[item.Id]);next.Validate();
        return new(Project,next,$"Deck takeoff: {layout.Sheets.Length} sheets, {layout.ProjectedAreaSquareFeet:0.###} square feet of projected zone area. Full-width strips cover the convex perimeter; cut lengths round upward and entered end laps overlap internal joints. Only this zone's schedule rows are regenerated. This is geometric takeoff, not deck capacity design. Removed bundle links become recorded independent labels. One Undo restores the zone and schedule.",old is null?[item.Id]:[]);
    }
    public DetailingPreview PreviewDeleteDeckZone(Guid id)
    {
        _=Project.Annotations.Single(a=>a.Id==id&&a.Kind==AnnotationKind.DeckZone);
        var preview=PreviewDeleteDrawingSelection([id],true);
        return preview with {Description="Delete this deck zone, its linked edge dimensions and only its generated schedule rows. Linked bundle labels retain their last displayed values as independent labels. One Undo restores all values."};
    }
    public void SetDeckCreationPreferences(DeckCreationPreferences preferences){preferences.Validate();session.ApplyEdit(Project with {DeckCreationPreferences=preferences});}

    public DetailingPreview PreviewDeckEdgeOffset(ProjectSnapshot source,Guid zoneId,int edgeIndex,Length offset,Length step,bool createEdgeDimension,decimal stationFraction)
    {
        var zone=source.Annotations.SingleOrDefault(a=>a.Id==zoneId&&a.DeckZone is not null)??throw new ArgumentException("Choose a deck zone.");var data=zone.DeckZone!;
        if(edgeIndex<0||edgeIndex>=data.Boundary.Length)throw new ArgumentException("Choose a deck zone perimeter edge.");
        var offsets=data.EdgeOffsets.IsEmpty?Enumerable.Repeat(data.Preferences.ZoneOffset,data.Boundary.Length).ToImmutableArray():data.EdgeOffsets;
        var preview=PreviewDeckZone(source,zone with {DeckZone=data with {EdgeOffsets=offsets.SetItem(edgeIndex,offset),Preferences=data.Preferences with {OffsetStep=step}}});
        if(!createEdgeDimension)return preview;
        var dimension=DeckDrafting.CreateZoneEdge(preview.Result,zoneId,edgeIndex,stationFraction);var next=preview.Result with {Annotations=preview.Result.Annotations.Add(dimension)};next.Validate();
        return new(source,next,preview.Description+" Create a linked Edge of Deck dimension at the selected perimeter station in the same Undo step.",preview.NewIds.Add(dimension.Id));
    }

    private static ProjectSnapshot RemapDeckEdgeNodes(ProjectSnapshot candidate,DrawingAnnotation prior,DrawingAnnotation changed)
    {
        var old=prior.DeckZone!;var next=changed.DeckZone!;
        return candidate with {Annotations=candidate.Annotations.Select(a=>
        {
            if(a.EdgeOfDeck?.ZoneEdge is not {} link||link.ZoneId!=prior.Id)return a;
            var first=old.Boundary[link.EdgeIndex];var last=old.Boundary[(link.EdgeIndex+1)%old.Boundary.Length];var f=a.EdgeOfDeck.StationFraction;var(oldX,oldY)=DimensionGeometry.Unit(first,last);
            var point=GridGeometry.Round(new(new(first.X.Inches+(last.X.Inches-first.X.Inches)*f),new(first.Y.Inches+(last.Y.Inches-first.Y.Inches)*f)));
            for(var i=0;i<next.Boundary.Length;i++)
            {
                var start=next.Boundary[i];var end=next.Boundary[(i+1)%next.Boundary.Length];var(x,y)=DimensionGeometry.Unit(start,end);var dx=(point.X-start.X).Inches;var dy=(point.Y-start.Y).Inches;var length=JoistGeometry.Distance(start,end).Inches;var station=dx*x+dy*y;
                if(decimal.Abs(oldX*y-oldY*x)<=.000001m&&oldX*x+oldY*y>0&&decimal.Abs(dx*y-dy*x)<=.000001m&&station>=-.000001m&&station<=length+.000001m)
                    return a with {EdgeOfDeck=a.EdgeOfDeck with {ZoneEdge=link with {EdgeIndex=i},StationFraction=decimal.Clamp(station/length,0,1)}};
            }
            throw new ArgumentException("This perimeter edit would remove an Edge of Deck dimension's reference edge. Remove that dimension first.");
        }).ToImmutableArray()};
    }
}
