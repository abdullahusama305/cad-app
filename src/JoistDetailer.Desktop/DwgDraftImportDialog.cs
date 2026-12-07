using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Export;
using JoistDetailer.Workspace;
using Microsoft.Win32;

namespace JoistDetailer.Desktop;

public sealed class DwgDraftImportDialog : OperationDialog
{
    public DwgDraftImportDialog(ProjectWorkspace workspace,string currentPlan):base("Import — native DWG drafting objects",820,940)
    {
        DwgDraftImportPreview? preview=null;DetailingPreview? transaction=null;
        var file=TextField("DWG file","");file.IsReadOnly=true;var browse=new Button {Content="Browse DWG…",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(browse);
        var plan=TextField("Destination plan",currentPlan);var units=TextField("Inches per source unit (blank = DWG INSUNITS)","");
        var x=TextField("Insertion X (inches)","0");var y=TextField("Insertion Y (inches)","0");var rotation=TextField("Rotation (degrees)","0");var scale=TextField("Additional scale", "1");var hidden=new CheckBox {Content="Include objects on hidden layers",Margin=new Thickness(0,6,0,6)};Fields.Children.Add(hidden);
        Message("Imports 2D lines, circles, axis-aligned full ellipses, straight polylines, text and supported static blocks as editable drafting objects. It does not create joists or supports. Arcs, curved polylines, 3D geometry, dimensions, attributed/dynamic blocks and external references are listed as omissions.");
        var previewButton=new Button {Content="Preview import",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(previewButton);
        var report=new TextBox {IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=110,MaxHeight=220,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Fields.Children.Add(report);
        var drawing=new GridPreview {Height=240,IsHitTestVisible=false,Settings=workspace.Settings};Fields.Children.Add(drawing);
        var acknowledge=new CheckBox {Content="I reviewed the omissions and style conversions above",Margin=new Thickness(0,8,0,8)};Fields.Children.Add(acknowledge);
        var saveReport=new Button {Content="Save import report…",HorizontalAlignment=HorizontalAlignment.Left};Fields.Children.Add(saveReport);
        decimal Number(TextBox t)=>decimal.Parse(t.Text,NumberStyles.Number,CultureInfo.InvariantCulture);
        DwgDraftImportOptions Options()=>new(plan.Text){X=Number(x),Y=Number(y),RotationDegrees=Number(rotation),Scale=Number(scale),InchesPerUnit=string.IsNullOrWhiteSpace(units.Text)?null:Number(units),IncludeHidden=hidden.IsChecked==true};
        void Clear(){preview=null;transaction=null;acknowledge.IsChecked=false;Accept.IsEnabled=false;report.Text="Inputs changed. Preview the DWG before importing.";}
        foreach(var box in new[]{file,plan,units,x,y,rotation,scale})box.TextChanged+=(_,_)=>Clear();hidden.Checked+=(_,_)=>Clear();hidden.Unchecked+=(_,_)=>Clear();
        browse.Click+=(_,_)=>{var open=new OpenFileDialog {Filter="Native DWG (*.dwg)|*.dwg"};if(open.ShowDialog(this)==true)file.Text=open.FileName;};
        previewButton.Click+=(_,_)=>{try {Clear();var result=DwgDraftImporter.Preview(file.Text,Options());report.Text=result.Summary;preview=result;
            if(!result.Annotations.IsEmpty){transaction=workspace.PreviewDrawingImport(result.Annotations);drawing.SetModel([],[],result.Options.Plan);drawing.SetAnnotations(new(ProjectSnapshot.CurrentSchemaVersion,"DWG import preview",[]){Settings=workspace.Settings,Annotations=result.Annotations});drawing.ZoomExtents();Accept.IsEnabled=true;}Error.Text="";
        }catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};
        saveReport.Click+=(_,_)=>{try {if(preview is null)throw new InvalidOperationException("Preview the DWG first.");var save=new SaveFileDialog {Filter="Import report (*.json)|*.json",FileName="DWG-import-report.json"};if(save.ShowDialog(this)!=true)return;File.WriteAllText(save.FileName,JsonSerializer.Serialize(new{preview.File,preview.Sha256,preview.SourceUnits,preview.InchesPerUnit,preview.Options,preview.SourceEntityCount,ImportedObjectCount=preview.Annotations.Length,preview.HiddenEntityCount,preview.Omissions,preview.Warnings},new JsonSerializerOptions {WriteIndented=true}));}catch(Exception ex)when(MainWindow.IsUserError(ex)){Error.Text=ex.Message;}};
        Accept.Content="Import drawing objects";Accept.IsEnabled=false;Accept.Click+=(_,_)=>Commit(()=>{if(preview is null||transaction is null)throw new InvalidOperationException("Preview the DWG first.");_=preview.Accept(acknowledge.IsChecked==true);workspace.ApplyDetailing(transaction);});
    }
}
