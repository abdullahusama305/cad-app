using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Export;

namespace JoistDetailer.Desktop;

/// <summary>Windows print preview over an independent snapshot; never alters drafting scale or selections.</summary>
public sealed class DrawingPrintPreview : Window
{
    public DrawingPrintPreview(IDocumentPaginatorSource document,string title)
    {
        Title=title;Width=1100;Height=760;MaxHeight=SystemParameters.WorkArea.Height-30;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Content=new DocumentViewer {Document=document};
    }

    internal static FixedDocument Drawing(ProjectSnapshot source,string plan,Guid? reference)
    {
        // This explicitly fits an overview to letter landscape. Native DWG retains engineering sheet scale.
        const double width=1056,height=816;
        var document=new FixedDocument();document.DocumentPaginator.PageSize=new(width,height);
        var page=new FixedPage {Width=width,Height=height,Background=Brushes.White};
        var title=new TextBlock {Text=source.ProjectName+" — "+plan,FontSize=17,FontWeight=FontWeights.Bold};
        FixedPage.SetLeft(title,28);FixedPage.SetTop(title,20);page.Children.Add(title);
        var caption=new TextBlock {Text="DRAWING OVERVIEW — fit to page; not to scale. Use native DWG for scaled plots.",FontSize=10};
        FixedPage.SetLeft(caption,28);FixedPage.SetTop(caption,48);page.Children.Add(caption);
        var settings=source.Settings;
        var snapshot=source with {Settings=settings};
        var drawing=new GridPreview {IsPaperPreview=true,Width=width-56,Height=height-120,Settings=settings,ReferenceSystem=source.ReferenceSystems.FirstOrDefault(r=>r.Id==reference),Dimensions=source.GridDimensions,ShowBridgingReferencePoints=false};
        drawing.SetModel(snapshot.Supports,snapshot.Joists,plan);drawing.SetAnnotations(snapshot);
        FixedPage.SetLeft(drawing,28);FixedPage.SetTop(drawing,72);page.Children.Add(drawing);
        var footer=new TextBlock {Text="Saved geometry and quantities are unchanged. Hidden layers and level visibility are respected.",FontSize=10};
        FixedPage.SetLeft(footer,28);FixedPage.SetTop(footer,height-30);page.Children.Add(footer);
        page.Measure(new(width,height));page.Arrange(new(0,0,width,height));page.UpdateLayout();drawing.ZoomExtents();
        var content=new PageContent();((IAddChild)content).AddChild(page);document.Pages.Add(content);return document;
    }

