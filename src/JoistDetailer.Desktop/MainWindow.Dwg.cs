using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using JoistDetailer.Export;
using Microsoft.Win32;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void TransferDwg(object sender,RoutedEventArgs e) => TryAction(()=>new DwgTransferDialog(workspace.Project,PreferredDwgVersion) {Owner=this}.ShowDialog());

    private void ExportNativeDwg(object sender,RoutedEventArgs e) => TryAction(() =>
    {
        var project = workspace.Project;
        var optionsDialog = new DwgExportDialog(project,PlacementPlanFilter.SelectedItem as string,SelectedReferenceSystem?.Id,PreferredDwgVersion) { Owner = this };
        if (optionsDialog.ShowDialog() != true || optionsDialog.Options is not { } options) return;
        var invalid = Path.GetInvalidFileNameChars();
        var name = new string((project.ProjectName+"-"+(options.PlanId ?? "Grids")).Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        if (name.Length > 150) name = name[..150];
        var file = new SaveFileDialog { Filter = "AutoCAD drawing (*.dwg)|*.dwg",DefaultExt = ".dwg",AddExtension = true,
            OverwritePrompt = true,FileName = name+".dwg" };
        if (file.ShowDialog(this) != true) return;
        var report = DwgExporter.Save(file.FileName,project,options);
        Status.Text = $"DWG saved: {report.PlacedJoists} joists, {report.Supports} supports, {report.Dimensions} dimensions. {file.FileName}";
        if (report.Warnings.Length > 0)
            MessageBox.Show(this,"DWG saved.\n\n"+string.Join("\n",report.Warnings),"DWG export report",MessageBoxButton.OK,MessageBoxImage.Information);
        if (optionsDialog.OpenAfterExport)
        {
            try { Process.Start(new ProcessStartInfo(file.FileName) { UseShellExecute = true }); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
            { MessageBox.Show(this,$"The DWG was saved, but could not be opened automatically. Open it from AutoCAD.\n\n{file.FileName}\n\n{ex.Message}","DWG saved",MessageBoxButton.OK,MessageBoxImage.Information); }
        }
    });
}
