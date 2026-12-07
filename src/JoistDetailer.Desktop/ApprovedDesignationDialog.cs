using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;
using JoistDetailer.Workspace;
namespace JoistDetailer.Desktop;
public static class DesignationConfirmation
{
    public static DesignationEvidence? Check(Window owner,string designation,string category,DesignationEvidence? old)
    {
        if(ApprovedDesignations.Current(old,designation,category)) return old;
        var result=ApprovedDesignations.Lookup(designation,category);
        if(result.Status==ReferenceVerificationStatus.Verified) return ApprovedDesignations.CheckAssignment(designation,category,old);
        if(MessageBox.Show(owner,result.Message+"\n\nRetain this exact entry as UNVERIFIED / NONSTANDARD? It will remain flagged in drawings and exports.","Unverified designation",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return null;
        return ApprovedDesignations.Retain(designation,category,"Explicit user confirmation in member editor; project engineering review required.");
    }
}
public sealed class ApprovedDesignationDialog : OperationDialog
{
    public ApprovedDesignationDialog(ProjectWorkspace w,Guid[] selected,Action changed) : base("Approved designation library",1000,850)
    {
        Message("Published AISC and SJI 45th Edition records. Input and search ignore letter case; assignment uses the library's standard spelling. Full names, load notation and suffixes are preserved. "+ApprovedDesignations.Suitability);
        var categories=new[]{"All","K","KCS","LH","DLH","GIRDER","STEEL"};
        var category=Choice("Member category",categories.Cast<object>().ToArray());var search=TextField("Search exact designation or prefix","");
        var table=new DataGrid {AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,Height=280,SelectionMode=DataGridSelectionMode.Single};
        foreach(var col in new[]{("Exact designation","Designation",200d),("Category","Category",110d),("Series","Series",90d),("Nominal depth (in)","NominalDepthInches",140d),("Checked","CheckedOn",110d)})
            table.Columns.Add(new DataGridTextColumn {Header=col.Item1,Binding=new Binding(col.Item2),Width=col.Item3});
        Fields.Children.Add(table);var details=Message("");var lookup=Message("");
        void Refresh()
        {
            var cat=categories[category.SelectedIndex];var query=search.Text;
            table.ItemsSource=ApprovedDesignations.Records.Where(r=>(cat=="All" || cat=="STEEL" && r.Category.StartsWith("AISC ") || r.Category==cat) && r.Designation.Contains(query.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            lookup.Text=cat=="GIRDER"?"Girders use project-specific panel/load designations. No finite standard designation list is inferred from notation rules; manufacturer design remains required.":query.Length==0?"Select a source record.":ApprovedDesignations.Lookup(query,cat=="All"?(ApprovedDesignations.Records.FirstOrDefault(r=>ApprovedDesignations.SameName(r.Designation,query))?.Category is {} exact?(exact.StartsWith("AISC ")?"STEEL":exact):ApprovedDesignations.JoistCategory(query)):cat).Message;
        }
        table.SelectionChanged+=(_,_)=>{if(table.SelectedItem is not PublishedMemberRecord r)return;details.Text="VERIFIED — exact reference record\n"+r.Edition+"\n"+r.Source+"\n"+r.SourceRecord+"\nSource SHA-256: "+r.SourceSha256+"\n"+(r.Properties.IsEmpty?"Dimensions, weight and capacity: unknown in this index; consult the cited source.":string.Join("\n",r.Properties.Select(p=>$"{p.Name}: {p.Value} {p.Unit} — {p.Origin}; {p.SourceRecord}")))+"\n"+ApprovedDesignations.Suitability;};
        search.TextChanged+=(_,_)=>Refresh();category.SelectionChanged+=(_,_)=>Refresh();Refresh();
        var verify=new Button {Content="Verify existing project designations against library"};Fields.Children.Add(verify);
        verify.Click+=(_,_)=>{try{var count=w.VerifyProjectDesignations();changed();lookup.Text=$"Verified {count} exact matches. Unmatched entries remain unverified; review the Designation Audit export.";}catch(Exception e)when(MainWindow.IsUserError(e)){Error.Text=e.Message;}};
        Accept.Content="Assign selected record";Accept.IsEnabled=selected.Length>0;
        Accept.Click+=(_,_)=>Commit(()=>{var r=table.SelectedItem as PublishedMemberRecord ?? throw new ArgumentException("Select a published record.");w.AssignApprovedDesignation(selected,r);changed();});
    }
}
public partial class MainWindow
{
    private void OpenApprovedDesignations(object sender,RoutedEventArgs e)=>new ApprovedDesignationDialog(workspace,SelectedModelIds(),()=>Refresh("Designation provenance updated; project suitability remains separate.")){Owner=this}.ShowDialog();
}