    internal static FlowDocument JoistLists(ProjectSnapshot p,ExcelListOptions options)
    {
        var all=options.Rows(p);
        var doc=new FlowDocument{PageWidth=1344,PageHeight=816,PagePadding=new Thickness(24),ColumnWidth=1296,FontFamily=new FontFamily("Arial"),FontSize=8,Background=Brushes.White,Foreground=Brushes.Black};
        var firstPage=true;
        TableCell Cell(string value,int span=1,int rowSpan=1,bool bold=false,bool left=false)=>new(new Paragraph(new Run(value)){Margin=new Thickness(0)}){ColumnSpan=span,RowSpan=rowSpan,Padding=new Thickness(2),BorderThickness=new Thickness(.5),BorderBrush=Brushes.Black,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,TextAlignment=left?TextAlignment.Left:TextAlignment.Center};
        foreach(var division in options.ListByDivision?options.Divisions:new[]{""}.ToImmutableArray())
        {
            var rows=options.ListByDivision?new ExcelListOptions([division]).Rows(p):all;
            var notes=ReferenceJoistList.Notes(p,rows,options.IncludeNotes);
            var sequenceIds=rows.SelectMany(r=>r.BySequence.Keys).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
            var sequences=sequenceIds.Chunk(4).ToArray();if(sequences.Length==0)sequences=[[]];
            foreach(var batch in sequences)
            foreach(var pageRows in ReferenceJoistList.Ordered(rows.Where(r=>batch.Length==0||batch.Any(r.BySequence.ContainsKey))).Chunk(20))
            {
                var section=new Section{BreakPageBefore=!firstPage};firstPage=false;doc.Blocks.Add(section);
                var noteTable=new Table{CellSpacing=0,Margin=new Thickness(0)};for(var i=0;i<3;i++)noteTable.Columns.Add(new TableColumn());var ng=new TableRowGroup();noteTable.RowGroups.Add(ng);section.Blocks.Add(noteTable);
                var displayed=notes.Count>16?new List<string>{"Refer to joist notes list"}:notes;
                for(var n=0;n<6;n++){var row=new TableRow();for(var col=0;col<3;col++){var i=col*6+n-1;row.Cells.Add(Cell(n==0&&col==0?"NOTES:":i>=0&&i<displayed.Count?displayed[i]:" ",bold:n==0&&col==0,left:true));}ng.Rows.Add(row);}
                var table=new Table{CellSpacing=0,Margin=new Thickness(0)};var width=ReferenceJoistList.Widths;foreach(var w in width)table.Columns.Add(new TableColumn{Width=new GridLength(w/width.Sum()*1296)});var group=new TableRowGroup();table.RowGroups.Add(group);section.Blocks.Add(table);
                var head=new TableRow();head.Cells.Add(Cell("SEQUENCE",4,bold:true));foreach(var h in ReferenceJoistList.Headings)head.Cells.Add(Cell(h,rowSpan:2,bold:true));group.Rows.Add(head);
                var seq=new TableRow();for(var i=0;i<4;i++)seq.Cells.Add(Cell(i<batch.Length?batch[i]:"----"));group.Rows.Add(seq);
                var count=0;
                foreach(var item in pageRows)
                {
                    var row=new TableRow();for(var i=0;i<4;i++)row.Cells.Add(Cell(sequenceIds.Length>1&&i<batch.Length&&item.BySequence.TryGetValue(batch[i],out var q)?q.ToString(CultureInfo.InvariantCulture):"----"));
                    var quantity=batch.Length==0?item.Quantity:batch.Sum(k=>item.BySequence.GetValueOrDefault(k));count+=quantity;row.Cells.Add(Cell(quantity.ToString(CultureInfo.InvariantCulture)));
                    var values=ReferenceJoistList.Values(p,item,options.Metric);for(var i=0;i<values.Length;i++)row.Cells.Add(Cell(values[i],left:i==values.Length-1));group.Rows.Add(row);
                }
                for(var blank=pageRows.Length;blank<20;blank++){var row=new TableRow();for(var c=0;c<23;c++)row.Cells.Add(Cell(" "));group.Rows.Add(row);}
                var total=new TableRow();for(var i=0;i<4;i++)total.Cells.Add(Cell("----"));total.Cells.Add(Cell(count.ToString(CultureInfo.InvariantCulture)));total.Cells.Add(Cell("TOTAL",2,left:true));total.Cells.Add(Cell("",16));group.Rows.Add(total);
            }
            if(notes.Count>16){var section=new Section{BreakPageBefore=true};section.Blocks.Add(new Paragraph(new Run("JOIST NOTES")){FontWeight=FontWeights.Bold});foreach(var note in notes)section.Blocks.Add(new Paragraph(new Run(note)){Margin=new Thickness(0,0,0,6)});doc.Blocks.Add(section);}
        }
        return doc;
    }

}

public partial class MainWindow
{
    private void PrintCurrentDrawing(object sender,RoutedEventArgs e)=>TryAction(()=>
    {
        var plan=CanvasPlanPicker.SelectedItem as string??throw new ArgumentException("Choose a drawing plan first.");
        new DrawingPrintPreview(DrawingPrintPreview.Drawing(workspace.Project,plan,SelectedReferenceSystem?.Id),"Print preview — drawing overview"){Owner=this}.ShowDialog();
    });
    private void PrintSelectedJoistLists(object sender,RoutedEventArgs e)
    {
        var selection=new ExcelListExportDialog(workspace.Project,"Print preview…"){Owner=this};if(selection.ShowDialog()!=true||selection.Result is null)return;
        TryAction(()=>new DrawingPrintPreview(DrawingPrintPreview.JoistLists(workspace.Project,selection.Result),"Print preview — selected joist lists"){Owner=this}.ShowDialog());
    }
}
