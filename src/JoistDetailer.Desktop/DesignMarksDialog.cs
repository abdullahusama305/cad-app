using System.Collections.Immutable;
using System.Windows.Controls;
using System.Windows.Data;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;

public sealed class DesignMarksDialog : OperationDialog
{
    public ProjectSnapshot? Result {get;private set;}
    public sealed class Row(Guid id,string kind,string plan,string mark,string designation,string? design)
    {
        public Guid Id {get;}=id;public string Kind {get;}=kind;public string Plan {get;}=plan;public string Mark {get;}=mark;public string Designation {get;}=designation;public string DesignMark {get;set;}=design??"";
    }
    public DesignMarksDialog(ProjectSnapshot source):base("Design marks",780,540)
    {
        Message("Enter the design label supplied for each joist or girder. Use design marks applies these labels after checking piece identity, retained marks and issued revisions. Empty labels require automatic numbering. Changes stay in the piecemarker preview until Apply marks.");
        var rows=source.Joists.Select(j=>new Row(j.Id,"Joist",j.PlanId,j.PieceMark,j.Definition.Designation,j.DesignMark)).Concat(source.Supports.Where(s=>s.Kind==SupportKind.JoistGirder).Select(s=>new Row(s.Id,"Girder",s.PlanId,s.GirderMark?.PieceMark??s.Name,s.Section??"",s.DesignMark))).ToArray();
        var table=new DataGrid {ItemsSource=rows,Height=345,AutoGenerateColumns=false,IsReadOnly=false,CanUserAddRows=false,CanUserDeleteRows=false};
        foreach(var (name,width) in new[]{("Kind",60d),("Plan",115d),("Mark",85d),("Designation",140d),("DesignMark",180d)})table.Columns.Add(new DataGridTextColumn {Header=name=="DesignMark"?"Design mark":name,Binding=new Binding(name){UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged},Width=width,IsReadOnly=name!="DesignMark"});
        Fields.Children.Add(table);Accept.Content="Use in preview";
        Accept.Click+=(_,_)=>Commit(()=>{
            if(!table.CommitEdit(DataGridEditingUnit.Cell,true) || !table.CommitEdit(DataGridEditingUnit.Row,true))throw new ArgumentException("Finish editing the design mark.");
            var labels=rows.ToDictionary(r=>r.Id,r=>string.IsNullOrWhiteSpace(r.DesignMark)?null:r.DesignMark.Trim());foreach(var label in labels.Values)DesignMarks.ValidateLabel(label);
            var p=source with {Joists=source.Joists.Select(j=>j with {DesignMark=labels[j.Id]}).ToImmutableArray(),Supports=source.Supports.Select(s=>labels.TryGetValue(s.Id,out var label)?s with {DesignMark=label}:s).ToImmutableArray()};p.Validate();Result=p;
        });
    }
}
