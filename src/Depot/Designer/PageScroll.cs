using Depot.Interface;
using Depot.Rendering;

namespace Depot.Designer;

/// <summary>
/// How far the canvas has scrolled each of a document's pages: as far as the wheel put it, then the elements brought
/// into view from there. Hudini scrolls a page just far enough to show something, so naming the same ones in the same
/// order scrolls it to the same place in every picture.
/// </summary>
public sealed class PageScroll
{
    // Each only matters for where the next is scrolled from, so the oldest can go.
    private const int Most = 8;

    private readonly Dictionary<string, float> offsets = new(StringComparer.Ordinal);
    private readonly List<string> names = [];

    /// <summary>
    /// Brings <paramref name="element"/> into view if it's on a page that doesn't show all of it, as
    /// <paramref name="map"/> has it. Without a map, or for something added since, it's brought into view to be sure.
    /// </summary>
    /// <returns>Whether the canvas has to be drawn again.</returns>
    public bool Reveal(UIDocument document, int element, DesignMap? map)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (map?.IsWhole(element) == true || PageOf(document, element) is null || document.Xml!.Children[element]["name"] is not { } name
            || (names.Count > 0 && names[^1] == name))
        {
            return false;
        }

        names.Add(name);
        if (names.Count > Most)
            names.RemoveAt(0);
        return true;
    }

    /// <summary>
    /// Scrolls a page down by <paramref name="distance"/> pixels, or up when it's negative, and no further than its
    /// ends. <paramref name="page"/> is as it was last drawn, which can be a few turns of the wheel ago.
    /// </summary>
    /// <returns>Whether the canvas has to be drawn again.</returns>
    public bool By(UIDocument document, FrameElement page, float distance)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(page);
        if (page is not { Scrolled: { } drawn, Scrollable: { } furthest })
            return false;

        var onPage = OnPages(document).Where(each => each.Value == page.Name).Select(each => each.Key).ToHashSet(StringComparer.Ordinal);
        var wasRevealed = names.Exists(onPage.Contains);
        var from = Math.Clamp(wasRevealed ? drawn : offsets.GetValueOrDefault(page.Name, drawn), 0, furthest);
        var to = Math.Clamp(from + distance, 0, furthest);
        if (to == from)
            return false;
        names.RemoveAll(onPage.Contains);
        offsets[page.Name] = to;
        return true;
    }

    /// <summary>Follows something that was given another name, so its page stays where it is.</summary>
    public void Rename(string from, string to)
    {
        if (offsets.Remove(from, out var offset))
            offsets[to] = offset;
        for (var index = 0; index < names.Count; index++)
        {
            if (names[index] == from)
                names[index] = to;
        }
    }

    /// <summary>What a request reveals in <paramref name="document"/>: only what's still on a page there, or <see langword="null"/> for nothing.</summary>
    public IReadOnlyList<string>? In(UIDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (names.Count == 0 || document.Xml is null)
            return null;
        var present = OnPages(document);
        string[] kept = [.. names.Where(present.ContainsKey)];
        return kept.Length > 0 ? kept : null;
    }

    /// <summary>How far a request scrolls each page <paramref name="document"/> still has, or <see langword="null"/> for none.</summary>
    public IReadOnlyDictionary<string, float>? OffsetsIn(UIDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (offsets.Count == 0 || document.Xml is not { } xml)
            return null;
        var pages = xml.Children.Where(child => child.Name == "Scroll").Select(child => child["name"]).ToHashSet();
        Dictionary<string, float> kept = new(offsets.Where(each => pages.Contains(each.Key)));
        return kept.Count > 0 ? kept : null;
    }

    /// <summary>The name of the page something has a place on, or <see langword="null"/> for none.</summary>
    public static string? PageOf(UIDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (FrameEdit.Placement(document, element) is null)
            return null;
        var children = document.Xml!.Children;
        for (var at = children[element].Parent; at != UIDocument.Root; at = children[at].Parent)
        {
            if (children[at].Name == "Scroll")
                return children[at]["name"];
        }

        return null;
    }

    // What's on a page, by name, and the page it's on.
    private static Dictionary<string, string> OnPages(UIDocument document)
    {
        Dictionary<string, string> found = new(StringComparer.Ordinal);
        for (var element = 0; element < document.Xml!.Children.Count; element++)
        {
            if (PageOf(document, element) is { } page && document.Xml.Children[element]["name"] is { } name)
                found.TryAdd(name, page);
        }

        return found;
    }
}
