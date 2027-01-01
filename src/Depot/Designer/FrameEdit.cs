using System.Globalization;
using Depot.Interface;
using Depot.Interface.Xml;
using Depot.Rendering;

namespace Depot.Designer;

/// <summary>
/// Writes a frame change into a document: into <c>x</c>, <c>y</c>, <c>width</c>, and <c>height</c>, and into the edge
/// and centre offsets that take their place.
/// </summary>
public static class FrameEdit
{
    /// <summary>Whether an element has a place of its own on the canvas: a control, a visual, a box, a stack, a scrolling page, or a placed scene.</summary>
    public static bool IsFramed(string element) =>
        element is "Visual" or "Box" or "Scroll" or "Instance" || IsStack(element) || UIScriptSchema.Controls.Contains(element);

    /// <summary>Whether an element is a stack, which is as tall as what's in it.</summary>
    public static bool IsStack(string element) => element is "VStack" or "HStack";

    /// <summary>
    /// Whether the designer can move an element of <paramref name="document"/>: one with a place of its own, which
    /// nothing around it decides.
    /// </summary>
    public static bool IsMovable(UIDocument document, int element) =>
        Placement(document, element) is UIPlacement.Free or UIPlacement.OnPage;

    /// <summary>
    /// The handles an element of <paramref name="document"/> can be resized by: every one for something that places
    /// itself; the right and bottom edges and their corner for the document's window, whose top left stays where the
    /// game puts it, and for something in a stack, which places it; only the sides for a stack, whose contents decide its
    /// height; and none for what a grid or another stack sizes.
    /// </summary>
    public static IReadOnlyList<Handle> HandlesFor(UIDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Xml?.Children is { } children && element >= 0 && element < children.Count && UIScriptSchema.Roots.Contains(children[element].Name))
            return Growing;
        return Placement(document, element) switch
        {
            UIPlacement.Free or UIPlacement.OnPage => IsStack(document.Xml!.Children[element].Name) ? [Handle.Right, Handle.Left] : FrameDrag.Handles,
            UIPlacement.InStack => IsStack(document.Xml!.Children[element].Name) ? [Handle.Right] : Growing,
            _ => [],
        };
    }

    // What keeps its top left corner grows from the other sides.
    private static readonly Handle[] Growing = [Handle.Right, Handle.BottomRight, Handle.Bottom];

    /// <summary>Who places an element, or <see langword="null"/> for one with no place on the canvas, such as a style.</summary>
    public static UIPlacement? Placement(UIDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        return document.Xml is { } xml && element >= 0 && element < xml.Children.Count && IsFramed(xml.Children[element].Name)
            ? UIScriptSchema.PlacementOf(xml, element)
            : null;
    }

    /// <summary>
    /// Moves and resizes an element by <paramref name="change"/>, writing only the attributes that change. A size the
    /// element doesn't write, such as a button sized by its image, starts from the size it was drawn at.
    /// </summary>
    /// <param name="drawn">Where Hudini drew the element, for the sizes it doesn't write.</param>
    /// <returns>The edited document, or <paramref name="document"/> when nothing changes.</returns>
    /// <exception cref="ArgumentException">The element has no frame to change.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result.</exception>
    public static UIDocument Apply(UIDocument document, int element, FrameRect drawn, FrameChange change)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(drawn);
        var children = document.Xml?.Children
            ?? throw new ArgumentException("The document isn't one Hudini reads.", nameof(document));
        if (element < 0 || element >= children.Count)
            throw new ArgumentOutOfRangeException(nameof(element), element, "The document has no such element.");
        var target = children[element];
        if (HandlesFor(document, element).Count == 0)
            throw new ArgumentException($"<{target.Name}> has no frame to move or resize, or what it's in places it.", nameof(element));

        // The window, and what a stack places, don't move; they only grow and shrink.
        if (!IsMovable(document, element))
            change = change with { X = 0, Y = 0 };
        if (IsStack(target.Name))
            change = change with { Height = 0 };

        List<KeyValuePair<string, string?>> changes =
        [
            .. Along(target, "x", "width", "edgeOffsetLeft", "edgeOffsetRight", "centerOffsetX", change.X, change.Width, drawn.Width),
            .. Along(target, "y", "height", "edgeOffsetTop", "edgeOffsetBottom", "centerOffsetY", change.Y, change.Height, drawn.Height),
        ];
        return document.SetAttributes(element, changes);
    }

    // One axis of a change: how far the near edge moves, and how much the size grows. An edge or centre offset takes
    // the position's place, so it's what has to change; the position is kept in step, for readers from before offsets.
    private static IEnumerable<KeyValuePair<string, string?>> Along(
        FlatXmlElement target, string position, string size, string near, string far, string centre, float moved, float grown, float drawnSize)
    {
        KeyValuePair<string, string?>? Add(string attribute, float by, float? fallback = null) =>
            by != 0 && (Number(target[attribute]) ?? fallback) is { } current ? new(attribute, Write(current + by)) : null;

        // Between two edges the size is what's left, so writing one would say nothing.
        var isStretched = target[near] is not null && target[far] is not null;
        return new[]
        {
            Add(position, moved, 0),
            Add(near, moved),
            Add(far, -(moved + grown)),
            Add(centre, moved + (grown / 2)),
            Add(size, grown, isStretched ? null : drawnSize),
        }.OfType<KeyValuePair<string, string?>>();
    }

    /// <summary>A number as a document writes it: whole numbers without a point, others to three places.</summary>
    public static string Write(float value) =>
        value == MathF.Round(value)
            ? ((int)value).ToString(CultureInfo.InvariantCulture)
            : value.ToString("0.###", CultureInfo.InvariantCulture);

    internal static float? Number(string? value) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
}
