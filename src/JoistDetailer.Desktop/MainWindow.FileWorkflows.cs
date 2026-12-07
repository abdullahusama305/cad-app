using System.Windows;
using Microsoft.Win32;
using JoistDetailer.Export;

namespace JoistDetailer.Desktop;

public partial class MainWindow
{
    private void OpenDocumentProperties(object sender,RoutedEventArgs e)=>new DocumentPropertiesDialog(workspace,typeof(MainWindow).Assembly.GetName().Version?.ToString(3)??"Unknown"){Owner=this}.ShowDialog();
    private void ExportSelectedExcelLists(object sender,RoutedEventArgs e)
    {
        var options=new ExcelListExportDialog(workspace.Project){Owner=this};if(options.ShowDialog()!=true||options.Result is null)return;
        var save=new SaveFileDialog {Filter="Excel workbook (*.xlsx)|*.xlsx",DefaultExt=".xlsx",AddExtension=true,FileName="Selected-joist-lists.xlsx"};if(save.ShowDialog(this)!=true)return;
        TryAction(()=>{ExcelListExporter.Save(save.FileName,workspace.Project,options.Result);Status.Text="Selected joist lists saved. Division order, quantities, notes and units follow the reviewed selection.";});
    }
    private void ImportNativeDwg(object sender,RoutedEventArgs e)
    {
        var dialog=new DwgDraftImportDialog(workspace,PlacementPlanFilter.SelectedItem as string??"plan_1"){Owner=this};if(dialog.ShowDialog()==true)Refresh("DWG drafting objects imported in one undoable transaction. See the import preview for omitted entities and converted styles.");
    }
}
