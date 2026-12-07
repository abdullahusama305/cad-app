using System.Text.Json;
using JoistDetailer.Core;

namespace JoistDetailer.Workspace;

public static class DrawingClipboard
{
    public const string Format = "JoistDetailer.Drawing.v1";
    private sealed record Packet(int Version,DrawingAnnotation Item);
    public static bool CanCopy(DrawingAnnotation item) => item.Kind==AnnotationKind.Note || item.IsDraftPrimitive || item.Kind==AnnotationKind.ManualDeckLabel && item.DeckLabel is {BundleId:null};
    public static string Encode(DrawingAnnotation item)
    {
        if(!CanCopy(item)) throw new ArgumentException("Select drawing text, an independent deck label, a line, rectangle, ellipse or point to copy.");
        return JsonSerializer.Serialize(new Packet(1,item));
    }
    public static DrawingAnnotation Decode(string json)
    {
        if(json.Length>100000) throw new ArgumentException("The drawing clipboard is too large.");
        var packet=JsonSerializer.Deserialize<Packet>(json) ?? throw new ArgumentException("Empty drawing clipboard.");
        if(packet.Version!=1 || packet.Item is null || !CanCopy(packet.Item) || packet.Item.Members.IsDefault || !packet.Item.Members.IsEmpty || packet.Item.DetailAnchors.IsDefault || !packet.Item.DetailAnchors.IsEmpty)
            throw new ArgumentException("Unsupported drawing clipboard. Copy an independent text or drawing item.");
        return packet.Item;
    }
    public static DrawingAnnotation PlainText(string text,string plan) => new(Guid.NewGuid(),plan,AnnotationKind.Note,default,default,text,"",1,null,[]) {TextStyle=new()};
}

/// <summary>A paste/new-text preview is transient until one click; each command allocates one new ID.</summary>
public sealed class DrawingPasteSession
{
    public ProjectSnapshot Source {get;}
    public DrawingAnnotation Item {get;}
    public bool Finished {get;private set;}
    public DrawingPasteSession(ProjectSnapshot source,string plan,DrawingAnnotation item)
    {
        if(!DrawingClipboard.CanCopy(item))throw new ArgumentException("Choose independent text or a drawing primitive.");
        ArgumentException.ThrowIfNullOrWhiteSpace(plan);
        Source=source;Item=item with {Id=Guid.NewGuid(),Plan=plan};
        (source with {Annotations=source.Annotations.Add(Item)}).Validate();
    }
    public DrawingAnnotation Preview(PlanPoint point)
    {
        if(Finished)throw new InvalidOperationException("Start a new paste command.");
        var delta=new PlanPoint(point.X-Item.Start.X,point.Y-Item.Start.Y);
        var result=Item.IsDraftPrimitive?DraftPrimitives.Move(Item,delta):Item with {Start=point,End=new(Item.End.X+delta.X,Item.End.Y+delta.Y)};
        (Source with {Annotations=Source.Annotations.Add(result)}).Validate();return result;
    }
    public DrawingAnnotation Pick(PlanPoint point) {var result=Preview(point);Finished=true;return result;}
    public void Cancel()=>Finished=true;
}
