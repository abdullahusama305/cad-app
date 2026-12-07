using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class AngularOffsetDialog:OperationDialog
{
    public AngularOffsetDialog(ProjectWorkspace w,Guid id,Action changed):base("Item Offset — angular copies",400,600)
    {
        MinWidth=350;Width=400;var source=w.Project;var member=AngularOffsets.Source(source,id);
        Message("Reference: "+member.Name);var copies=new CheckBox {Content="Create copies (leave source in place)",IsChecked=true,Margin=new(0,5,0,5)};Fields.Children.Add(copies);var count=TextField("Number of item(s):","1");var angle=TextField("Angle between items (degrees):","15");
        Fields.Children.Add(new CheckBox {Content="Keep Length",IsChecked=true,IsEnabled=false,ToolTip="Rigid rotation retains each copied length; stretching is not inferred from the recording."});
        Heading("Point on the arc — rotation pivot");var x=TextField("Global X:",member.Start.X.ToArchitecturalExact());var y=TextField("Global Y:",member.Start.Y.ToArchitecturalExact());
        Message("Rebuild policy: each copy rotates rigidly by one more signed angle about this pivot. Positive angles turn counterclockwise. Uncheck Create copies to rotate the selected item once. Connected beams use assembly tools; no supports or connections are inferred.");
        var preview=Message("");
        AngularOffsetRequest Read()=>new(id,int.Parse(count.Text,CultureInfo.InvariantCulture),decimal.Parse(angle.Text,CultureInfo.InvariantCulture),new(Length.Parse(x.Text),Length.Parse(y.Text)),copies.IsChecked==true);
        void Update()
        {
            try{var request=Read();var lines=AngularOffsets.Copies(source,request);var first=lines[0];var last=lines[^1];preview.Text=$"Total angle: {request.Count*request.AngleDegrees}°\nFirst result start: {first.Start.X.ToArchitecturalExact()}, {first.Start.Y.ToArchitecturalExact()}\nLast result end: {last.End.X.ToArchitecturalExact()}, {last.End.Y.ToArchitecturalExact()}";Error.Text="";}
            catch(Exception ex)when(MainWindow.IsUserError(ex)){preview.Text="";Error.Text=ex.Message;}
        }
        copies.Checked+=(_,_)=>{count.IsEnabled=true;Update();};copies.Unchecked+=(_,_)=>{count.Text="1";count.IsEnabled=false;Update();};
        foreach(var box in new[]{count,angle,x,y})box.TextChanged+=(_,_)=>Update();Update();
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{w.ApplyDetailing(w.PreviewAngularOffset(source,Read()));changed();});
    }
}
public partial class MainWindow
{
    private void AngularOffsetSelectedItem(object? sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var id=GridPreview.SelectedAnnotationId??(GridPreview.SelectedObjectIds.Count==1?GridPreview.SelectedObjectIds.Single():(Guid?)null);
        if(id is null)throw new ArgumentException("Select one independent beam, drawing line or reference dot for angular offset.");
        SelectViewportTool(sender??this,e);new AngularOffsetDialog(workspace,id.Value,()=>Refresh("Angular operation applied. Undo restores the complete operation.")){Owner=this}.ShowDialog();
    });
}
