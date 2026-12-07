using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class RevisionCloudDialog:OperationDialog
{
    public RevisionCloudDialog(ProjectWorkspace w,DrawingAnnotation? item,Action changed):base("Revision cloud preferences",430,380)
    {
        var source=w.Project;var settings=source.Settings.CloudPreferences??RevisionCloudDefaults.Default;
        var span=TextField("Segment length",(item?.CloudArcSpan??settings.SegmentLength).ToArchitecturalExact());var layer=Choice("Layer",source.Settings.Layers.Select(l=>(object)l.Name).ToArray());layer.SelectedItem=item?.CloudLayer??settings.Layer;
        var label=item is null?null:TextField("Optional revision text",item.Text);Message(item is null?"These preferences apply to newly drawn clouds.":"Drag the cloud's vertex grips to change its outline, or its center grip to move it.");
        Accept.Click+=(_,_)=>Commit(()=>{if(!w.IsCurrent(source))throw new ArgumentException("The project changed; reopen cloud properties.");var defaults=new RevisionCloudDefaults(Length.Parse(span.Text),(string)layer.SelectedItem);defaults.Validate(source.Settings);if(item is null)w.ReplaceSettings(source.Settings with {CloudPreferences=defaults});else w.ReplaceAnnotation(item with {CloudArcSpan=defaults.SegmentLength,CloudLayer=defaults.Layer,Text=label!.Text});changed();});
    }
}
