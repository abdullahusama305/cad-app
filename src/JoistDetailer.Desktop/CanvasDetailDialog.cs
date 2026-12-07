using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;

public sealed class CanvasDetailDialog : OperationDialog
{
    public CanvasDetailOptions? Result {get;private set;}
    public CanvasDetailDialog(CanvasDetailOptions initial) : base("Place details on drawing",580,650)
    {
        Message("Pick reference points on the drawing, then click the label or dimension-line location. Object snap links to member endpoints/midpoints; hold Alt for free points. Each finished detail is one Undo. Esc cancels an unfinished item and ends the tool.");
        var kind=Choice("Detail tool",new object[] {AnnotationKind.LeaderNote,AnnotationKind.DetailCallout,AnnotationKind.PointDimension,AnnotationKind.JoistEndDiagram}); kind.SelectedItem=initial.Kind;
        var text=TextField("Note / optional dimension caption",initial.Text); text.AcceptsReturn=true; text.Height=75;
        var number=TextField("Detail number",initial.DetailNumber); var sheet=TextField("Sheet reference",initial.SheetReference);
        var direction=Choice("Dimension direction",Enum.GetValues<DimensionDirection>().Cast<object>().ToArray(),(int)initial.Direction);
        var dimensionText=TextField("Custom dimension text (blank shows the measurement)",initial.DimensionTextOverride ?? "");
        var height=TextField("Text height in model inches",initial.TextHeight.ToArchitecturalExact());
        var summary=new System.Windows.Controls.CheckBox {Content="Include live member mark and designation",IsChecked=initial.ShowMemberSummary}; Fields.Children.Add(summary);
        var repeat=new System.Windows.Controls.CheckBox {Content="Repeat until Esc",IsChecked=initial.Repeat}; Fields.Children.Add(repeat);
        void Update()
        {
            var k=(AnnotationKind)kind.SelectedItem;
            text.IsEnabled=k is AnnotationKind.LeaderNote or AnnotationKind.PointDimension;
            number.IsEnabled=sheet.IsEnabled=k==AnnotationKind.DetailCallout; direction.IsEnabled=k==AnnotationKind.PointDimension; summary.IsEnabled=k==AnnotationKind.LeaderNote;
            dimensionText.IsEnabled=k==AnnotationKind.PointDimension;
        }
        kind.SelectionChanged+=(_,_)=>Update(); Update(); Accept.Content="Start placing";
        Accept.Click+=(_,_)=>Commit(()=>
        {
            var options=new CanvasDetailOptions((AnnotationKind)kind.SelectedItem) {Text=text.Text,DetailNumber=number.Text.Trim(),SheetReference=sheet.Text.Trim(),Direction=(DimensionDirection)direction.SelectedItem,TextHeight=Length.Parse(height.Text),ShowMemberSummary=summary.IsChecked==true,Repeat=repeat.IsChecked==true};
            options = options with { DimensionTextOverride = options.Kind == AnnotationKind.PointDimension ? DimensionText.Normalize(dimensionText.Text) : null };
            options.Validate(); Result=options;
        });
    }
}
