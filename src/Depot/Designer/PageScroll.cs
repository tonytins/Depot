using Depot.Interface;

namespace Depot.Designer;

/// <summary>
/// How far the canvas has scrolled each of a document's pages, as the elements that were brought into view on them.
/// Hudini scrolls a page just far enough to show something, so naming the same ones in the same order scrolls it to the
/// same place in every picture.
/// </summary>
public sealed class PageScroll
{
    // Each only matters for where the next is scrolled from, so the oldest can go.
    private const int Most = 8;

    private readonly List<string> names = [];

    /// <summary>
    /// Brings <paramref name="element"/> into view if it's on a page that doesn't show all of it, as
    /// <paramref name="map"/> has it. Without a map, or for something added since, it's brought into view to be sure.
    /// </summary>
    /// <returns>Whether the canvas has to be drawn again.</returns>
    public bool Reveal(UIDocument document, int element, DesignMap? map)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (map?.IsWhole(element) == true || OnPage(document, element) is not { } name || (names.Count > 0 && names[^1] == name))
            return false;
        names.Add(name);
        if (names.Count > Most)
            names.RemoveAt(0);
        return true;
    }

    /// <summary>What a request reveals in <paramref name="document"/>: only what's still on a page there, or <see langword="null"/> for nothing.</summary>
    public IReadOnlyList<string>? In(UIDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (names.Count == 0 || document.Xml is not { } xml)
            return null;
        HashSet<string> present = [.. Enumerable.Range(0, xml.Children.Count).Select(element => OnPage(document, element)).OfType<string>()];
        string[] kept = [.. names.Where(present.Contains)];
        return kept.Length > 0 ? kept : null;
    }

    /// <summary>Puts every page back at its top.</summary>
    public void Clear() => names.Clear();

    // The name of something with a place on a page, or null.
    private static string? OnPage(UIDocument document, int element)
    {
        if (FrameEdit.Placement(document, element) is null)
            return null;
        var children = document.Xml!.Children;
        for (var at = children[element].Parent; at != UIDocument.Root; at = children[at].Parent)
        {
            if (children[at].Name == "Scroll")
                return children[element]["name"];
        }

        return null;
    }
}
