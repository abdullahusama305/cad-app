using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public sealed class LinkedDimensionDialog:OperationDialog
{
    public LinkedDimensionDialog(ProjectWorkspace w,DrawingAnnotation a,Action changed):base(a.Kind==AnnotationKind.AngularDimension?"Angle label":"Wall Thickness",450,460)
    {
        var source=w.Project;Message(string.Join(" / ",a.DimensionLineReferences.Select(r=>LinkedDimensions.Resolve(source,a.Plan,r).Name)));
        Message(a.Kind==AnnotationKind.AngularDimension?"The label grip chooses the angle sector and arc radius. The measured angle follows both linked lines.":"The dimension follows the wall's entered thickness. Move its grip along the wall to change the station.");
        var x=TextField("Label / station X:",a.Start.X.ToArchitecturalExact());var y=TextField("Label / station Y:",a.Start.Y.ToArchitecturalExact());var height=TextField("Angle text height:",a.DetailTextHeight.ToArchitecturalExact());height.IsEnabled=a.Kind==AnnotationKind.AngularDimension;
        var value=Message("");DrawingAnnotation Read()=>a with {Start=new(Length.Parse(x.Text),Length.Parse(y.Text)),DetailTextHeight=Length.Parse(height.Text)};
        void Update(){try{var g=Read().Geometry(source);value.Text=string.Join("; ",g.Labels.Select(l=>l.Text).Concat(g.Dimensions.Select(d=>d.DisplayText)));Error.Text="";}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}}
        foreach(var box in new[]{x,y,height})box.TextChanged+=(_,_)=>Update();Update();
        Accept.Click+=(_,_)=>Commit(()=>{w.ApplyDetailing(w.PreviewCanvasDetail(source,Read()));changed();});
    }
}
