using Depot.Interface;
using Depot.Interface.Xml;
using Depot.Rendering;

namespace Depot.Designer;

/// <summary>How something dropped on the canvas takes its place.</summary>
public enum DropKind
{
    /// <summary>In a stack or a grid, between two of the things in it.</summary>
    Among,

    /// <summary>At a point, in the window or on a page.</summary>
    At,

    /// <summary>Around a stack, as a box goes.</summary>
    Around,
}

/// <summary>Where something dragged over the canvas would go if it were let go of.</summary>
/// <param name="Parent">The stack, grid, or page it goes in or around, or <see cref="UIDocument.Root"/>.</param>
/// <param name="Index">Its place among what the stack or grid holds now, from 0; its end otherwise.</param>
/// <param name="Holder">Where the stack or grid is drawn, or <see langword="null"/> for a point.</param>
/// <param name="Line">Where to show it going: a line between two things, or the frame it would have.</param>
public sealed record DropPlace(DropKind Kind, int Parent, int Index, FrameRect? Holder, FrameRect Line)
{
    // How thick the line between two things is, in the canvas's pixels.
    private const float Thickness = 3;

    /// <summary>
    /// Where something already in the document would go in a stack or a grid at a point, or <see langword="null"/> when
    /// there's none there that can hold it.
    /// </summary>
    /// <param name="moved">What's being dragged, which can't go inside itself.</param>
    public static DropPlace? ForMove(UIDocument document, DesignMap map, float x, float y, int moved)
    {
        ArgumentNullException.ThrowIfNull(document);
        var xml = document.Xml ?? throw new ArgumentException("The document isn't one Hudini reads.", nameof(document));
        var end = xml.End(moved);
        return Among(xml, map, x, y, xml.Children[moved].Name, index => index >= moved && index < end);
    }

    /// <summary>
    /// Where something new would go at a point: in a stack or a grid there that can hold it, around a stack for a box,
    /// or else at the point itself; <see langword="null"/> off the document's content.
    /// </summary>
    public static DropPlace? ForNew(UIDocument document, DesignMap map, float x, float y, LibraryControl part)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(part);
        var element = part.Element;
        var xml = document.Xml ?? throw new ArgumentException("The document isn't one Hudini reads.", nameof(document));
        if (!map.Content.Contains(x, y))
            return null;
        if (element == "Box" && Around(xml, map.ElementAt(x, y), "VStack", "HStack") is { } stack && map.BoundsOf(stack) is { } drawn)
            return new DropPlace(DropKind.Around, stack, 0, drawn, drawn);
        if (Among(xml, map, x, y, element, null) is { } among)
            return among;

        var page = Around(xml, map.ElementAt(x, y), "Scroll");
        var parent = page is { } on && UIScriptSchema.CanHold(xml, on, element) ? on : UIDocument.Root;
        return new DropPlace(DropKind.At, parent, 0, null, new FrameRect(MathF.Round(x), MathF.Round(y), part.Width, part.Height));
    }

    // The nearest of these kinds that something is, or is in.
    private static int? Around(FlatXmlDocument xml, int? element, params string[] kinds)
    {
        for (var at = element ?? UIDocument.Root; at != UIDocument.Root; at = xml.Children[at].Parent)
        {
            if (kinds.Contains(xml.Children[at].Name))
                return at;
        }

        return null;
    }

    private static DropPlace? Among(FlatXmlDocument xml, DesignMap map, float x, float y, string element, Func<int, bool>? skip)
    {
        for (var at = map.ElementAt(x, y, skip) ?? UIDocument.Root; at != UIDocument.Root; at = xml.Children[at].Parent)
        {
            var kind = xml.Children[at].Name;
            if (!(FrameEdit.IsStack(kind) || kind == "Grid") || !UIScriptSchema.CanHold(xml, at, element) || map.BoundsOf(at) is not { } holder)
                continue;
            // What a grid has no cell for isn't drawn, and is all at its end.
            FrameRect[] held = [.. xml.ChildrenOf(at).Select(map.BoundsOf).OfType<FrameRect>()];
            var (index, line) = kind switch
            {
                "HStack" => InRow(held, holder, x, 0, held.Length),
                "VStack" => InColumn(held, holder, y),
                _ => InGrid(held, holder, x, y),
            };
            return new DropPlace(DropKind.Among, at, index, holder, line);
        }

        return null;
    }

    private static (int, FrameRect) InColumn(FrameRect[] held, FrameRect holder, float y)
    {
        var index = Array.FindIndex(held, each => y < each.Y + (each.Height / 2));
        if (index < 0)
            index = held.Length;
        var middle = Between(index > 0 ? held[index - 1].Y + held[index - 1].Height : null, index < held.Length ? held[index].Y : null, holder.Y);
        return (index, new FrameRect(holder.X, middle - (Thickness / 2), holder.Width, Thickness));
    }

    // Among the things from first up to end, which are in one row.
    private static (int, FrameRect) InRow(FrameRect[] held, FrameRect room, float x, int first, int end)
    {
        var index = first;
        while (index < end && x >= held[index].X + (held[index].Width / 2))
            index++;
        var middle = Between(index > first ? held[index - 1].X + held[index - 1].Width : null, index < end ? held[index].X : null, room.X);
        return (index, new FrameRect(middle - (Thickness / 2), room.Y, Thickness, room.Height));
    }

    private static (int, FrameRect) InGrid(FrameRect[] held, FrameRect holder, float x, float y)
    {
        if (held.Length == 0)
            return InRow(held, holder, x, 0, 0);

        // The last row that starts above the point, or the first.
        var first = 0;
        for (var index = 1; index < held.Length; index++)
        {
            if (held[index].Y > held[first].Y && held[index].Y <= y)
                first = index;
        }

        var end = first;
        while (end < held.Length && held[end].Y == held[first].Y)
            end++;
        return InRow(held, held[first], x, first, end);
    }

    // Halfway between two things, just past the only one there is, or at the start of what's empty.
    private static float Between(float? before, float? after, float start) => (before, after) switch
    {
        ({ } one, { } other) => (one + other) / 2,
        ({ } one, null) => one + (Thickness / 2),
        (null, { } other) => other - (Thickness / 2),
        _ => start + (Thickness / 2),
    };
}
