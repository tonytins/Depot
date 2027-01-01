using System.Globalization;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Depot.Designer;
using Depot.Interface;
using Depot.Interface.Xml;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>
/// A stand-in for depot-render that needs no display: it reads the document as Depot does, places each control and
/// visual where its attributes say, below a 30-pixel title bar for a window, and writes a blank picture of the
/// size. A grid's controls sit in its cells, a stack's contents one after another, and a page's are cut off by its room
/// and scrolled as far as what a request reveals needs, as Hudini lays them out. Answers come back at once, so a test's designer
/// edits are drawn before the next line. As depot-render does,
/// it shows the tab and pane a request names, or the first of each, and marks what the others hold hidden.
/// </summary>
public sealed class FakeRenderer
{
    private const float TitleHeight = 30;

    /// <summary>Every request it was asked to draw, in order.</summary>
    public List<RenderRequest> Requests { get; } = [];

    public Task<RenderReply> RenderAsync(RenderRequest request)
    {
        Requests.Add(request);
        // As depot-render does, a document is read with the appearance the request names.
        var appearance = request.Appearance is { } path ? HudiniAppearance.Load(path) : null;
        var document = UIDocument.Read(request.Document ?? "", appearance);
        if (document.Problem is { } problem)
            return Task.FromResult(new RenderReply(null, $"Hudini can't read the document: {problem.Message}"));

        var xml = document.Xml!;
        var root = xml.Children.First(child => UIScriptSchema.Roots.Contains(child.Name));
        var isWindow = root.Name == "Window";
        var top = isWindow ? TitleHeight : 0;
        var width = Number(root["width"]) ?? 1;
        var height = Number(root["height"]) ?? 1;

        var script = document.Script!;
        var tab = request.Tab ?? script.Tabs.FirstOrDefault()?.Name;
        var pane = request.Pane ?? script.Panes.FirstOrDefault()?.Name;
        bool IsAway(int element)
        {
            for (var at = element; at != UIDocument.Root; at = xml.Children[at].Parent)
            {
                var around = xml.Children[at];
                if ((around.Name == "Tab" && around["name"] != tab) || (around.Name == "Pane" && around["name"] != pane)
                    || (around["pane"] is { } named && named != pane))
                {
                    return true;
                }
            }

            return false;
        }

        // Places are found once with every page at its top, then again as far down as the request says and for each thing
        // revealed.
        Dictionary<string, float> scrolled = [];
        var places = Places(xml, script, top, scrolled);
        var scrollable = places.Keys.Where(index => xml.Children[index].Name == "Scroll").ToDictionary(
            page => xml.Children[page]["name"]!,
            page => places.Where(each => PageOf(xml, each.Key) == page)
                .Select(each => each.Value.Y + each.Value.Height - places[page].Y - places[page].Height).Append(0).Max());
        foreach (var (page, offset) in request.Scroll ?? new Dictionary<string, float>())
            scrolled[page] = Math.Clamp(offset, 0, scrollable[page]);
        places = Places(xml, script, top, scrolled);
        foreach (var name in request.Reveal ?? [])
        {
            var element = xml.Children.ToList().FindIndex(child => child["name"] == name && FrameEdit.IsFramed(child.Name));
            if (PageOf(xml, element) is not { } page)
                continue;
            var (frame, room) = (places[element], places[page]);
            var past = MathF.Max(0, frame.Y + frame.Height - room.Y - room.Height) + MathF.Min(0, frame.Y - room.Y);
            scrolled[xml.Children[page]["name"]!] = scrolled.GetValueOrDefault(xml.Children[page]["name"]!) + past;
            places = Places(xml, script, top, scrolled);
        }

        List<FrameElement> elements = [];
        foreach (var index in places.Keys.OrderBy(index => Order(xml, index)))
        {
            var child = xml.Children[index];
            var frame = places[index];
            FrameRect? clip = null;
            var isScrolledAway = false;
            if (PageOf(xml, index) is { } page)
            {
                var room = places[page];
                var (from, to) = (MathF.Max(frame.Y, room.Y), MathF.Min(frame.Y + frame.Height, room.Y + room.Height));
                isScrolledAway = to <= from;
                clip = isScrolledAway || to - from == frame.Height ? null : frame with { Y = from, Height = to - from };
            }

            elements.Add(new FrameElement(child["name"]!, child.Name, frame, Hidden: IsAway(index) || isScrolledAway, clip,
                child.Name == "Scroll" ? scrolled.GetValueOrDefault(child["name"]!) : null,
                child.Name == "Scroll" ? scrollable[child["name"]!] : null));
        }

        using (WriteableBitmap picture = new(new PixelSize((int)width, (int)(height + top)), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul))
            picture.Save(request.Output, new PngBitmapEncoderOptions());

        FrameMap frames = new(root.Name.ToLowerInvariant(), width, height + top, new FrameRect(0, top, width, height), elements, [], [], [], [],
            Tab: tab, Pane: pane);
        return Task.FromResult(new RenderReply(frames, null));
    }

