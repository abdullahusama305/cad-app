using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
namespace JoistDetailer.Desktop;
public sealed class SectionRulesDialog : OperationDialog
{
    public SectionRules? Result {get;private set;}
    public SectionRulesDialog(SectionRules? original,bool hasHole):base("Section formulas and rounding",650,730)
    {
        Message("Optional formulas use raw decimal inches: EXT, C, SH, BCX, BD, FACE, EDGE, OFFSET, TH, TH2. Use + - * / and parentheses, for example EXT + OFFSET. Missing values reject the assignment. Formulas run before the selected face conversion; rounding runs after it. Each formula reads the original inputs, not other formula results.");
        Message("Exact preserves dimensions. Nearest uses half away from zero. Up is toward +infinity; Down toward -infinity, including negative extensions. These are explicit project rules, not recovered manufacturer defaults.");
        var readers=new List<Func<SectionValueRule?>>();
        foreach(var (name,rule) in new[]{("EXT",original?.EXT),("Min. Clear",original?.Clear),("SH",original?.SH),("BCX",original?.BCX)})
        {
            Heading(name);var formula=TextField("Formula (blank uses entered value)",rule?.Formula??"");
            var mode=Choice("Rounding",Enum.GetValues<SectionRounding>().Cast<object>().ToArray(),(int)(rule?.Rounding??SectionRounding.Exact));
            var increment=TextField("Increment, e.g. 1/8\"",rule?.Increment?.ToArchitecturalExact()??"");
            var enabled=name!="SH" || hasHole;formula.IsEnabled=mode.IsEnabled=enabled;
            void State()=>increment.IsEnabled=enabled && mode.SelectedItem is SectionRounding r && r!=SectionRounding.Exact;
            mode.SelectionChanged+=(_,_)=>State();State();
            readers.Add(()=>{
                if(!enabled)return null;var rounding=(SectionRounding)mode.SelectedItem;
                var f=string.IsNullOrWhiteSpace(formula.Text)?null:formula.Text.Trim();
                if(f is null && rounding==SectionRounding.Exact)return null;
                var result=new SectionValueRule(f,rounding,rounding==SectionRounding.Exact?null:Length.Parse(increment.Text));result.Validate();return result;
            });
        }
        Accept.Content="OK";Accept.Click+=(_,_)=>Commit(()=>{var r=readers.Select(f=>f()).ToArray();Result=r.All(x=>x is null)?null:new(r[0],r[1],r[2],r[3]);Result?.Validate(hasHole);});
    }
}
