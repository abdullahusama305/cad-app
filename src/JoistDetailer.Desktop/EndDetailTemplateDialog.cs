using System.Collections.Immutable;
using System.Windows;
using System.Windows.Controls;
using JoistDetailer.Core;
using JoistDetailer.Workspace;

namespace JoistDetailer.Desktop;
public sealed class EndDetailTemplateDialog : DetailingOperationDialog
{
    public EndDetailTemplateDialog(EndDetailTemplateDraft draft,bool revisionMode,Action<EndDetailTemplateDraft> apply,
        Func<EndDetailTemplateDraft,DetailingPreview>? preview=null,Action<DetailingPreview>? applyPreview=null)
        : base(revisionMode?"Revise end-detail template":"Add end-detail template",720,850)
    {
        Message("Recorded end values only. Support applicability and condition codes organize your reviewed templates; they do not calculate an end detail.");
        var name=TextField("Template name",draft.Name); name.IsReadOnly=revisionMode;
        var description=TextField("Description / intended condition",draft.Description);
        var revision=TextField("Revision identifier",draft.Revision); var condition=TextField("Condition code",draft.ConditionCode);
        Heading("Applicable support kinds (none selected = unrestricted)");
        var checks=Enum.GetValues<SupportKind>().Select(k=>(Kind:k,Box:Check(k.ToString(),draft.ApplicableSupports.Contains(k)))).ToArray();
        var detail=new EndDetailEditor { DataContext=draft.Detail }; Fields.Children.Add(detail);
        EndDetailTemplateDraft Read()
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name.Text); ArgumentException.ThrowIfNullOrWhiteSpace(description.Text); ArgumentException.ThrowIfNullOrWhiteSpace(revision.Text);
            return new() { SmartSection=draft.SmartSection,Name=name.Text,Description=description.Text,Revision=revision.Text,ConditionCode=condition.Text,ApplicableSupports=checks.Where(c=>c.Box.IsChecked==true).Select(c=>c.Kind).ToImmutableArray(),Detail=draft.Detail };
        }
        if(preview is not null && applyPreview is not null) PreviewOperation(()=>preview(Read()),applyPreview);
        else Accept.Click+=(_,_)=>Commit(()=>apply(Read()));
    }
}
