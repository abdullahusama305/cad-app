using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;

namespace JoistDetailer.Desktop;
public sealed class ElementDisplayEventArgs(Guid id,string plan,bool hide):EventArgs
{public Guid Id {get;}=id;public string Plan {get;}=plan;public bool Hide {get;}=hide;}
public sealed partial class GridPreview
{
    public event EventHandler<ElementDisplayEventArgs>? ElementDisplayRequested;
    private bool ElementVisible(Guid id)=>annotationProject is not {} p||DrawingVisibility.Visible(p,id,modelPlan);
    private void AddVisibilityActions(ContextMenu menu,Guid id)
    {
        if(annotationProject is not {} p||!DrawingVisibility.IsEligible(p,id))return;
        menu.Items.Add(new Separator());
        foreach(var (name,hide) in new[]{("Hide on this level",true),("Display management…",false)})
        {var item=new MenuItem {Header=name};item.Click+=(_,_)=>ElementDisplayRequested?.Invoke(this,new(id,modelPlan??"",hide));menu.Items.Add(item);}
    }
    private bool OpenVisibilityContext(Point at)
    {
        var hit=ModelSupports().Where(s=>s.Kind is SupportKind.Column or SupportKind.ConcreteWall)
            .Select(s=>(Support:s,Distance:SupportScreenDistance(s,at)))
            .Where(x=>x.Distance<=7).OrderBy(x=>x.Distance).FirstOrDefault();
        if(hit.Support is null)return false;
        CancelTransientInteraction();SelectObject(hit.Support.Id,CanvasObjectKind.Support);NotifyModelSelection();
        var menu=new ContextMenu{Cursor=System.Windows.Input.Cursors.Arrow};var properties=new MenuItem {Header="Properties…"};properties.Click+=(_,_)=>EditRequested?.Invoke(this,EventArgs.Empty);menu.Items.Add(properties);AddVisibilityActions(menu,hit.Support.Id);menu.PlacementTarget=this;menu.IsOpen=true;return true;
    }
}
