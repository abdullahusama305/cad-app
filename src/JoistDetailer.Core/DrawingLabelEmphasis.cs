namespace JoistDetailer.Core;

/// <summary>Typography observed on the supplied erection sheets; never changes piece identity.</summary>
public static class DrawingLabelEmphasis
{
    public static int MemberPrefix(MemberLabel style,string mark,string text)=>
        style.ShowMark && mark.Length>0 && text.StartsWith(mark,StringComparison.Ordinal)
            && (text.Length==mark.Length || char.IsWhiteSpace(text[mark.Length])) ? mark.Length : 0;
}
public sealed record DraftTextRange(int Start,int Length);
