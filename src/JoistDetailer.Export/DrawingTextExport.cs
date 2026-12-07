using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using System.Collections.Immutable;
using CSMath;
using JoistDetailer.Core;

namespace JoistDetailer.Export;

internal static class DrawingTextExport
{
    internal static MText Emphasized(string text,XYZ point,double height,decimal rotation,TextStyle font,ImmutableArray<DraftTextRange> ranges)
    {
        static string Literal(string value)=>value.Replace("\\","\\\\").Replace("{","\\{").Replace("}","\\}").Replace("%","\\U+0025").Replace("\r\n","\n").Replace('\r','\n').Replace("\n","\\P");
        var result=new System.Text.StringBuilder();var offset=0;
        foreach(var range in ranges.OrderBy(r=>r.Start))
        {
            if(range.Start<offset || range.Length<=0 || range.Start>text.Length-range.Length)throw new ArgumentException("Invalid generated label emphasis range.");
            result.Append(Literal(text[offset..range.Start])).Append("{\\fArial|b1|i0;").Append(Literal(text.Substring(range.Start,range.Length))).Append('}');offset=range.Start+range.Length;
        }
        result.Append(Literal(text[offset..]));var angle=(double)rotation*Math.PI/180;
        return new MText {Value=result.ToString(),InsertPoint=point,Height=height,RectangleWidth=0,Style=font,
            AttachmentPoint=AttachmentPointType.BottomLeft,AlignmentPoint=new(Math.Cos(angle),Math.Sin(angle),0)};
    }
    // The CAD library reports MTEXT insertion points only. Use a conservative envelope
    // for sheet fitting; the native entity still has its exact height/rotation and no wrapping.
    internal static IEnumerable<XYZ> Envelope(DraftLabel label,Func<Length,double> convert)
    {
        var style=label.Style!;var height=convert(style.Height);
        var rows=label.Text.Replace("\r\n","\n").Replace('\r','\n').Replace("\t","    ").Split('\n');
        var width=rows.Max(r=>r.Length)*height*1.6;var depth=rows.Length*height*1.9;
        var justify=(int)style.Justification;var left=-width*(justify%3)/2;var top=depth*(justify/3)/2;
        var angle=(double)label.RotationDegrees*Math.PI/180;
        foreach(var x in new[]{left-height,left+width+height})
        foreach(var y in new[]{top+height,top-depth-height})
            yield return new(convert(label.At.X)+x*Math.Cos(angle)-y*Math.Sin(angle),convert(label.At.Y)+x*Math.Sin(angle)+y*Math.Cos(angle),0);
    }
    internal static MText Create(CadDocument doc,DraftLabel label,XYZ point,double height)
    {
        var style=label.Style!;
        var key=$"JD_NOTE_{Array.IndexOf(DrawingTextStyle.Fonts,style.Font)}_{(style.Bold?1:0)}{(style.Italic?1:0)}";
        if(!doc.TextStyles.TryGetValue(key,out var font))
        {
            var file=style.Font switch {"Arial Narrow"=>style.Bold?(style.Italic?"arialnbi.ttf":"arialnb.ttf"):(style.Italic?"arialni.ttf":"arialn.ttf"),
                "Courier New"=>style.Bold?(style.Italic?"courbi.ttf":"courbd.ttf"):(style.Italic?"couri.ttf":"cour.ttf"),
                "Times New Roman"=>style.Bold?(style.Italic?"timesbi.ttf":"timesbd.ttf"):(style.Italic?"timesi.ttf":"times.ttf"),
                _=>style.Bold?(style.Italic?"arialbi.ttf":"arialbd.ttf"):(style.Italic?"ariali.ttf":"arial.ttf")};
            font=new TextStyle(key) {Filename=file,TrueType=(style.Bold?FontFlags.Bold:FontFlags.Regular)|(style.Italic?FontFlags.Italic:FontFlags.Regular)};doc.TextStyles.Add(font);
        }
        // User text is literal. Only the application introduces MTEXT formatting controls.
        var value=label.Text.Replace("\r\n","\n").Replace('\r','\n').Replace("\\","\\\\").Replace("{","\\{").Replace("}","\\}").Replace("%","\\U+0025").Replace("\t","    ").Replace("\n","\\P");
        if(style.Underline)value="\\L"+value+"\\l";
        var angle=(double)label.RotationDegrees*Math.PI/180;
        return new MText {Value=value,InsertPoint=point,Height=height,RectangleWidth=0,Style=font,
            AttachmentPoint=(AttachmentPointType)((int)style.Justification+1),AlignmentPoint=new(Math.Cos(angle),Math.Sin(angle),0)};
    }
}
