using Avalonia;
using Avalonia.Media.Imaging;
using AvaloniaEdit.Document;
using Depot.Designer;
using Depot.Interface;
using Depot.Rendering;

namespace Depot.Documents;

/// <summary>
/// A document in a tab: its text and Undo's history, and how it was left, so going to another tab and back loses nothing.
/// </summary>
public sealed class OpenDocument
{
    private static int opened;

    /// <param name="file">The document, or <see langword="null"/> for what the window shows with no document open.</param>
    public OpenDocument(DocumentFile? file)
    {
        File = file;
        Text = new TextDocument(file?.Text ?? "");
    }

    /// <summary>Tells its pictures from another document's, which can come after it's been left.</summary>
    public int Id { get; } = Interlocked.Increment(ref opened);

    /// <summary>The document's file, which Save As changes.</summary>
    public DocumentFile? File { get; set; }

    /// <summary>The text being edited, with its history.</summary>
    public TextDocument Text { get; }

    /// <summary>Whether the text differs from what's saved.</summary>
    public bool HasUnsavedChanges => File is { IsReadOnly: false } file && Text.Text != file.Text;

    /// <summary>The text as it was last read.</summary>
    public UIDocument? Design { get; set; }

    /// <summary>The selected element, by its index among the document's elements.</summary>
    public int? Selection { get; set; }

    /// <summary>The tab and pane the canvas shows.</summary>
    public ShownParts Shown { get; set; } = new();

    /// <summary>How far its pages are scrolled.</summary>
    public PageScroll Scroll { get; } = new();

    /// <summary>The newest picture, or <see langword="null"/> before the first.</summary>
    public Bitmap? Picture { get; set; }

    /// <summary>Where Hudini placed what the picture shows.</summary>
    public FrameMap? Frames { get; set; }

    /// <summary>The last picture whose notes were logged, so each is logged when it appears, not at every redraw.</summary>
    public FrameMap? NotedFrames { get; set; }

    /// <summary>Where each element was drawn, or <see langword="null"/> when it can't be designed.</summary>
    public DesignMap? Map { get; set; }

    /// <summary>Where the caret was in the text, and how far it was scrolled, when it was last left.</summary>
    public (int Caret, Vector Scroll) Left { get; set; }
}
