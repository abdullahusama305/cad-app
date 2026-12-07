using System.Windows;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed class SectionParametersDialog : OperationDialog
{
    public SectionParametersDialog(SectionParameters? original,Action<SectionParameters?> commit):base("Recorded section parameters",480,590)
    {
        Message("Entered Edge / Offset / TH fields are retained in marks and output. They do not automatically derive extensions, connection geometry or capacity. Blank means unknown.");
        var edge=TextField("Edge",original?.Edge?.ToArchitecturalExact()??"");var offset=TextField("Offset (signed)",original?.Offset?.ToArchitecturalExact()??"");
        var th=TextField("TH",original?.TH?.ToArchitecturalExact()??"");var type=TextField("TH Type",original?.THType??"");var side=TextField("Side",original?.Side??"");var th2=TextField("TH2",original?.TH2?.ToArchitecturalExact()??"");
        Accept.Click+=(_,_)=>Commit(()=>{
            Length? L(string v)=>string.IsNullOrWhiteSpace(v)?null:Length.Parse(v);string? S(string v)=>string.IsNullOrWhiteSpace(v)?null:v.Trim();
            var value=new SectionParameters(L(edge.Text),L(offset.Text),L(th.Text),S(type.Text),S(side.Text),L(th2.Text));value.Validate();commit(value==new SectionParameters()?null:value);
        });
    }
}
