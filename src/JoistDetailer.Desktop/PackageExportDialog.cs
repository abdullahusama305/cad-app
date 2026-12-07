using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Export;
using Microsoft.Win32;
namespace JoistDetailer.Desktop;
public sealed class PackageExportDialog : OperationDialog
{
    private bool busy;
    private CancellationTokenSource? cancellation;
    public string? ExportedPath {get;private set;}
    public PackageExportDialog(ProjectSnapshot project,DwgFileVersion preferredVersion=DwgFileVersion.AutoCad2013) : base("Export complete drawing package",1050,720)
    {
        Message("Export every plan as a native DWG with its saved sheet/reference settings, plus one complete-project Excel BOM, source project and SHA256 manifest. Choose a new folder; existing packages are never replaced. Configure Plans and sheets before previewing.");
        var version=Choice("DWG format",new object[] {"AutoCAD 2013","AutoCAD 2018"},preferredVersion==DwgFileVersion.AutoCad2018?1:0);
        var preview=new Button {Content="Check all plans",HorizontalAlignment=HorizontalAlignment.Left}; Fields.Children.Add(preview);
        var grid=new DataGrid {IsReadOnly=true,AutoGenerateColumns=true,Height=310}; Fields.Children.Add(grid); var status=Message("Check all plans before exporting.");
        var cancel=new Button {Content="Cancel export",IsEnabled=false,HorizontalAlignment=HorizontalAlignment.Left}; Fields.Children.Add(cancel); cancel.Click+=(_,_)=>cancellation?.Cancel();
        PackagePreview? prepared=null; Accept.Content="Choose parent folder and export…"; Accept.IsEnabled=false;
        version.SelectionChanged+=(_,_)=> {prepared=null; Accept.IsEnabled=false; status.Text="Format changed. Check all plans again.";};
        void Busy(bool value) {busy=value; preview.IsEnabled=version.IsEnabled=!value; cancel.IsEnabled=value; Accept.IsEnabled=!value && prepared?.CanExport==true;}
        preview.Click+=async (_,_)=>
        {
            Busy(true); cancel.IsEnabled=false; Error.Text=""; var format=version.SelectedIndex==0?DwgFileVersion.AutoCad2013:DwgFileVersion.AutoCad2018;
            try
            {
                prepared=await Task.Run(()=>DeliverablePackage.Preview(project,format));
                grid.ItemsSource=prepared.Sheets.Select(s=>new {s.Plan,s.FileName,Joists=s.Report?.PlacedJoists,Pending=s.Report?.PendingMarks,Scale=s.Report?.ScaleDenominator,Ready=s.Report?.CanExport==true && s.Error.Length==0,
                    Status=s.Error.Length>0?s.Error:string.Join("; ",s.Report?.Warnings ?? [])}).ToArray();
                status.Text=prepared.CanExport?"All plans are ready for export. This is drafting preflight, not engineering approval.":string.Join("\n",prepared.Errors)+"\nResolve the sheet issues listed above before export.";
            }
            catch(Exception ex) when(MainWindow.IsUserError(ex)) {prepared=null; Error.Text=ex.Message;}
            finally {Busy(false);}
        };
        Accept.Click+=async (_,_)=>
        {
            if(prepared is null || !prepared.CanExport) return;
            var picker=new OpenFolderDialog {Title="Choose parent directory for a new drawing package"}; if(picker.ShowDialog(this)!=true) return;
            var target=Path.Combine(picker.FolderName,"Joist-Package-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Busy(true); Error.Text=""; cancellation=new CancellationTokenSource();
            try
            {
                var snapshot=prepared; var progress=new Progress<string>(message=>status.Text=message);
                await Task.Run(()=>DeliverablePackage.Save(target,snapshot,cancellation.Token,progress));
                ExportedPath=target; Busy(false); DialogResult=true;
            }
            catch(OperationCanceledException) {status.Text="Export canceled. No package was created.";}
            catch(Exception ex) when(MainWindow.IsUserError(ex)) {Error.Text=ex.Message;}
            finally {cancellation.Dispose(); cancellation=null; Busy(false);}
        };
        Closing+=(_,e)=> {if(busy) {e.Cancel=true; cancellation?.Cancel(); status.Text="Finishing the current file, then canceling…";}};
    }
}
