using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public sealed class SmartSectionGallery : Window
{
    public SmartSectionGallery(ProjectWorkspace w,ImmutableArray<Guid> ids,Action changed,Guid? selectedId=null)
    {
        Title="Smart Sections Library";Width=940;Height=Math.Min(660,SystemParameters.WorkArea.Height-40);MinWidth=820;MinHeight=480;FontSize=11;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        var root=new DockPanel {Margin=new Thickness(10)};Content=root;
        var footer=new StackPanel();DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var status=new TextBlock {TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,5)};footer.Children.Add(status);
        var advanced=new StackPanel {Margin=new Thickness(6)};footer.Children.Add(new Expander {Header="Advanced",Content=advanced,IsExpanded=false,ToolTip="Assignment shortcuts and reference details."});
        var advancedActions=new WrapPanel();advanced.Children.Add(advancedActions);
        var actions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};footer.Children.Add(actions);
        var assign=new Button {Content="Assign selected joists…",IsEnabled=ids.Length>0};var close=new Button {Content="Close",MinWidth=75};advancedActions.Children.Add(assign);actions.Children.Add(close);close.Click+=(_,_)=>Close();
        assign.Click+=(_,_)=>new SmartSectionAssignmentDialog(w,ids,changed){Owner=this}.ShowDialog();
        var assignGirders=new Button {Content="Assign girders…",IsEnabled=w.Supports.Any(s=>s.GirderDetail is not null)};advancedActions.Children.Add(assignGirders);assignGirders.Click+=(_,_)=>new GirderSectionAssignmentDialog(w,[],changed){Owner=this}.ShowDialog();
        var columns=new Grid();columns.ColumnDefinitions.Add(new(){Width=new(300)});columns.ColumnDefinitions.Add(new(){Width=new(1,GridUnitType.Star)});root.Children.Add(new ScrollViewer{Content=columns,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto});
        var left=new StackPanel();columns.Children.Add(left);var right=new DockPanel {Margin=new Thickness(8,0,0,0)};Grid.SetColumn(right,1);columns.Children.Add(right);
        StackPanel Group(Panel host,string title){var s=new StackPanel();host.Children.Add(new GroupBox {Header=title,Content=s,Padding=new Thickness(7),Margin=new Thickness(0,0,0,7)});return s;}
        var addGroup=Group(left,"Add Smart Section");var code=new TextBox {IsReadOnly=true,Width=65,Margin=new Thickness(0),Padding=new Thickness(3)};var picker=new Button {Content="…",Width=25,Padding=new Thickness(0)};
        var codeRow=new StackPanel {Orientation=Orientation.Horizontal};codeRow.Children.Add(code);codeRow.Children.Add(picker);Row(addGroup,"Joist Modeler Section:",codeRow,140);
        var name=new TextBox {Width=65,Margin=new Thickness(0),Padding=new Thickness(3)};var add=new Button {Content="Add",Width=65};var nameRow=new StackPanel {Orientation=Orientation.Horizontal};nameRow.Children.Add(name);nameRow.Children.Add(add);Row(addGroup,"Library Section:",nameRow,140);
        var pictureGroup=Group(left,"Current Section");var picture=new SmartSectionSketch {Height=166};pictureGroup.Children.Add(picture);
        var pictureActions=new StackPanel {Orientation=Orientation.Horizontal};advanced.Children.Add(pictureActions);
        var changePicture=new Button {Content="Change picture…"};var duplicate=new Button {Content="Duplicate…"};pictureActions.Children.Add(changePicture);pictureActions.Children.Add(duplicate);
        var defined=Group(left,"Defined Sections");var table=new DataGrid {Height=180,RowHeight=18,ColumnHeaderHeight=20,AutoGenerateColumns=false};defined.Children.Add(table);
        foreach(var (header,path,width) in new[]{("Library","Name",70d),("Joist Mod.","ConditionCode",65d),("Bearing","Bearing",65d),("Type","Type",55d)})table.Columns.Add(new DataGridTextColumn {Header=header,Binding=new Binding(path),Width=width});
        var editActions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(editActions,Dock.Bottom);right.Children.Add(editActions);
        var notes=new Button {Content="Notes",MinWidth=75};var save=new Button {Content="Apply",MinWidth=75};editActions.Children.Add(notes);editActions.Children.Add(save);
        var panes=new Grid();panes.ColumnDefinitions.Add(new(){Width=new(260)});panes.ColumnDefinitions.Add(new(){Width=new(150)});panes.ColumnDefinitions.Add(new(){Width=new(120)});right.Children.Add(new GroupBox {Header="Section Detail",Content=panes,Padding=new Thickness(6)});
        var joist=new StackPanel();panes.Children.Add(new GroupBox {Header="Joist",Content=joist,Padding=new Thickness(6)});
        Row(joist,"",new TextBlock {Text="K                        LH"},65);
        TextBox Box()=>new(){Width=72,Margin=new Thickness(0),Padding=new Thickness(3,1,3,1),MinHeight=22};
        var ext=Box();Row(joist,"EXT:",ext);var type=new ComboBox {IsEditable=true,ItemsSource=SmartSections.SeatTypes,Width=72,MinHeight=22};Row(joist,"Type:",type);
        var formulas=new Button {Content="Rules…",Width=72,Margin=new Thickness(0)};Row(joist,"F:",formulas);
        var kbd=Box();var lbd=Box();var kc=Box();var lc=Box();var kh=Box();var lh=Box();
        void Pair(string label,TextBox a,TextBox b){var p=new StackPanel {Orientation=Orientation.Horizontal};a.Margin=new Thickness(0,0,8,0);p.Children.Add(a);p.Children.Add(b);Row(joist,label,p);}
        Pair("BD:",kbd,lbd);Pair("Min. Clear:",kc,lc);Pair("SH:",kh,lh);
        Row(joist,"Type:",new TextBlock{Text="—                 —",Foreground=Brushes.Gray,ToolTip="Hole type codes do not establish bolt/slot geometry."});
        var bcx=Box();Row(joist,"BCX:",bcx);
        var edge=Box();var offset=Box();Row(joist,"Edge:",edge);Row(joist,"Offset:",offset);edge.ToolTip=offset.ToolTip="Recorded section dimensions; no inferred adjustment to cut length.";
        var basis=new TextBlock {TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0)};advanced.Children.Add(basis);
        var reference=new ComboBox {ItemsSource=new[]{"From recorded picture","Reference centerline","Near face — gap","Near face — penetration"},MinHeight=24,ToolTip="Required for this condition: choose the reference used by your entered dimensions."};var referenceRow=Row(pictureGroup,"Reference:",reference);referenceRow.Visibility=Visibility.Collapsed;
        var bearing=new ComboBox {ItemsSource=Enum.GetValues<SupportKind>(),MinHeight=24};var bearingRow=Row(pictureGroup,"Bearing:",bearing);bearingRow.Visibility=Visibility.Collapsed;
        var girder=new StackPanel();var gg=new GroupBox{Header="Girder",Content=girder,Padding=new Thickness(6),Margin=new Thickness(5,0,0,0)};Grid.SetColumn(gg,1);panes.Children.Add(gg);
        var gFields=new Dictionary<string,TextBox>();
        foreach(var label in new[]{"EXT","TH","Type","Side","TH2","BD","Min. Clear","SH","BCX","Edge","Offset"}){var box=new TextBox{Width=64,Margin=new Thickness(0),ToolTip="Entered section value; blank remains unknown."};gFields[label]=box;Row(girder,label+":",box,62);}
        girder.ToolTip="TH / Type / Side / TH2 retain entered values; connection sizing requires explicit engineering data.";
        var rounding=new StackPanel();var rg=new GroupBox{Header="Rounding",Content=rounding,Padding=new Thickness(5),Margin=new Thickness(5,0,0,0)};Grid.SetColumn(rg,2);panes.Children.Add(rg);
        var ruleButtons=new List<Button>();
        foreach(var label in new[]{"EXT:","Min. Clear:","SH:","BCX:"}){var button=new Button {Content="Exact",Width=60,Padding=new Thickness(1)};ruleButtons.Add(button);Row(rounding,label,button,48);}
        SectionRules? rules=null;
        void ShowRules(){var list=new[]{rules?.EXT,rules?.Clear,rules?.SH,rules?.BCX};for(var i=0;i<list.Length;i++){ruleButtons[i].Content=list[i]?.Rounding.ToString()??"Exact";ruleButtons[i].ToolTip=list[i]?.ToString()??"Entered value, exact";}}

        EndDetailTemplate? current=null;SmartSectionCondition? chosen=null;string noteText="";bool loading=false;
        void EditRules(){if(chosen is null)return;var d=new SectionRulesDialog(rules,chosen.HasShoeHole){Owner=this};if(d.ShowDialog()==true){rules=d.Result;ShowRules();Set("Rule changes are a local draft until Apply. Following ends are recalculated atomically.");}}
        formulas.Click+=(_,_)=>EditRules();foreach(var b in ruleButtons)b.Click+=(_,_)=>EditRules();
        void Set(string label)=>status.Text=label;
        void Populate(Guid? id){loading=true;table.ItemsSource=w.EndDetailLibrary.Where(t=>t.IsCurrent).Select(t=>new SectionRow(t)).ToArray();table.SelectedItem=table.Items.Cast<SectionRow>().FirstOrDefault(t=>t.Template.Id==id);loading=false;}
        void Load(EndDetailTemplate t)
        {
            rules=t.SmartSection?.Rules;ShowRules();current=t;chosen=SmartSections.Conditions.FirstOrDefault(c=>c.Code==t.ConditionCode);picture.Condition=chosen;noteText=t.SmartSection?.Notes??t.Description;
            var k=t.SmartSection?.K??t.Detail;var l=t.SmartSection?.LH??t.Detail;ext.Text=k.TopExtension.ToArchitecturalExact();type.Text=k.SeatType??"";
            kbd.Text=k.BearingDepth?.ToArchitecturalExact()??"";lbd.Text=l.BearingDepth?.ToArchitecturalExact()??"";kc.Text=k.Clearance?.ToArchitecturalExact()??"";lc.Text=l.Clearance?.ToArchitecturalExact()??"";kh.Text=k.SeatHole?.ToArchitecturalExact()??"";lh.Text=l.SeatHole?.ToArchitecturalExact()??"";bcx.Text=k.BottomChordExtension?.ToArchitecturalExact()??"";
            joist.IsEnabled=t.SmartSection is not null && chosen?.Girder!=true;girder.IsEnabled=t.SmartSection is not null && chosen?.Girder==true;save.IsEnabled=t.SmartSection is not null;kh.IsEnabled=lh.IsEnabled=chosen?.HasShoeHole==true;
            edge.Text=k.SectionParameters?.Edge?.ToArchitecturalExact()??"";offset.Text=k.SectionParameters?.Offset?.ToArchitecturalExact()??"";
            string L(Length? v)=>v?.ToArchitecturalExact()??"";
            foreach(var item in new Dictionary<string,string>{{"EXT",L(k.TopExtension)},{"TH",L(k.SectionParameters?.TH)},{"Type",k.SectionParameters?.THType??""},{"Side",k.SectionParameters?.Side??""},{"TH2",L(k.SectionParameters?.TH2)},{"BD",L(k.BearingDepth)},{"Min. Clear",L(k.Clearance)},{"SH",L(k.SeatHole)},{"BCX",L(k.BottomChordExtension)},{"Edge",L(k.SectionParameters?.Edge)},{"Offset",L(k.SectionParameters?.Offset)}})gFields[item.Key].Text=item.Value;
            gFields["SH"].IsEnabled=chosen?.HasShoeHole==true;
            /* V32 explicit reference choice for additional conditions. */
            reference.SelectedIndex=t.SmartSection?.Basis is {} rb?(int)rb+1:chosen?.RequiresBasis==true?-1:0;reference.IsEnabled=chosen?.RequiresBasis==true;referenceRow.Visibility=chosen?.RequiresBasis==true?Visibility.Visible:Visibility.Collapsed;
            bearing.SelectedItem=t.ApplicableSupports.FirstOrDefault();bearing.IsEnabled=chosen?.Special==true;bearingRow.Visibility=chosen?.Special==true?Visibility.Visible:Visibility.Collapsed;
            basis.Text=chosen?.RequiresBasis==true?"Choose the dimension reference explicitly. Face gap subtracts distance + EXT; penetration subtracts distance from EXT. SH/BCX add distance. Edge/Offset are recorded without deriving length. Paired pictures do not create another member.":chosen?.FaceReferenced==true?"EXT is the face gap. Enter each assigned end's centerline-to-support-face distance; EXT = −(distance + gap). SH and BCX add that distance.":"EXT, SH and BCX are entered from the reference centerline. Blank values remain unknown.";
            Set(t.SmartSection is null?"Manual template: edit through the end-detail template table.":$"{t.Name} / {t.Revision}. Apply saves a revision and updates following assignments. Picture is schematic; values control.");
        }
        table.SelectionChanged+=(_,_)=>{if(!loading && table.SelectedItem is SectionRow row)Load(row.Template);};
        picker.Click+=(_,_)=>{var d=new SmartSectionSelectionDialog(code.Text){Owner=this};if(d.ShowDialog()==true)code.Text=d.Result!.Code;};
        void Try(Action action){try{action();status.Foreground=Brushes.Black;}catch(Exception ex)when(MainWindow.IsUserError(ex)){status.Foreground=Brushes.Firebrick;Set(ex.Message);}}
        add.Click+=(_,_)=>Try(()=>{ArgumentException.ThrowIfNullOrWhiteSpace(name.Text);var c=SmartSections.Conditions.SingleOrDefault(c=>c.Code==code.Text)??throw new ArgumentException("Choose a section picture first.");if(w.EndDetailLibrary.Any(t=>string.Equals(t.Name,name.Text.Trim(),StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("That library section name already exists.");var value=new EndDetail(new(0));table.SelectedItem=null;Load(new(Guid.NewGuid(),name.Text.Trim(),c.Description,"r1",true,value){ConditionCode=c.Code,ApplicableSupports=[c.Bearing],SmartSection=new(value,value)});Set("New section draft. Enter the required dimensions, then Apply to add it.");});
        EndDetailTemplate ReadDraft()
        {
            if(current is null || chosen is null)throw new ArgumentException("Choose or add a smart section.");
            Length? L(string value)=>string.IsNullOrWhiteSpace(value)?null:Length.Parse(value);
            var k=new EndDetail(Length.Parse(ext.Text),string.IsNullOrWhiteSpace(type.Text)?null:type.Text.Trim(),L(kc.Text),L(kbd.Text),chosen.HasShoeHole?L(kh.Text):null,L(bcx.Text));
            string? S(string v)=>string.IsNullOrWhiteSpace(v)?null:v.Trim();
            SectionParameters? Parameters(Length? e,Length? o,Length? th=null,string? ty=null,string? side=null,Length? th2=null)=>new[]{e,o,th,th2}.All(v=>v is null) && ty is null && side is null?null:new(e,o,th,ty,side,th2);
            k=k with {SectionParameters=Parameters(L(edge.Text),L(offset.Text),current.Detail.SectionParameters?.TH,current.Detail.SectionParameters?.THType,current.Detail.SectionParameters?.Side,current.Detail.SectionParameters?.TH2)};
            var l=k with {Clearance=L(lc.Text),BearingDepth=L(lbd.Text),SeatHole=chosen.HasShoeHole?L(lh.Text):null};
            if(chosen.Girder)
            {
                k=new(Length.Parse(gFields["EXT"].Text),current.Detail.SeatType,L(gFields["Min. Clear"].Text),L(gFields["BD"].Text),chosen.HasShoeHole?L(gFields["SH"].Text):null,L(gFields["BCX"].Text)) {SectionParameters=Parameters(L(gFields["Edge"].Text),L(gFields["Offset"].Text),L(gFields["TH"].Text),S(gFields["Type"].Text),S(gFields["Side"].Text),L(gFields["TH2"].Text))};l=k;
            }
            if(chosen.RequiresBasis && reference.SelectedIndex<1)throw new ArgumentException("Choose the dimension reference for this condition.");
            return current with {Detail=k,ApplicableSupports=[chosen.Special?(SupportKind)(bearing.SelectedItem??throw new ArgumentException("Choose a bearing kind.")):chosen.Bearing],SmartSection=new(k,l){Notes=noteText,Rules=rules,Basis=chosen.RequiresBasis?(SmartSectionBasis)(reference.SelectedIndex-1):null}};
        }
        changePicture.Click+=(_,_)=>Try(()=>{
            if(current?.SmartSection is null)throw new ArgumentException("Choose a smart section first.");
            var d=new SmartSectionSelectionDialog(current.ConditionCode){Owner=this};if(d.ShowDialog()!=true)return;
            Load(SmartSections.ChangePicture(ReadDraft(),d.Result!.Code));
            Set("Picture changed in this draft. Formulas and rounding were reset. Check the reference and dimensions, re-enter any rules, then Apply a revision. Assigned incompatible ends will reject atomically.");
        });
        duplicate.Click+=(_,_)=>Try(()=>{
            var t=ReadDraft();var n=1;while(w.EndDetailLibrary.Any(x=>x.Name==n.ToString()))n++;
            var d=new SectionNameDialog(n.ToString()){Owner=this};if(d.ShowDialog()!=true)return;
            if(w.EndDetailLibrary.Any(x=>string.Equals(x.Name,d.Result,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("That library name already exists.");
            table.SelectedItem=null;Load(SmartSections.Duplicate(t,d.Result));Set("Duplicated into a local draft. Apply saves the independent section; existing assignments retain their original library name.");
        });
        notes.Click+=(_,_)=>{var d=new SectionNotesDialog(noteText){Owner=this};if(d.ShowDialog()==true)noteText=d.Result;};
        save.Click+=(_,_)=>Try(()=>{
            var input=ReadDraft();
            var existing=w.EndDetailLibrary.FirstOrDefault(t=>t.Id==input.Id);var revision="r"+(w.EndDetailLibrary.Count(t=>string.Equals(t.Name,input.Name,StringComparison.OrdinalIgnoreCase))+1);
            while(w.EndDetailLibrary.Any(t=>t.Name==input.Name && t.Revision==revision))revision+="a";
            var next=input with {Id=Guid.NewGuid(),Revision=existing is null?"r1":revision};
            if(existing is null)w.AddEndDetailTemplate(next);else w.ApplyDetailing(w.PreviewEndRevision(existing.Id,next));
            changed();Populate(next.Id);Load(next);Set($"Saved {next.Name} / {next.Revision}. Following assignments and BOM updated; Undo restores this operation.");
        });
        var menu=new ContextMenu();var delete=new MenuItem {Header="Delete unassigned section"};menu.Items.Add(delete);table.ContextMenu=menu;delete.Click+=(_,_)=>Try(()=>{if(table.SelectedItem is not SectionRow row)return;w.RemoveEndDetailTemplate(row.Template.Id);changed();Populate(null);current=null;save.IsEnabled=false;picture.Condition=null;Set("Unassigned section removed. Undo restores it.");});
        save.IsEnabled=false;Populate(selectedId);if(table.SelectedItem is SectionRow selected)Load(selected.Template);else if(table.Items.Count>0)table.SelectedIndex=0;
    }
    private sealed record SectionRow(EndDetailTemplate Template){public string Name=>Template.Name;public string ConditionCode=>Template.ConditionCode;public string Bearing=>string.Join(",",Template.ApplicableSupports);public string Type=>SmartSections.IsGirder(Template)?"Girder":"Joist";}
    private static DockPanel Row(Panel parent,string label,FrameworkElement element,double width=65){var p=new DockPanel {Margin=new Thickness(0,2,0,2)};p.Children.Add(new TextBlock{Text=label,Width=width,VerticalAlignment=VerticalAlignment.Center});p.Children.Add(element);parent.Children.Add(p);return p;}
}
public sealed class SmartSectionSelectionDialog : OperationDialog
{
    public SmartSectionCondition? Result {get;private set;}
    public SmartSectionSelectionDialog(string code):base("Smart Section Selection",600,650)
    {
        var list=new ListBox {Height=510,BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
        var factory=new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.UniformGrid));factory.SetValue(System.Windows.Controls.Primitives.UniformGrid.ColumnsProperty,2);list.ItemsPanel=new ItemsPanelTemplate(factory);
        foreach(var c in SmartSections.Conditions){var item=new ListBoxItem {Tag=c,Padding=new Thickness(1),Margin=new Thickness(1),Content=new SmartSectionSketch {Condition=c,Width=264,Height=166},ToolTip=c.Description};list.Items.Add(item);if(c.Code==code)list.SelectedItem=item;}
        Fields.Children.Add(list);list.ToolTip="Choose a bearing-condition picture. Enter the actual dimensions in the library.";
        Buttons.Children.Clear();Buttons.Children.Add(Accept);Buttons.Children.Add(Cancel);Accept.Content="OK";
        void Choose(){if(list.SelectedItem is ListBoxItem {Tag:SmartSectionCondition c}){Result=c;DialogResult=true;}}
        Accept.Click+=(_,_)=>Choose();list.MouseDoubleClick+=(_,_)=>Choose();Loaded+=(_,_)=>{if(list.SelectedItem is not null)list.ScrollIntoView(list.SelectedItem);};
    }
}
internal sealed class SectionNotesDialog : OperationDialog
{
    public string Result {get;private set;}="";
    public SectionNotesDialog(string value):base("Smart Section Notes",480,320){var text=TextField("Section notes",value);text.AcceptsReturn=true;text.Height=170;text.TextWrapping=TextWrapping.Wrap;Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{if(text.Text.Length>5000)throw new ArgumentException("Use at most 5,000 characters.");Result=text.Text;});}
}

public sealed class AssignedSectionPictureDialog : OperationDialog
{
    public EndDetailTemplate? Result {get;private set;}
    public AssignedSectionPictureDialog(IEnumerable<EndDetailTemplate> templates,Guid? selected):base("Smart Section Selection",600,650)
    {
        var list=new ListBox {Height=510,BorderThickness=new Thickness(0)};
        var factory=new FrameworkElementFactory(typeof(System.Windows.Controls.Primitives.UniformGrid));factory.SetValue(System.Windows.Controls.Primitives.UniformGrid.ColumnsProperty,2);list.ItemsPanel=new ItemsPanelTemplate(factory);
        foreach(var t in templates)
        {
            var tile=new Grid();tile.Children.Add(new SmartSectionSketch {Condition=SmartSections.Conditions.Single(c=>c.Code==t.ConditionCode),Width=264,Height=166});
            tile.Children.Add(new TextBlock {Text="Lib.: "+t.Name+" / "+t.Revision,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(6),Background=Brushes.LightGray});
            var item=new ListBoxItem {Tag=t,Content=tile,Padding=new Thickness(1),Margin=new Thickness(1)};list.Items.Add(item);if(t.Id==selected)list.SelectedItem=item;
        }
        var manual=new ListBoxItem {Content=new TextBlock {Text="Manual values",Width=264,Height=166,TextAlignment=TextAlignment.Center,Padding=new Thickness(10,60,10,10),Background=Brushes.LightGray},Padding=new Thickness(1)};list.Items.Add(manual);if(list.SelectedItem is null)list.SelectedItem=manual;
        Fields.Children.Add(list);Buttons.Children.Clear();Accept.Content="OK";Buttons.Children.Add(Accept);Buttons.Children.Add(Cancel);
        void Choose(){Result=(list.SelectedItem as ListBoxItem)?.Tag as EndDetailTemplate;DialogResult=true;}
        Accept.Click+=(_,_)=>Choose();list.MouseDoubleClick+=(_,_)=>Choose();Loaded+=(_,_)=>{if(list.SelectedItem is not null)list.ScrollIntoView(list.SelectedItem);};
    }
}

internal sealed class SectionNameDialog : OperationDialog
{
    public string Result {get;private set;}="";
    public SectionNameDialog(string value):base("Duplicate Smart Section",460,320){var name=TextField("New library section name",value);Message("Copy the entered values into an independent named section. Apply in the library to save it.");Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{ArgumentException.ThrowIfNullOrWhiteSpace(name.Text);Result=name.Text.Trim();});}
}