    // Boxes, stacks, visuals, and controls on no page, then each page and what's on it.
    private static (int Page, int Layer, int Index) Order(FlatXmlDocument xml, int index) =>
        (xml.Children[index].Name == "Scroll" ? index : PageOf(xml, index) ?? -1,
            xml.Children[index].Name switch { "Scroll" => 0, "Box" => 1, "VStack" or "HStack" => 2, "Visual" => 3, _ => 4 },
            index);

    private static int? PageOf(FlatXmlDocument xml, int element)
    {
        for (var at = xml.Children[element].Parent; at != UIDocument.Root; at = xml.Children[at].Parent)
        {
            if (xml.Children[at].Name == "Scroll")
                return at;
        }

        return null;
    }

    private static Dictionary<int, FrameRect> Places(FlatXmlDocument xml, UIScript script, float top, Dictionary<string, float> scrolled)
    {
        Dictionary<int, FrameRect> places = [];
        // What holds something comes before it, so its place is known.
        for (var index = 0; index < xml.Children.Count; index++)
        {
            var child = xml.Children[index];
            if (places.ContainsKey(index) || !FrameEdit.IsFramed(child.Name) || child["name"] is not { } name || child["around"] is not null)
                continue;
            if (script.Control(name)?.InGrid is { } grid)
            {
                places[index] = Cell(script.Control(grid)!.Grid!, places[child.Parent], name);
                continue;
            }

            var (left, above) = PageOf(xml, index) is { } page
                ? (places[page].X, places[page].Y - scrolled.GetValueOrDefault(xml.Children[page]["name"]!))
                : (0, top);
            Place(xml, index, left + (Number(child["x"]) ?? 0), above + (Number(child["y"]) ?? 0), Number(child["width"]) ?? 24, places);
        }

        for (var index = 0; index < xml.Children.Count; index++)
        {
            if (xml.Children[index] is not { Name: "Box" } box || box["around"] is not { } around)
                continue;
            var stack = places[xml.Children.ToList().FindIndex(child => FrameEdit.IsStack(child.Name) && child["name"] == around)];
            var padding = Number(box["padding"]) ?? 0;
            places[index] = new FrameRect(stack.X - padding, stack.Y - padding, stack.Width + (2 * padding), stack.Height + (2 * padding));
        }

        return places;
    }

    // Places something, and what's in it if it's a stack, and gives its height.
    private static float Place(FlatXmlDocument xml, int index, float x, float y, float width, Dictionary<int, FrameRect> places)
    {
        var stack = xml.Children[index];
        if (!FrameEdit.IsStack(stack.Name))
        {
            places[index] = new FrameRect(x, y, width, Number(stack["height"]) ?? 24);
            return places[index].Height;
        }

        var contents = xml.ChildrenOf(index);
        var spacing = Number(stack["spacing"]) ?? UIStack.DefaultSpacing;
        var isRow = stack.Name == "HStack";
        var given = contents.Sum(each => Number(xml.Children[each]["width"]) ?? 0);
        var sharing = contents.Count(each => xml.Children[each]["width"] is null);
        var share = sharing == 0 ? 0 : (width - given - (spacing * (contents.Length - 1))) / sharing;
        float along = 0, height = 0;
        foreach (var each in contents)
        {
            var wide = Number(xml.Children[each]["width"]) ?? (isRow ? share : width);
            var tall = Place(xml, each, isRow ? x + along : x, isRow ? y : y + along, wide, places);
            height = isRow ? MathF.Max(height, tall) : along + tall;
            along += (isRow ? wide : tall) + spacing;
        }

        places[index] = new FrameRect(x, y, width, height);
        return height;
    }

    // A control's cell, from the grid's corner, in as many columns as fit, row after row, as Hudini places it.
    private static FrameRect Cell(UIGridLayout grid, FrameRect frame, string name)
    {
        var index = grid.Contents.ToList().IndexOf(name);
        var columns = Math.Max(1, grid.Capacity(frame.Width, grid.CellHeight));
        return new FrameRect(
            frame.X + (index % columns * (grid.CellWidth + grid.Spacing)),
            frame.Y + (index / columns * (grid.CellHeight + grid.Spacing)),
            grid.CellWidth,
            grid.CellHeight);
    }

    private static float? Number(string? value) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
}
