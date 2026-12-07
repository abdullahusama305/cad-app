using System.Collections.Immutable;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
using Microsoft.Win32;

namespace JoistDetailer.Desktop;
public sealed class DeckScheduleDialog:OperationDialog
{
    public DeckScheduleDialog(ProjectWorkspace workspace,DwgFileVersion preferredVersion=DwgFileVersion.AutoCad2013):base("Editable deck bundle list — entered schedule",1190,940)
    {
        var draft=DeckScheduleDraft.From(workspace.Project.DeckSchedule);var pagePicker=new ComboBox {ItemsSource=draft.Pages,DisplayMemberPath="Label",MinWidth=420};Fields.Children.Add(pagePicker);
        var navigation=new StackPanel {Orientation=Orientation.Horizontal};Fields.Children.Add(navigation);
        var pageBody=new StackPanel();Fields.Children.Add(pageBody);var header=new Grid();header.ColumnDefinitions.Add(new());header.ColumnDefinitions.Add(new());var left=new StackPanel();var right=new StackPanel();Grid.SetColumn(right,1);header.Children.Add(left);header.Children.Add(right);pageBody.Children.Add(header);
        void Field(Panel panel,string label,string property){var row=new DockPanel {Margin=new Thickness(0,2,8,2)};row.Children.Add(new TextBlock {Text=label,Width=125,VerticalAlignment=VerticalAlignment.Center});var box=new TextBox();box.SetBinding(TextBox.TextProperty,new Binding(property){UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged,ValidatesOnExceptions=true});row.Children.Add(box);panel.Children.Add(row);}
        void Check(Panel panel,string label,string property){var check=new CheckBox {Content=label,Margin=new Thickness(2,3,4,3)};check.SetBinding(CheckBox.IsCheckedProperty,new Binding(property){Mode=BindingMode.TwoWay});panel.Children.Add(check);}
        Field(left,"Deck supplier",nameof(DeckPageDraft.Supplier));Field(left,"Product",nameof(DeckPageDraft.Product));Field(left,"Division",nameof(DeckPageDraft.Division));Field(left,"Width (ft / in)",nameof(DeckPageDraft.Width));Field(left,"Weight (psf; blank ?)",nameof(DeckPageDraft.WeightPsf));
        var vent=new ComboBox {ItemsSource=Enum.GetValues<DeckVentilation>()};vent.SetBinding(ComboBox.SelectedItemProperty,new Binding(nameof(DeckPageDraft.Ventilation)){Mode=BindingMode.TwoWay});left.Children.Add(new TextBlock{Text="Ventilation"});left.Children.Add(vent);Check(left,"Domestic material",nameof(DeckPageDraft.DomesticMaterial));Check(left,"Underwriters Laboratories (entered flag)",nameof(DeckPageDraft.UnderwritersLaboratories));Check(left,"Factory Mutual (entered flag)",nameof(DeckPageDraft.FactoryMutual));Check(left,"Extra bundle page",nameof(DeckPageDraft.IsExtra));
        foreach(var (label,property) in new[]{("General note 1",nameof(DeckPageDraft.Note1)),("General note 2",nameof(DeckPageDraft.Note2)),("General note 3",nameof(DeckPageDraft.Note3)),("General note 4",nameof(DeckPageDraft.Note4)),("General note 5",nameof(DeckPageDraft.Note5)),("Revision",nameof(DeckPageDraft.Revision)),("Prefix",nameof(DeckPageDraft.Prefix))})Field(right,label,property);
        var date=new DatePicker();date.SetBinding(DatePicker.SelectedDateProperty,new Binding(nameof(DeckPageDraft.RevisionDate)){Mode=BindingMode.TwoWay});right.Children.Add(new TextBlock {Text="Revision date"});right.Children.Add(date);
        var notes=new ComboBox {ItemsSource=workspace.NoteLibrary,DisplayMemberPath="Description"};right.Children.Add(notes);var useNote=new Button {Content="Copy library note into next empty general note",HorizontalAlignment=HorizontalAlignment.Left};right.Children.Add(useNote);
        var tabs=new TabControl {Height=250,Margin=new Thickness(0,8,0,4)};pageBody.Children.Add(tabs);
        DataGrid Table(string label,(string Title,string Property,double Width)[] columns)
        {
            var grid=new DataGrid {AutoGenerateColumns=false,CanUserAddRows=false,CanUserDeleteRows=false,SelectionMode=DataGridSelectionMode.Extended,HeadersVisibility=DataGridHeadersVisibility.Column,MinHeight=160};
            foreach(var (title,property,width) in columns)grid.Columns.Add(new DataGridTextColumn {Header=title,Binding=new Binding(property){UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged,ValidatesOnExceptions=true},Width=width});tabs.Items.Add(new TabItem {Header=label,Content=grid});return grid;
        }
        var bundles=Table("Bundles",[("Bundle",nameof(DeckBundleDraft.BundleNumber),130),("Mark",nameof(DeckBundleDraft.Mark),150),("Qty",nameof(DeckBundleDraft.Quantity),85),("Length (ft / in)",nameof(DeckBundleDraft.Length),200)]);
        var accessories=Table("Accessories — maximum 20 per page",[("Mark","Mark",65),("Type","Type",160),("Qty","Quantity",55),("Length","Length",110),("A","A",95),("B","B",95),("C","C",95),("Angle °","Angle",65),("Gauge","Gauge",60),("Req #","RequisitionNumber",90)]);
        var rows=new StackPanel {Orientation=Orientation.Horizontal};pageBody.Children.Add(rows);var total=new TextBlock {TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,4)};pageBody.Children.Add(total);
        var common=new StackPanel {DataContext=draft};Fields.Children.Add(new GroupBox {Header="Shared on every schedule page",Content=common});var commonColumns=new System.Windows.Controls.Primitives.UniformGrid {Columns=4};common.Children.Add(commonColumns);
        Field(commonColumns,"Screws 10",nameof(draft.Screws10));Field(commonColumns,"Screws 12",nameof(draft.Screws12));Field(commonColumns,"Washers",nameof(draft.Washers));Field(commonColumns,"Sump pans",nameof(draft.SumpPans));Check(common,"Last Shop Order",nameof(draft.LastShopOrder));
        Message("Entered bundle/accessory takeoff only. Squares = quantity × length × width / 100 ft². Blank weight or accessory dimensions remain unknown. Supplier/product/division groups and extra bundles have separate pages. Flags record supplied information; no deck layout, load capacity, approval or fastener sizing is inferred.");
        void Do(Action action){try{action();Error.Text="";}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}}
        void Button(Panel panel,string label,Action action){var button=new Button {Content=label,Margin=new Thickness(2),MinWidth=85};button.Click+=(_,_)=>Do(action);panel.Children.Add(button);}
        DeckPageDraft Selected()=>pagePicker.SelectedItem as DeckPageDraft??throw new ArgumentException("Choose or add a deck schedule page.");
        void CommitGrids(){bundles.CommitEdit(DataGridEditingUnit.Cell,true);bundles.CommitEdit(DataGridEditingUnit.Row,true);accessories.CommitEdit(DataGridEditingUnit.Cell,true);accessories.CommitEdit(DataGridEditingUnit.Row,true);if(HasErrors(Fields))throw new ArgumentException("Correct highlighted table/header values before saving.");}
        void Totals(){CommitGrids();var p=Selected().ToPage();DeckSchedules.Validate(new([p]));total.Text=$"Quantity {p.Bundles.Sum(b=>b.Quantity)} · Squares {p.Squares.ToString("0.00",CultureInfo.InvariantCulture)} (exact {p.Squares.ToString("G29",CultureInfo.InvariantCulture)}) · Weight {(p.WeightPounds?.ToString("0.00",CultureInfo.InvariantCulture)??"unknown")} lb · {p.Accessories.Length} accessory rows";pagePicker.Items.Refresh();}
        Button(navigation,"Add page",()=>{var page=new DeckPageDraft();draft.Pages.Add(page);pagePicker.SelectedItem=page;});
        Button(navigation,"Add/Modify Extra Bundle",()=>{var page=Selected();var existing=draft.Pages.FirstOrDefault(p=>p.IsExtra&&p.Supplier.Trim()==page.Supplier.Trim()&&p.Product.Trim()==page.Product.Trim()&&p.Division.Trim()==page.Division.Trim());if(existing is not null){pagePicker.SelectedItem=existing;return;}var extra=DeckPageDraft.From(page.ToPage() with {Id=Guid.NewGuid(),Bundles=[],Accessories=[],IsExtra=true});draft.Pages.Add(extra);pagePicker.SelectedItem=extra;});
        Button(navigation,"Remove page",()=>{var selected=Selected();if(selected.Bundles.Count+selected.Accessories.Count>0&&MessageBox.Show(this,"Remove this page and its entered bundles/accessories from the pending edit?","Remove deck page",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;draft.Pages.Remove(selected);pagePicker.SelectedItem=draft.Pages.FirstOrDefault();});
        Button(navigation,"Previous",()=>{if(pagePicker.SelectedIndex>0)pagePicker.SelectedIndex--;});Button(navigation,"Next",()=>{if(pagePicker.SelectedIndex<draft.Pages.Count-1)pagePicker.SelectedIndex++;});
        Button(rows,"Add bundle",()=>Selected().Bundles.Add(new()));Button(rows,"Remove bundle",()=>{foreach(var row in bundles.SelectedItems.Cast<DeckBundleDraft>().ToArray())Selected().Bundles.Remove(row);});
        Button(rows,"Add accessory",()=>{if(Selected().Accessories.Count>=20)throw new ArgumentException("Use at most 20 accessories per page.");Selected().Accessories.Add(new());tabs.SelectedIndex=1;});Button(rows,"Remove accessory",()=>{foreach(var row in accessories.SelectedItems.Cast<DeckAccessoryDraft>().ToArray())Selected().Accessories.Remove(row);});Button(rows,"Recalculate totals",Totals);
        Button(rows,"Accessory types…",()=>MessageBox.Show(this,"Enter the supplied accessory type and dimensions. Recorded examples include finish strip, cell closure and pour stop. A/B/C, angle, gauge and requisition remain entered values; no section shape or fabrication bend rule is inferred.","Accessories Types",MessageBoxButton.OK,MessageBoxImage.Information));
        useNote.Click+=(_,_)=>Do(()=>{if(notes.SelectedItem is not NoteDefinition note)throw new ArgumentException("Choose a library note.");var page=Selected();if(page.Note1.Length==0)page.Note1=note.Description;else if(page.Note2.Length==0)page.Note2=note.Description;else if(page.Note3.Length==0)page.Note3=note.Description;else if(page.Note4.Length==0)page.Note4=note.Description;else if(page.Note5.Length==0)page.Note5=note.Description;else throw new ArgumentException("All five general note fields are filled.");pageBody.DataContext=null;pageBody.DataContext=page;});
        pagePicker.SelectionChanged+=(_,_)=>{if(pagePicker.SelectedItem is DeckPageDraft page){pageBody.IsEnabled=true;pageBody.DataContext=page;bundles.ItemsSource=page.Bundles;accessories.ItemsSource=page.Accessories;total.Text=page.IsExtra?"EXTRA BUNDLES — entered on a separate page":"Use Recalculate totals after editing rows.";total.Foreground=bundles.Foreground=accessories.Foreground=page.IsExtra?Brushes.Firebrick:Brushes.Black;}else{pageBody.IsEnabled=false;bundles.ItemsSource=null;accessories.ItemsSource=null;}};
        var export=new StackPanel {Orientation=Orientation.Horizontal};Fields.Children.Add(export);
        ProjectSnapshot Candidate(){CommitGrids();var candidate=workspace.Project with {DeckSchedule=draft.ToSchedule()};candidate.Validate();return candidate;}
        Button(export,"Export workbook…",()=>{var p=Candidate();var save=new SaveFileDialog {Filter="Excel workbook (*.xlsx)|*.xlsx",FileName="Deck-bundle-lists.xlsx"};if(save.ShowDialog(this)==true){ExcelDeckScheduleExporter.Save(save.FileName,p);total.Text="Deck workbook exported: one supplier/product/division page per sheet, plus exact bundle and accessory audit tables.";}});
        Button(export,"Export this page DWG…",()=>{var p=Candidate();var page=Selected();var save=new SaveFileDialog {Filter="Native DWG (*.dwg)|*.dwg",FileName="Deck-schedule-page.dwg"};if(save.ShowDialog(this)==true){var report=DwgDeckScheduleExporter.Save(save.FileName,p,page.Id,preferredVersion);total.Text="Native editable schedule table exported. "+string.Join(" ",report.Warnings);}});
        Accept.Content="Save deck list";Accept.Click+=(_,_)=>Commit(()=>{CommitGrids();workspace.ReplaceDeckSchedule(draft.ToSchedule());});
        if(draft.Pages.Count>0)pagePicker.SelectedIndex=0;else pageBody.IsEnabled=false;
    }
    private static bool HasErrors(DependencyObject parent){if(Validation.GetHasError(parent))return true;for(var i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)if(HasErrors(VisualTreeHelper.GetChild(parent,i)))return true;return false;}
}
public partial class MainWindow
{
    private void EditDeckBundleList(object sender,RoutedEventArgs e)
    {
        var dialog=new DeckScheduleDialog(workspace,PreferredDwgVersion){Owner=this};if(dialog.ShowDialog()==true)Refresh("Entered deck bundle list saved. Linked manual deck labels update; quantities are separate from joist/girder BOM.");
    }
}
