using System.Collections.ObjectModel;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Export;
using Microsoft.Win32;
namespace JoistDetailer.Desktop;

/// <summary>Two-column transfer options and TB sheet table, following S2V28 2:15 and 2:55.</summary>
public sealed class DwgTransferDialog : OperationDialog
{
    private readonly ProjectSnapshot project;
    private readonly ObservableCollection<DwgTransferSheet> sheets=[];
    private readonly DataGrid table=new() {Height=230,IsReadOnly=false,AutoGenerateColumns=false,CanUserAddRows=false,CanUserDeleteRows=false,CanUserSortColumns=false,SelectionMode=DataGridSelectionMode.Single};
    private readonly TextBox name=new(),directory=new(),total=new();
    private readonly DatePicker checking=new(),useDate=new();
    private readonly TextBlock templateLabel=new() {TextWrapping=TextWrapping.Wrap},count=new();
    private readonly TextBox report=new() {IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MinHeight=65,MaxHeight=155};
    private readonly CheckBox layers=Check("With Layer",true),draft=Check("Draft export (allow reported pending marks / clipping)"),open=Check("Open CAD software automatically by default"),xref=Check("Transfer external references only"),showSize=Check("Show Plan Size"),address=Check("Add drawing office address"),approval=Check("Display: For Approval",true),check=Check("Display: For Check"),notField=Check("Display: Not For Field Use",true),field=Check("Display: For Field Use");
    private readonly RadioButton grouped=new() {Content="Grouped (labels can be under the dimension)",IsChecked=true,Margin=new Thickness(0,3,0,5)},above=new() {Content="Above (labels are not grouped with the dimension)",Margin=new Thickness(0,3,0,5)};
    private readonly ComboBox size=new(),version=new() {ItemsSource=new[]{"AutoCAD 2013","AutoCAD 2018"},SelectedIndex=0};
    private DwgTemplateSelection? template;
    private CancellationTokenSource? operation;
    private string? lastDestination;
    public DwgTransferDialog(ProjectSnapshot project,DwgFileVersion preferredVersion=DwgFileVersion.AutoCad2013) :base("Drawings Transfer to CAD software",1240,820)
    {
        this.project=project;Cancel.Content="Close";
        Buttons.Children.Clear();Buttons.Orientation=Orientation.Vertical;Buttons.HorizontalAlignment=HorizontalAlignment.Stretch;
        var footer=new Grid();footer.ColumnDefinitions.Add(new(){Width=GridLength.Auto});footer.ColumnDefinitions.Add(new());footer.ColumnDefinitions.Add(new(){Width=GridLength.Auto});Grid.SetColumn(Cancel,2);footer.Children.Add(Accept);footer.Children.Add(Cancel);Buttons.Children.Add(footer);
        var columns=new Grid();columns.ColumnDefinitions.Add(new(){Width=new GridLength(1.2,GridUnitType.Star)});columns.ColumnDefinitions.Add(new());
        var left=new StackPanel {Margin=new Thickness(0,0,12,0)};var right=new StackPanel();Grid.SetColumn(right,1);columns.Children.Add(left);columns.Children.Add(right);Fields.Children.Add(columns);
        var options=new StackPanel();left.Children.Add(Group("Options",options));
        Label(options,"File Name (new output folder)",name);name.Text=DwgTransfer.SafeName(project.ProjectName)+"-CAD";
        var folderRow=new DockPanel();var browse=new Button {Content="…",ToolTip="Browse directory",MinWidth=30};DockPanel.SetDock(browse,Dock.Right);folderRow.Children.Add(browse);folderRow.Children.Add(directory);Label(options,"Directory",folderRow);directory.Text=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        browse.Click+=(_,_)=>Run(()=>{var d=new OpenFolderDialog();if(d.ShowDialog(this)==true)directory.Text=d.FolderName;});
        foreach(var c in new[]{layers,xref,open,showSize})options.Children.Add(c);
        xref.ToolTip="Exports attached DWG overlays only; project geometry is omitted. Attach DWGs to the selected row using External references below.";
        showSize.ToolTip="Labels the model drawing extents, in inches, along the top of each plan sheet.";
        var defaults=new StackPanel();left.Children.Add(Group("Default Title Block",defaults));defaults.Children.Add(templateLabel);
        Button(defaults,"Template File / Title Block Name…",()=>{var d=new DwgTemplateDialog(project,template) {Owner=this};if(d.ShowDialog()==true){template=d.Selection;ShowTemplate();}});
        Button(defaults,"Use generated title block",()=>{template=null;ShowTemplate();});
        size.ItemsSource=Sizes("Plan / project size");size.SelectedIndex=0;Label(defaults,"Title Block Size",size);
        var info=new StackPanel();right.Children.Add(Group("Title Block Info",info));var statuses=new System.Windows.Controls.Primitives.UniformGrid {Columns=2};foreach(var c in new[]{approval,check,notField,field}) statuses.Children.Add(c);info.Children.Add(statuses);
        notField.Checked+=(_,_)=>field.IsChecked=false;field.Checked+=(_,_)=>notField.IsChecked=false;
        info.Children.Add(address);address.ToolTip=project.Information.OfficeAddress.Length>0?project.Information.OfficeAddress:"Set the office address in General Info.";
        Label(info,"Checking Date",checking);Label(info,"Date Sent for Use",useDate);
        Label(info,"Total of Pages (blank = automatic)",total);info.Children.Add(count);
        var labels=new StackPanel();right.Children.Add(Group("Dimensions labels",labels));labels.Children.Add(grouped);labels.Children.Add(above);
        above.ToolTip="Places separate text above each dimension. CAD changes to a dimension do not update this detached label.";
        var profile=new StackPanel();right.Children.Add(Group("Transfer settings",profile));Label(profile,"DWG format",version);profile.Children.Add(draft);
        var profileButtons=new WrapPanel();profile.Children.Add(profileButtons);
        Button(profileButtons,"Save profile…",()=>{var d=new SaveFileDialog {Filter="Transfer profile|*.json",FileName="transfer-profile.json"};if(d.ShowDialog(this)==true)DwgTransfer.SaveProfile(d.FileName,Read());});
        Button(profileButtons,"Load profile…",()=>{var d=new OpenFileDialog {Filter="Transfer profile|*.json"};if(d.ShowDialog(this)==true)Load(DwgTransfer.LoadProfile(d.FileName));});
        profile.Children.Add(new TextBlock {Text="One DWG per selected row. TB pages have a blank drawing area. Files are saved together in a new folder.",TextWrapping=TextWrapping.Wrap});
        Heading("Drawings to transfer");
        table.Columns.Add(new DataGridCheckBoxColumn {Header="Transfer",Binding=new Binding("Include") {UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged},Width=65});
        foreach(var (title,property,width) in new[]{("Level","Level",85d),("(MODEL/LAYOUT) File Name","FileName",175d),("Title","Title",195d),("Page #","PageNumber",65d),("Erec. #","SheetNumber",75d),("Revision","Revision",70d),("Template File","TemplateFileLabel",120d),("Title Block","TitleBlockLabel",100d),("Dimension","DimensionLabel",85d),("References","ReferenceLabel",85d)})
            table.Columns.Add(new DataGridTextColumn {Header=title,Binding=new Binding(property) {ValidatesOnExceptions=true,UpdateSourceTrigger=UpdateSourceTrigger.LostFocus},Width=width,IsReadOnly=property is "Level" or "TemplateFileLabel" or "TitleBlockLabel" or "DimensionLabel" or "ReferenceLabel"});
        table.ItemsSource=sheets;table.CellEditEnding+=(_,_)=>Dispatcher.InvokeAsync(ShowCount);Fields.Children.Add(table);
        var actions=new WrapPanel();Fields.Children.Add(actions);
        Button(actions,"Select all",()=>{CommitTable();foreach(var s in sheets)s.Include=true;Refresh();});
        Button(actions,"Select none",()=>{CommitTable();foreach(var s in sheets)s.Include=false;Refresh();});
        Button(actions,"Add TB page",()=>{CommitTable();var n=Enumerable.Range(1,100).FirstOrDefault(i=>sheets.All(s=>s.TitleBoxName!="TB"+i && !string.Equals(s.FileName,"TB"+i,StringComparison.OrdinalIgnoreCase)));if(n==0)throw new ArgumentException("All 100 TB page numbers are in use.");var row=DwgTransfer.AdditionalSheet(n);sheets.Add(row);table.SelectedItem=row;table.ScrollIntoView(row);ShowCount();});
        Button(actions,"Remove TB page",()=>{CommitTable();var row=Selected();if(!row.AdditionalTitleBox)throw new ArgumentException("Uncheck a model row to exclude it. Only additional TB pages can be removed.");sheets.Remove(row);ShowCount();});
        Button(actions,"Move up",()=>Move(-1));Button(actions,"Move down",()=>Move(1));
        var sheetActions=new WrapPanel();Fields.Children.Add(sheetActions);
        Button(sheetActions,"Selected sheet template…",()=>{CommitTable();var row=Selected();var d=new DwgTemplateDialog(project,row.Template ?? template,row.Plan) {Owner=this};if(d.ShowDialog()==true){row.Template=d.Selection;Refresh();}});
        Button(sheetActions,"Use default template",()=>{CommitTable();Selected().Template=null;Refresh();});
        Button(sheetActions,"Sheet size / reference…",()=>{CommitTable();var d=new TransferSheetDialog(project,Selected()) {Owner=this};if(d.ShowDialog()==true)Refresh();});
        Button(sheetActions,"External references…",()=>{CommitTable();var row=Selected();if(row.AdditionalTitleBox)throw new ArgumentException("Attach references to a model row. TB pages are blank drawing pages.");var d=new ReferenceDialog(row.ExternalReferences) {Owner=this};if(d.ShowDialog()==true){row.ExternalReferences=d.Result;Refresh();}});
        var preview=new Button {Content="Preview transfer"};preview.Click+=async(_,_)=>await ExecuteAsync(false);sheetActions.Children.Add(preview);
        Button(sheetActions,"Open output folder",()=>{if(lastDestination is null)throw new ArgumentException("Transfer drawings first.");Process.Start(new ProcessStartInfo(lastDestination){UseShellExecute=true});});
        Fields.Children.Add(report);Accept.Content="Transfer";Accept.Click+=async(_,_)=>await ExecuteAsync(true);
        Cancel.Click+=(_,_)=>operation?.Cancel();Closing+=(_,e)=>{if(operation is not null){e.Cancel=true;operation.Cancel();}};
        Load(DwgTransfer.Create(project) with {Version=preferredVersion});
    }
    private void CommitTable(){if(!table.CommitEdit(DataGridEditingUnit.Cell,true) || !table.CommitEdit(DataGridEditingUnit.Row,true))throw new ArgumentException("Correct the highlighted drawing-table cell before continuing.");}
    private DwgTransferSheet Selected()=>table.SelectedItem as DwgTransferSheet ?? throw new ArgumentException("Select a sheet row first.");
    private void Refresh(){table.Items.Refresh();ShowCount();}
    private void ShowCount()=>count.Text=$"{sheets.Count(s=>s.Include)} selected of {sheets.Count} rows · blank Page # follows row order";
    private void Move(int delta){CommitTable();var from=sheets.IndexOf(Selected());var to=from+delta;if(to>=0 && to<sheets.Count)sheets.Move(from,to);ShowCount();}
    private static string Failure(Exception ex)=>(ex.Data["TransferFile"] is {} file?"Drawing "+file+": ":"")+ex.Message;
    private void Run(Action action) {try {Error.Text="";action();}catch(Exception ex) when(MainWindow.IsUserError(ex) || ex is System.ComponentModel.Win32Exception) {Error.Text=Failure(ex);}}
    private async Task ExecuteAsync(bool save)
    {
        if(operation is not null)return;
        try
        {
            var profile=Read();var folder=save?Path.GetFullPath(directory.Text):directory.Text;var output=name.Text;
            using var cancel=new CancellationTokenSource();operation=cancel;Fields.IsEnabled=false;Accept.IsEnabled=false;Cancel.IsCancel=false;Cancel.Content="Stop";Error.Foreground=Brushes.DimGray;
            var progress=new Progress<string>(s=>{if(operation==cancel)Error.Text=s;});Error.Text=save?"Preparing transfer…":"Checking drawings…";
            var drawings=await Task.Run(()=>save?DwgTransfer.Save(folder,output,project,profile,cancel.Token,((IProgress<string>)progress).Report):DwgTransfer.Preview(project,profile,cancel.Token,((IProgress<string>)progress).Report));
            report.Text=string.Join("\n\n",drawings.Select(d=>$"{d.File}: {(d.Report.CanExport?"Ready":"Needs attention")} — {d.Report.SheetWidthInches} × {d.Report.SheetHeightInches} in"+(d.Options.AdditionalTitleBox?" · additional page":$", 1:{d.Report.ScaleDenominator}")+(d.Report.Warnings.IsEmpty?"":"\n"+string.Join("\n",d.Report.Warnings))));
            Error.Text="";
            if(save)
            {
                lastDestination=Path.Combine(folder,output);report.Text=$"Transferred {drawings.Length} drawings to {lastDestination}\n\n"+report.Text;
                if(profile.OpenCadAutomatically)try{Process.Start(new ProcessStartInfo(Path.Combine(lastDestination,drawings[0].File)){UseShellExecute=true});}catch(Exception ex) when(MainWindow.IsUserError(ex) || ex is System.ComponentModel.Win32Exception){report.Text+="\nDrawings saved, but CAD could not open: "+ex.Message;}
                var next=2;while(Directory.Exists(Path.Combine(folder,output+"-"+next)) || File.Exists(Path.Combine(folder,output+"-"+next)))next++;name.Text=output+"-"+next;
            }
        }
        catch(OperationCanceledException){Error.Text="Stopped. No new transfer folder was published.";}
        catch(Exception ex) when(MainWindow.IsUserError(ex)){Error.Text=Failure(ex);}
        finally{operation=null;Fields.IsEnabled=true;Accept.IsEnabled=true;Cancel.IsCancel=true;Cancel.Content="Close";Error.Foreground=Brushes.Firebrick;}
    }
    private DwgTransferProfile Read()
    {
        CommitTable();int? pages=string.IsNullOrWhiteSpace(total.Text)?null:int.TryParse(total.Text,out var n)?n:throw new ArgumentException("Total pages must be a whole number, or blank for automatic.");
        return new() {Sheets=sheets.Select(s=>s with {}).ToImmutableArray(),DefaultTemplate=template,DefaultSize=(size.SelectedItem as SizeChoice)?.Size,Version=version.SelectedIndex==1?DwgFileVersion.AutoCad2018:DwgFileVersion.AutoCad2013,WithLayers=layers.IsChecked==true,AllowDraft=draft.IsChecked==true,ForApproval=approval.IsChecked==true,ForCheck=check.IsChecked==true,NotForFieldUse=notField.IsChecked==true,ForFieldUse=field.IsChecked==true,CheckingDate=ReadDate(checking),UseDate=ReadDate(useDate),TotalPages=pages,ExternalReferencesOnly=xref.IsChecked==true,ShowPlanSize=showSize.IsChecked==true,AddOfficeAddress=address.IsChecked==true,OpenCadAutomatically=open.IsChecked==true,DimensionLabels=above.IsChecked==true?DwgDimensionLabels.Above:DwgDimensionLabels.Grouped};
    }
    private void Load(DwgTransferProfile p)
    {
        CommitTable();sheets.Clear();foreach(var s in p.Sheets)sheets.Add(s with {});template=p.DefaultTemplate;layers.IsChecked=p.WithLayers;draft.IsChecked=p.AllowDraft;approval.IsChecked=p.ForApproval;check.IsChecked=p.ForCheck;notField.IsChecked=p.NotForFieldUse;field.IsChecked=p.ForFieldUse;LoadDate(checking,p.CheckingDate);LoadDate(useDate,p.UseDate);version.SelectedIndex=p.Version==DwgFileVersion.AutoCad2018?1:0;size.SelectedItem=size.Items.Cast<SizeChoice>().Single(s=>s.Size==p.DefaultSize);total.Text=p.TotalPages?.ToString() ?? "";xref.IsChecked=p.ExternalReferencesOnly;showSize.IsChecked=p.ShowPlanSize;address.IsChecked=p.AddOfficeAddress;open.IsChecked=p.OpenCadAutomatically;above.IsChecked=p.DimensionLabels==DwgDimensionLabels.Above;grouped.IsChecked=!above.IsChecked;ShowTemplate();ShowCount();report.Text="Preview checks geometry, marks, references and template attributes before transfer.";
    }
    private static string ReadDate(DatePicker picker)=>string.IsNullOrWhiteSpace(picker.Text)?"":DateTime.TryParse(picker.Text,CultureInfo.CurrentCulture,DateTimeStyles.None,out var date)?date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture):throw new ArgumentException("Enter a valid checking/sent-for-use date or leave it blank.");
    private static void LoadDate(DatePicker picker,string value)
    {
        if(string.IsNullOrWhiteSpace(value))picker.SelectedDate=null;
        else if(DateTime.TryParseExact(value,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date))picker.SelectedDate=date;
        else picker.Text=value;
    }
    private void ShowTemplate()=>templateLabel.Text=template is null?"Template File: Generated\nTitle Block Name: Standard project sheet":"Template File: "+template.File+"\nTitle Block Name: "+template.Block;
    private static CheckBox Check(string text,bool on=false)=>new() {Content=text,IsChecked=on,Margin=new Thickness(0,3,0,4)};
    private static GroupBox Group(string title,object content)=>new() {Header=title,Content=content,Margin=new Thickness(0,0,0,6)};
    private static void Label(Panel p,string label,UIElement element)
    {
        var row=new Grid {Margin=new Thickness(0,2,0,3)};row.ColumnDefinitions.Add(new(){Width=new GridLength(145)});row.ColumnDefinitions.Add(new());
        row.Children.Add(new TextBlock {Text=label,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center});Grid.SetColumn(element,1);row.Children.Add(element);p.Children.Add(row);
    }
    private void Button(Panel p,string text,Action action){var b=new Button {Content=text,HorizontalAlignment=HorizontalAlignment.Left};b.Click+=(_,_)=>Run(action);p.Children.Add(b);}
    private sealed record SizeChoice(SheetSize? Size,string Label){public override string ToString()=>Label;}
    private static SizeChoice[] Sizes(string defaultLabel)=>new[]{new SizeChoice(null,defaultLabel)}.Concat(Enum.GetValues<SheetSize>().Select(s=>new SizeChoice(s,s switch {SheetSize.Review11x17=>"11 × 17",SheetSize.Small18x24=>"18 × 24",SheetSize.AnsiD22x34=>"22 × 34",SheetSize.Engineering24x36=>"24 × 36",SheetSize.Large30x42=>"30 × 42",_=>"36 × 48"}))).ToArray();
    private sealed class TransferSheetDialog:OperationDialog
    {
        public TransferSheetDialog(ProjectSnapshot project,DwgTransferSheet row):base("Sheet transfer settings",540,370)
        {
            var sizes=Sizes("Default");var size=Choice("Title Block Size",sizes.Cast<object>().ToArray());size.SelectedItem=sizes.Single(s=>s.Size==row.Size);
            var labelMode=Choice("Dimension labels",new object[]{"Default","Grouped","Above"});labelMode.SelectedIndex=row.DimensionLabels is {} mode?(int)mode+1:0;labelMode.IsEnabled=!row.AdditionalTitleBox;
            var refs=new[]{new Reference(null,"No grids")}.Concat(project.ReferenceSystems.Select(r=>new Reference(r.Id,r.Name))).ToArray();var reference=Choice("Reference system",refs.Cast<object>().ToArray());reference.SelectedItem=refs.FirstOrDefault(r=>r.Id==row.ReferenceSystemId) ?? refs[0];reference.IsEnabled=!row.AdditionalTitleBox;
            Accept.Click+=(_,_)=>Commit(()=>{row.Size=(size.SelectedItem as SizeChoice)?.Size;row.DimensionLabels=labelMode.SelectedIndex==0?null:(DwgDimensionLabels)(labelMode.SelectedIndex-1);row.ReferenceSystemId=row.AdditionalTitleBox?null:(reference.SelectedItem as Reference)?.Id;});
        }
        private sealed record Reference(Guid? Id,string Name) {public override string ToString()=>Name;}
    }
    private sealed class ReferenceDialog:OperationDialog
    {
        public ImmutableArray<DwgExternalReference> Result {get;private set;}
        public ReferenceDialog(ImmutableArray<DwgExternalReference> initial):base("DWG external references",760,540)
        {
            var rows=new ObservableCollection<DwgExternalReference>(initial);var list=new ListBox {ItemsSource=rows,DisplayMemberPath="File",Height=150};Fields.Children.Add(list);
            Message("DWGs attach as overlays to this model row. Source units determine scale. Offset is measured from the source insertion base. Transfer copies files into a References folder. Bind nested xrefs and images in CAD before attaching.");
            void Action(string text,Action action){var button=new Button {Content=text};button.Click+=(_,_)=>{try{action();Error.Text="";}catch(Exception ex) when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};Fields.Children.Add(button);}
            Action("Attach DWG…",()=>{var picker=new OpenFileDialog {Filter="DWG drawings|*.dwg",Multiselect=true};if(picker.ShowDialog(this)==true){if(rows.Count+picker.FileNames.Length>50)throw new ArgumentException("Use no more than 50 references per row.");foreach(var file in picker.FileNames)rows.Add(new(file));}});
            Action("Edit selected placement…",()=>{if(list.SelectedItem is not DwgExternalReference item)throw new ArgumentException("Select an attached DWG first.");var editor=new ReferenceEditor(item) {Owner=this};if(editor.ShowDialog()==true)rows[rows.IndexOf(item)]=editor.Result!;});
            Action("Remove selected",()=>{if(list.SelectedItem is DwgExternalReference item)rows.Remove(item);});
            Accept.Click+=(_,_)=>Commit(()=>Result=rows.ToImmutableArray());
        }
    }
    private sealed class ReferenceEditor:OperationDialog
    {
        public DwgExternalReference? Result {get;private set;}
        public ReferenceEditor(DwgExternalReference reference):base("External reference placement",560,620)
        {
            Message(reference.File);var x=TextField("X offset (inches or feet/inches)",new Length(reference.X).ToArchitecturalExact());var y=TextField("Y offset (inches or feet/inches)",new Length(reference.Y).ToArchitecturalExact());var rotation=TextField("Rotation (degrees)",reference.RotationDegrees.ToString(CultureInfo.InvariantCulture));var scale=TextField("Additional scale factor",reference.Scale.ToString(CultureInfo.InvariantCulture));var units=TextField("Inches per source unit (blank = DWG units)",reference.InchesPerUnit?.ToString(CultureInfo.InvariantCulture) ?? "");
            Accept.Click+=(_,_)=>Commit(()=>{
                decimal Number(string value)=>decimal.TryParse(value,NumberStyles.Number,CultureInfo.InvariantCulture,out var n)?n:throw new ArgumentException("Enter a decimal number using a dot for the decimal separator.");
                var result=reference with {X=Length.Parse(x.Text).Inches,Y=Length.Parse(y.Text).Inches,RotationDegrees=Number(rotation.Text),Scale=Number(scale.Text),InchesPerUnit=string.IsNullOrWhiteSpace(units.Text)?null:Number(units.Text)};
                if(result.Scale is <=0 or >10000 || Math.Abs(result.RotationDegrees)>360 || result.InchesPerUnit is <=0 or >100000)throw new ArgumentException("Use positive bounded scales and rotation within ±360°.");Result=result;
            });
        }
    }
}
