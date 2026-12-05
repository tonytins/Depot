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
/// size. A grid's items sit in one row, and those past its edge get no cell, as if scrolled away. Answers come back at once, so a test's designer edits are drawn before the next line. As depot-render does,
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
        var root = xml.Children.First(child => child.Name is "Window" or "Panel");
        var isWindow = root.Name == "Window";
        var top = isWindow ? TitleHeight : 0;
        var width = Number(root["width"]) ?? 1;
        var height = Number(root["height"]) ?? 1;

        var script = document.Script!;
        var tab = request.Tab ?? script.Tabs.FirstOrDefault()?.Name;
        var pane = request.Pane ?? script.Panes.FirstOrDefault()?.Name;
        bool IsAway(string name) =>
            script.Controls.Any(control => control.Name == name
                && ((control.Tab is { } inTab && inTab != tab) || (control.Pane is { } inPane && inPane != pane)))
            || script.Visuals.Any(visual => visual.Name == name
                && ((visual.Tab is { } inTab && inTab != tab) || (visual.Pane is { } inPane && inPane != pane)));

        List<FrameElement> elements = [];
        foreach (var visuals in (bool[])[true, false])
        {
            foreach (var child in xml.Children)
            {
                if ((child.Name == "Visual") != visuals || !FrameEdit.IsFramed(child.Name) || child["name"] is not { } name)
                    continue;
                FrameRect frame = new(Number(child["x"]) ?? 0, (Number(child["y"]) ?? 0) + top, Number(child["width"]) ?? 24, Number(child["height"]) ?? 24);
                elements.Add(new FrameElement(name, child.Name, frame, Hidden: IsAway(name),
                    Items: child.Name == "Grid" ? GridCells(xml, xml.Children.ToList().IndexOf(child), frame) : null));
            }
        }

        using (WriteableBitmap picture = new(new PixelSize((int)width, (int)(height + top)), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul))
            picture.Save(request.Output, new PngBitmapEncoderOptions());

        FrameMap frames = new(isWindow ? "window" : "panel", width, height + top, new FrameRect(0, top, width, height), elements, [], [], [], [],
            Tab: tab, Pane: pane);
        return Task.FromResult(new RenderReply(frames, null));
    }

    // A grid's items in one row, 3 pixels in, as Hudini keeps room for its ring; those past the grid's right edge stand
    // for items Hudini has scrolled out of view, and have no cell.
    private static List<FrameItem> GridCells(FlatXmlDocument xml, int grid, FrameRect frame)
    {
        var element = xml.Children[grid];
        var (width, height, spacing) = (Number(element["itemWidth"]) ?? 1, Number(element["itemHeight"]) ?? 1, Number(element["spacing"]) ?? 8);
        List<FrameItem> cells = [];
        var items = xml.ChildrenOf(grid);
        for (var index = 0; index < items.Length; index++)
        {
            FrameRect cell = new(frame.X + 3 + (index * (width + spacing)), frame.Y + 3, width, height);
            if (cell.X + cell.Width <= frame.X + frame.Width)
                cells.Add(new FrameItem(index, cell));
        }

        return cells;
    }

    private static float? Number(string? value) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
}
