using System.Collections.Immutable;
using System.Windows;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private async Task ReviewDeckInteractions(Func<Window,string,Task> capture,Action<bool,string> check)
    {
        var source=workspace.Project;var before=ProjectStorage.Serialize(source);var zone=source.Annotations.Single(a=>a.DeckZone is not null);var data=zone.DeckZone!;
        var sheets=DeckZones.Layout(data).Sheets;
        PlanPoint Center(DeckZoneSheet sheet)=>new(new(sheet.Corners.Average(p=>p.X.Inches)),new(sheet.Corners.Average(p=>p.Y.Inches)));
        ImmutableArray<string> chosen=[];
        GridPreview.BeginDeckBundleSelection(zone,keys=>chosen=keys);
        GridPreview.ReviewDeckBundlePointer(Center(sheets[0]),true,true,true);
        check(GridPreview.ReviewDeckSheetKeys.SequenceEqual([sheets[0].Key]),"V40 Shift-click selects the actual deck sheet under the pointer");
        GridPreview.ReviewDeckBundlePointer(Center(sheets[0]),true,true,true);
        check(GridPreview.ReviewDeckSheetKeys.IsEmpty,"V40 repeated Shift-click removes the selected sheet");
        GridPreview.ReviewDeckBundlePointer(Center(sheets[0]),true,true,true);
        GridPreview.ReviewDeckBundlePointer(Center(sheets[1]),true,true,true);
        await capture(this,"v40-deck-sheet-selection");
        check(chosen.IsEmpty&&before==ProjectStorage.Serialize(workspace.Project),"V40 deck sheet selection is transient before confirmation");
        check(GridPreview.ReviewCompleteDeckBundle()&&chosen.Length==2&&!GridPreview.ReviewDeckBundlePending,"V40 Enter completes the selected-sheet callback and closes the canvas tool");
        var bundle=new DeckBundleDialog(source,zone,chosen){Owner=this};
        try{bundle.Show();await capture(bundle,"v40-deck-bundle-properties");}finally{bundle.Close();}
        var offset=new DeckEdgeOffsetDialog(new(12),data.Preferences.OffsetStep){Owner=this};
        try{offset.Show();await capture(offset,"v40-zone-offset-and-eod");}finally{offset.Close();}
        GridPreview.BeginDeckBundleSelection(zone,_=>throw new Exception("Cancelled sheet selection must not invoke its callback."));
        var low=new PlanPoint(new(sheets.SelectMany(s=>s.Corners).Min(p=>p.X.Inches)-1),new(sheets.SelectMany(s=>s.Corners).Min(p=>p.Y.Inches)-1));
        var high=new PlanPoint(new(sheets.SelectMany(s=>s.Corners).Max(p=>p.X.Inches)+1),new(sheets.SelectMany(s=>s.Corners).Max(p=>p.Y.Inches)+1));
        GridPreview.ReviewDeckBundlePointer(low,true,false,true);GridPreview.ReviewDeckBundlePointer(high,false,true,true);
        check(GridPreview.ReviewDeckSheetKeys.Length==sheets.Length,"V40 deck marquee selects all intersecting sheet graphics");
        GridPreview.CancelTransientInteraction();check(!GridPreview.ReviewDeckBundlePending,"V40 cancel clears the active deck sheet tool");
        if(!data.BoundarySources.IsEmpty)
        {
            var lines=data.BoundarySources.Select(r=>LinkedDimensions.Resolve(source,zone.Plan,r)).ToArray();
            var expected=DeckZoneInteractions.Perimeter(lines);ImmutableArray<PlanPoint> perimeter=[];ImmutableArray<DrawingLineReference> references=[];
            GridPreview.BeginDeckZoneElements((points,_,_,refs)=>{perimeter=points;references=refs;});
            foreach(var line in lines.Append(lines[0]))GridPreview.ReviewDeckPerimeterPick(new((line.Start.X+line.End.X)*.5m,(line.Start.Y+line.End.Y)*.5m));
            check(GridPreview.TryCompleteDeckDirection(),"V40 selected perimeter elements close into the direction-selection step");
            GridPreview.ReviewDeckPerimeterPick(expected[0]);
            check(perimeter.SequenceEqual(expected)&&references.SequenceEqual(data.BoundarySources),"V40 perimeter element picks preserve the captured intersections and source references");
            GridPreview.CancelTransientInteraction();
        }
        check(before==ProjectStorage.Serialize(workspace.Project),"V40 deck gesture previews and cancelled property dialogs preserve the full project");
    }
}
