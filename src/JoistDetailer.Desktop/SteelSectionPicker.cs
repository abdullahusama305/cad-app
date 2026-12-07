using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;

/// <summary>Buffered source-record selection. This dialog cannot change a project.</summary>
public sealed class SteelSectionPicker : OperationDialog
{
    public PublishedMemberRecord? Result { get; private set; }

    public SteelSectionPicker(string current) : base("Section — published steel library",820,650)
    {
        Message("Choose an exact published AISC section. Selection changes the member editor's draft only; press OK in that editor to save. "+ApprovedDesignations.Suitability);
        var search=TextField("Section / filter",current.Trim());
        var table=new DataGrid {AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,Height=260,SelectionMode=DataGridSelectionMode.Single};
        foreach(var column in new[]{("Section","Designation",190d),("Shape family","Category",170d),("Depth (in)","NominalDepthInches",110d)})
            table.Columns.Add(new DataGridTextColumn {Header=column.Item1,Binding=new Binding(column.Item2),Width=column.Item3});
        Fields.Children.Add(table);var properties=Message("");
        // Match the STEEL verification scope exactly; do not include SJI notation-only entries.
        var records=ApprovedDesignations.Records.Where(r=>r.Source.Contains("aisc.org",StringComparison.Ordinal)).ToArray();
        void Details()
        {
            Accept.IsEnabled=table.SelectedItem is PublishedMemberRecord;
            properties.Text=table.SelectedItem is PublishedMemberRecord r
                ? r.Edition+"\n"+r.Source+"\n"+r.SourceRecord+"\n"+(r.Properties.IsEmpty?"Published dimensions: unknown in this record.":string.Join("\n",r.Properties.Select(p=>$"{p.Name}: {p.Value} {p.Unit}")))
                : "No section selected. Clear or edit the filter to browse the published records.";
        }
        void Filter()
        {
            var selected=table.SelectedItem as PublishedMemberRecord;
            var rows=records.Where(r=>r.Designation.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            table.ItemsSource=rows;
            table.SelectedItem=rows.FirstOrDefault(r=>ApprovedDesignations.SameName(r.Designation,search.Text)) ?? rows.FirstOrDefault(r=>r.Id==selected?.Id);
            Details();
        }
        search.TextChanged+=(_,_)=>Filter();table.SelectionChanged+=(_,_)=>Details();
        Accept.Content="Select";Accept.Click+=(_,_)=>Commit(()=>Result=table.SelectedItem as PublishedMemberRecord ?? throw new ArgumentException("Select a published steel section."));
        RegisterName("SectionFilter",search);RegisterName("SectionRecords",table);RegisterName("SelectSection",Accept);RegisterName("CancelSection",Cancel);Filter();
    }

    internal static DockPanel WithBrowse(Window owner,TextBox input,string inputName)
    {
        var row=new DockPanel();var browse=new Button {Content="…",Width=28,MinHeight=23,Margin=new Thickness(4,0,0,0),ToolTip="Browse published steel sections"};
        DockPanel.SetDock(browse,Dock.Right);row.Children.Add(browse);row.Children.Add(input);
        owner.RegisterName(inputName,input);owner.RegisterName(inputName+"Browse",browse);
        browse.Click+=(_,_)=>{var picker=new SteelSectionPicker(input.Text){Owner=owner};if(picker.ShowDialog()==true && picker.Result is {} chosen)input.Text=chosen.Designation;};
        return row;
    }
}
