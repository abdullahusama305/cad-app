using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed class BridgingPropertiesDialog:OperationDialog
{
    public DrawingAnnotation? Result {get;private set;}
    public BridgingPropertiesDialog(ProjectSnapshot project,DrawingAnnotation row):base("Bridging Properties",640,820)
    {
        var current=row;var saved=row.BridgingDetail??new();var resolved=BridgingDetails.Resolve(project,row);
        Message("Original spacing follows the drawing. Spacing below is an optional grouping value; it does not move the row. Length and extra percentage are recorded fabrication inputs, not automatically sized connections or procurement quantities.");
        var basic=new Button{Content="Category, material, orientation and drawing…",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(basic);
        var summary=Message("");
        var spacing=TextField("Spacing for grouping (blank = original when uniform)",saved.GroupingSpacing?.ToArchitecturalExact()??"");
        var paint=new ComboBox{IsEditable=true,ItemsSource=new[]{"","None","Shop coat","Special Paint"},Text=saved.Paint};Fields.Children.Add(new TextBlock{Text="Paint:"});Fields.Children.Add(paint);
        var special=TextField("Special paint",saved.SpecialPaint);
        var length=TextField("Length — entered material/fabrication value",saved.MaterialLength?.ToArchitecturalExact()??"");
        var extra=TextField("Extra (%)",saved.ExtraPercent?.ToString(CultureInfo.InvariantCulture)??"");
        var imposedMarks=new CheckBox{Content="Imposed erection marks (otherwise follow row tag)",IsChecked=saved.ImposedMarks};Fields.Children.Add(imposedMarks);
        var top=TextField("Top / erection mark 1",saved.ImposedMarks?saved.TopErectionMark:resolved.TopMark);
        var bottom=TextField("Bottom / erection mark 2",saved.ImposedMarks?saved.BottomErectionMark:resolved.BottomMark);
        Heading("Attach conditions");var imposed=new CheckBox{Content="Imposed values",IsChecked=saved.ImposedAttachments};Fields.Children.Add(imposed);
        Message("Unchecked: type follows the selected X type, marks/depths follow linked joists, and DIT follows explicit linked bearing elevations when available. Unknown values remain blank. Checked: enter the approved attachment data.");
        var grid=new Grid();grid.ColumnDefinitions.Add(new());grid.ColumnDefinitions.Add(new());Fields.Children.Add(grid);
        (ComboBox Type,TextBox Mark,TextBox Depth) End(string title,int column,BridgingAttachmentDetail detail)
        {
            var panel=new StackPanel{Margin=new Thickness(0,0,8,0)};Grid.SetColumn(panel,column);grid.Children.Add(panel);panel.Children.Add(new TextBlock{Text=title,FontWeight=FontWeights.Bold});
            var type=new ComboBox{IsEditable=true,ItemsSource=new[]{"","Welded on chord","Welded on angle","Bolted on angle"},Text=detail.Type};panel.Children.Add(new TextBlock{Text="Attachment type"});panel.Children.Add(type);
            var mark=new TextBox{Text=detail.Mark};panel.Children.Add(new TextBlock{Text="Mark"});panel.Children.Add(mark);
            var depth=new TextBox{Text=detail.Depth?.ToArchitecturalExact()??""};panel.Children.Add(new TextBlock{Text="Depth"});panel.Children.Add(depth);return(type,mark,depth);
        }
        var left=End("Left / first",0,saved.ImposedAttachments?saved.Left:resolved.Left);var right=End("Right / last",1,saved.ImposedAttachments?saved.Right:resolved.Right);
        var dit=TextField("Difference in Top (right minus left; blank = unknown)",(saved.ImposedAttachments?saved.DifferenceInTop:resolved.DifferenceInTop)?.ToArchitecturalExact()??"");
        Length? L(TextBox box)=>string.IsNullOrWhiteSpace(box.Text)?null:Length.Parse(box.Text);
        BridgingDetailProperties Read()=>(current.BridgingDetail??saved) with {GroupingSpacing=L(spacing),Paint=paint.Text.Trim(),SpecialPaint=special.Text.Trim(),MaterialLength=L(length),ExtraPercent=string.IsNullOrWhiteSpace(extra.Text)?null:decimal.Parse(extra.Text,CultureInfo.InvariantCulture),
            ImposedMarks=imposedMarks.IsChecked==true,TopErectionMark=top.Text.Trim(),BottomErectionMark=bottom.Text.Trim(),ImposedAttachments=imposed.IsChecked==true,
            Left=new(left.Type.Text.Trim(),left.Mark.Text.Trim(),L(left.Depth)),Right=new(right.Type.Text.Trim(),right.Mark.Text.Trim(),L(right.Depth)),DifferenceInTop=L(dit)};
        void Refresh()
        {
            resolved=BridgingDetails.Resolve(project,current with {BridgingDetail=null});
            summary.Text=$"{current.Text} | {BridgingDrawing.CategoryName(current)} | {current.Material}\nOriginal spacing: {string.Join("; ",resolved.OriginalSpacings.Select(s=>s.ToArchitecturalExact()))}";
            top.IsEnabled=bottom.IsEnabled=imposedMarks.IsChecked==true;
            if(!top.IsEnabled){top.Text=current.Text;bottom.Text=current.Text;}
            foreach(var control in new Control[]{left.Type,left.Mark,left.Depth,right.Type,right.Mark,right.Depth,dit})control.IsEnabled=imposed.IsChecked==true;
            if(imposed.IsChecked!=true)
            {left.Type.Text=resolved.Left.Type;left.Mark.Text=resolved.Left.Mark;left.Depth.Text=resolved.Left.Depth?.ToArchitecturalExact()??"";right.Type.Text=resolved.Right.Type;right.Mark.Text=resolved.Right.Mark;right.Depth.Text=resolved.Right.Depth?.ToArchitecturalExact()??"";dit.Text=resolved.DifferenceInTop?.ToArchitecturalExact()??"";}
        }
        imposed.Checked+=(_,_)=>Refresh();imposed.Unchecked+=(_,_)=>Refresh();imposedMarks.Checked+=(_,_)=>Refresh();imposedMarks.Unchecked+=(_,_)=>Refresh();
        basic.Click+=(_,_)=>{try{var next=current with {BridgingDetail=Read()};next.BridgingDetail.Validate(next);var d=new BridgingCreationDialog(project,next,true){Owner=this};if(d.ShowDialog()==true){current=d.Result!;length.Text=current.BridgingDetail?.MaterialLength?.ToArchitecturalExact()??"";extra.Text=current.BridgingDetail?.ExtraPercent?.ToString(CultureInfo.InvariantCulture)??"";Refresh();}}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};
        RegisterName("BridgingGroupingSpacing",spacing);RegisterName("BridgingImposedAttachments",imposed);Refresh();
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>
        {var next=current with {BridgingDetail=Read()};var old=project.Annotations.FirstOrDefault(a=>a.Id==row.Id);(project with {Annotations=old is null?project.Annotations.Add(next):project.Annotations.Replace(old,next)}).Validate();Result=next;});
    }
}
