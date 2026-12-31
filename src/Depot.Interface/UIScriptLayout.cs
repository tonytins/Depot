namespace Depot.Interface;

/// <summary>
/// What something sits in: the nearest tab, pane, form, scrolling page, stack, and grid around it, by name, each
/// <see langword="null"/> when there's none.
/// </summary>
public sealed record UIPlace(
    string? Tab = null, string? Pane = null, string? Form = null, string? Scroll = null, string? Stack = null, string? Grid = null)
{
    /// <summary>Directly in the document.</summary>
    public static UIPlace Root { get; } = new();

    /// <summary>Whether a stack places it. What's in a grid in a stack is placed by the grid.</summary>
    public bool IsStacked => Stack is not null && Grid is null;
}

/// <summary>
/// A filled, outlined rectangle behind visuals and controls. It has a frame of its own, or goes around a stack.
/// </summary>
/// <param name="Frame">Where it is, or <see langword="null"/> for one around a stack.</param>
/// <param name="Around">The stack it's around, by name, or <see langword="null"/>.</param>
/// <param name="Padding">The room between it and the stack it's around.</param>
public sealed record UIBox(string Name, int Line, UIPlace Place, string? Style, UIFrame? Frame, string? Around, float Padding);

/// <summary>Which way a stack's contents run.</summary>
public enum UIStackAxis
{
    /// <summary>Top to bottom, from a <c>&lt;VStack&gt;</c>.</summary>
    Vertical,

    /// <summary>Left to right, from an <c>&lt;HStack&gt;</c>.</summary>
    Horizontal,
}

/// <summary>Where shorter contents sit in an <c>&lt;HStack&gt;</c>.</summary>
public enum UIStackAlignment
{
    Top,
    Center,
    Bottom,
}

/// <summary>
/// Controls, visuals, and other stacks placed one after another. It's as tall as they are, so its
/// <see cref="Frame"/> has no height, and one with nothing in it is only room.
/// </summary>
/// <param name="Place">What it sits in. <see cref="UIPlace.Stack"/> is the stack around it, not itself.</param>
public sealed record UIStack(
    string Name, int Line, UIPlace Place, UIStackAxis Axis, float Spacing, UIStackAlignment Alignment, UIFrame Frame)
{
    /// <summary>The room between contents when a document leaves out <c>spacing</c>.</summary>
    public const float DefaultSpacing = 8;

    /// <summary>How many stacks can be inside each other, the outermost counted.</summary>
    public const int MaximumDepth = 16;
}

/// <summary>A part of the interface that scrolls when what's on it is taller than its room.</summary>
public sealed record UIScroll(string Name, int Line, UIPlace Place, UIFrame Frame);

/// <summary>
/// A set of controls submitted together. It has no place of its own: what it holds is placed as though it weren't there.
/// </summary>
/// <param name="Submit">The button that submits it, by name.</param>
/// <param name="Default">The button Enter presses, by name.</param>
/// <param name="Cancel">The button Escape presses, by name.</param>
/// <param name="Clears">Whether its fields empty once it's submitted.</param>
public sealed record UIForm(string Name, int Line, UIPlace Place, string? Submit, string? Default, string? Cancel, bool Clears);
