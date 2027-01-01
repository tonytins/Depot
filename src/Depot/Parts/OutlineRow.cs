using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Depot.Designer;
using Depot.Interface.Xml;

namespace Depot.Parts;

/// <summary>An element as the outline lists it: its picture, its name, and what it is, set in by how deep it is.</summary>
/// <param name="Kind">Which picture it has.</param>
/// <param name="Name">Its name, or its element's for one without.</param>
/// <param name="Note">What it is, or <see langword="null"/> when that's its name.</param>
public sealed record OutlineRow(string Kind, string Name, string? Note, int Depth)
{
    private const double Indent = 11;

    /// <summary>The row for an element of <paramref name="document"/>.</summary>
    public static OutlineRow For(FlatXmlDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        var listed = document.Children[element];
        var kind = KindOf(document, element);
        var said = kind == PartPicture.Space ? Words.Get(TextKeys.OutlineSpace) : listed.Name;
        // What a placed scene is given is known by the property it's for.
        return (listed["name"] ?? listed["property"]) is { } name ? new(kind, name, said, listed.Depth) : new(kind, listed.Name, null, listed.Depth);
    }

    /// <summary>
    /// The kind of picture an element has: its own, but for an empty stack in a stack, which is only there to take up
    /// room between the others.
    /// </summary>
    public static string KindOf(FlatXmlDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        var listed = document.Children[element];
        return FrameEdit.IsStack(listed.Name) && document.End(element) == element + 1
            && listed.Parent != FlatXmlDocument.RootIndex && FrameEdit.IsStack(document.Children[listed.Parent].Name)
                ? PartPicture.Space
                : listed.Name;
    }

    /// <summary>What a screen reader says for the row.</summary>
    public override string ToString() => Note is null ? Name : $"{Name}, {Note}";

    /// <summary>Draws a row.</summary>
    public static IDataTemplate Template { get; } = new FuncDataTemplate<OutlineRow>((row, _) =>
    {
        if (row is null)
            return null;
        TextBlock note = new() { Text = row.Note, Classes = { "secondary", "caption", "note" }, Margin = new(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(note, Dock.Right);
        PartPicture picture = new() { Kind = row.Kind, Margin = new(row.Depth * Indent, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(picture, Dock.Left);
        return new DockPanel
        {
            Children =
            {
                note,
                picture,
                new TextBlock { Text = row.Name, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center },
            },
        };
    });
}
