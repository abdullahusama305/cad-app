using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;
using JoistDetailer.Export;
using Microsoft.Win32;
namespace JoistDetailer.Desktop;

public sealed class DwgTemplateDialog : OperationDialog
{
    private readonly TextBox file,units,left,right,bottom,top,x,y;
    private readonly ComboBox block;
    private readonly DataGrid attributes=new() {Height=190,IsReadOnly=false,AutoGenerateColumns=false,CanUserAddRows=false};
    private readonly ObservableCollection<AttributeRow> rows=[];
    private readonly ProjectSnapshot project;
    public DwgTemplateSelection? Selection {get;private set;}
    public DwgTemplateDialog(ProjectSnapshot project,DwgTemplateSelection? current=null,string? plan=null) :base("Default Title Block — DWG template",700,790)
    {
        this.project=project;
        file=TextField("Template File",current?.File ?? "");file.IsReadOnly=true;
        var browse=new Button {Content="Browse DWG…",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(browse);
        block=Choice("Title Block Name",[]);
        units=TextField("Inches per template unit (blank = recorded DWG units)",current?.InchesPerUnit?.ToString(CultureInfo.InvariantCulture) ?? "");
        x=TextField("Paper offset X (inches)",N(current?.OffsetX ?? 0));y=TextField("Paper offset Y (inches)",N(current?.OffsetY ?? 0));
        var margins=new System.Windows.Controls.Primitives.UniformGrid {Columns=4}; Fields.Children.Add(new TextBlock {Text="Viewport margins in paper inches — left / right / bottom / top"});Fields.Children.Add(margins);
        TextBox Margin(decimal value) {var t=new TextBox {Text=N(value)};margins.Children.Add(t);return t;}
        left=Margin(current?.LeftMargin ?? .5m);right=Margin(current?.RightMargin ?? .5m);bottom=Margin(current?.BottomMargin ?? 1.5m);top=Margin(current?.TopMargin ?? .5m);
        Message("Static native blocks preserve their geometry. Set margins to leave room for the title strip. Unknown attributes retain their template defaults unless you check Override. Known tags use project/sheet information automatically.");
        attributes.Columns.Add(new DataGridTextColumn {Header="Tag",Binding=new Binding("Tag"),IsReadOnly=true,Width=150});
        attributes.Columns.Add(new DataGridCheckBoxColumn {Header="Override",Binding=new Binding("Override"),Width=75});
        attributes.Columns.Add(new DataGridTextColumn {Header="Value",Binding=new Binding("Value"),Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
        attributes.ItemsSource=rows;Fields.Children.Add(attributes);
        Message("Transfer page, sheet, revision, status and date controls take precedence over the corresponding standard tags. Other custom tags can be entered here.");
        var automatic=DwgTemplates.Values(project,plan);
        void Tags()
        {
            var kept=rows.ToDictionary(r=>r.Tag,StringComparer.OrdinalIgnoreCase);rows.Clear();
            if(block.SelectedItem is not DwgTemplateBlock selected) return;
            foreach(var tag in selected.Tags)
            {
                if(kept.TryGetValue(tag,out var existing)) rows.Add(existing);
                else {var custom=current?.Attributes.FirstOrDefault(k=>string.Equals(k.Key,tag,StringComparison.OrdinalIgnoreCase));
                    rows.Add(new() {Tag=tag,Override=custom?.Key is not null,Value=custom?.Value ?? automatic.GetValueOrDefault(tag,"")});}
            }
        }
        block.DisplayMemberPath="Name";block.SelectionChanged+=(_,_)=>Tags();
        void Load(string path,string? selected=null)
        {
            var info=DwgTemplates.Inspect(path);file.Text=path;block.ItemsSource=info.Blocks;
            block.SelectedItem=info.Blocks.FirstOrDefault(b=>b.Name==selected) ?? info.Blocks.FirstOrDefault();
            if(info.Blocks.IsEmpty) throw new ArgumentException("This DWG has no named title blocks.");
        }
        browse.Click+=(_,_)=>{
            var picker=new OpenFileDialog {Filter="Native DWG template|*.dwg"};if(picker.ShowDialog(this)!=true)return;
            try {Load(picker.FileName);Error.Text="";}catch(Exception ex) when(MainWindow.IsUserError(ex)) {Error.Text=ex.Message;}
        };
        Accept.Content="Use title block";
        Accept.Click+=(_,_)=>Commit(()=>{
            attributes.CommitEdit(DataGridEditingUnit.Cell,true);attributes.CommitEdit(DataGridEditingUnit.Row,true);
            if(block.SelectedItem is not DwgTemplateBlock selected)throw new ArgumentException("Choose a DWG template and named title block.");
            Selection=new(file.Text,selected.Name) {InchesPerUnit=string.IsNullOrWhiteSpace(units.Text)?null:Read(units),OffsetX=Read(x),OffsetY=Read(y),LeftMargin=Read(left),RightMargin=Read(right),BottomMargin=Read(bottom),TopMargin=Read(top),Attributes=rows.Where(r=>r.Override).ToDictionary(r=>r.Tag,r=>r.Value,StringComparer.OrdinalIgnoreCase)};
        });
        if(current is not null) {try {Load(current.File,current.Block);}catch(Exception ex) when(MainWindow.IsUserError(ex)) {Error.Text=ex.Message;}}
    }
    private static string N(decimal n)=>n.ToString(CultureInfo.InvariantCulture);
    private static decimal Read(TextBox t)=>decimal.Parse(t.Text,CultureInfo.InvariantCulture);
    private sealed class AttributeRow {public string Tag {get;set;}="";public bool Override {get;set;}public string Value {get;set;}="";}
}
