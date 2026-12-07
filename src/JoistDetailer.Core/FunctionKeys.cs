using System.Collections.Immutable;

namespace JoistDetailer.Core;

[Flags]
public enum FunctionKeyModifiers { None = 0, Shift = 1, Control = 2, Alt = 4 }
public enum FunctionKeyCommand { None, Help, EditLabels, EditAxisBubbles, ZoomExtents, Select,
    Dimension, DimensionChain, PlaceColumns, DrawBeams, PlaceJoists, Undo, Redo, Save }
public sealed record FunctionKeyBinding(int Number, FunctionKeyModifiers Modifiers, FunctionKeyCommand Command)
{
    public string Gesture => FunctionKeys.Gesture(Number, Modifiers);
}
public static class FunctionKeys
{
    public static ImmutableArray<FunctionKeyBinding> Defaults =>
        [new(1, 0, FunctionKeyCommand.Help), new(2, 0, FunctionKeyCommand.EditLabels),
         new(4, 0, FunctionKeyCommand.EditAxisBubbles), new(8, 0, FunctionKeyCommand.ZoomExtents)];
    public static bool Reserved(int number, FunctionKeyModifiers modifiers) => number == 4 && modifiers.HasFlag(FunctionKeyModifiers.Alt);
    public static string Gesture(int number, FunctionKeyModifiers modifiers) =>
        (modifiers.HasFlag(FunctionKeyModifiers.Control) ? "Ctrl+" : "")
        + (modifiers.HasFlag(FunctionKeyModifiers.Shift) ? "Shift+" : "")
        + (modifiers.HasFlag(FunctionKeyModifiers.Alt) ? "Alt+" : "") + "F" + number;
    public static void Validate(ImmutableArray<FunctionKeyBinding> bindings)
    {
        if (bindings.IsDefault || bindings.Length > 96) throw new ArgumentException("Invalid function-key map.");
        var gestures = new HashSet<(int, FunctionKeyModifiers)>();
        foreach (var b in bindings)
        {
            if (b is null || b.Number is < 1 or > 12 || (int)b.Modifiers is < 0 or > 7 || !Enum.IsDefined(b.Command))
                throw new ArgumentException("Choose a supported function key, modifier and command.");
            if (!gestures.Add((b.Number, b.Modifiers))) throw new ArgumentException("A function key can have only one command.");
            if (Reserved(b.Number, b.Modifiers) && b.Command != FunctionKeyCommand.None)
                throw new ArgumentException("Alt+F4 is reserved for closing windows.");
        }
    }
    public static FunctionKeyCommand Resolve(ImmutableArray<FunctionKeyBinding> bindings, int number, FunctionKeyModifiers modifiers) =>
        bindings.FirstOrDefault(b => b.Number == number && b.Modifiers == modifiers)?.Command ?? FunctionKeyCommand.None;
    public static string Label(FunctionKeyCommand command) => command switch
    {
        FunctionKeyCommand.None => "~", FunctionKeyCommand.Help => "Help",
        FunctionKeyCommand.EditLabels => "Edit Labels", FunctionKeyCommand.EditAxisBubbles => "Edit Axis Bubbles",
        FunctionKeyCommand.ZoomExtents => "Zoom Extents", FunctionKeyCommand.Select => "Select",
        FunctionKeyCommand.Dimension => "Dimension", FunctionKeyCommand.DimensionChain => "Dimension Chain",
        FunctionKeyCommand.PlaceColumns => "Place Columns", FunctionKeyCommand.DrawBeams => "Draw Beams",
        FunctionKeyCommand.PlaceJoists => "Place Joists", _ => command.ToString()
    };
}
