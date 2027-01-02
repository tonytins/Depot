using Avalonia;
using Avalonia.Media.Imaging;
using AvaloniaEdit.Document;
using Depot.Designer;
using Depot.Interface;
using Depot.Rendering;

namespace Depot.Documents;

/// <summary>
/// A document in a tab, or a script that has no document: its text and Undo's history, and how it was left, so going to another tab and back loses nothing.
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

    /// <summary>A tab for a script that others use, which has no document.</summary>
    public static OpenDocument OfScript(DocumentFile script)
    {
        OpenDocument opened = new(null);
        opened.SetScript(script);
        return opened;
    }

    /// <summary>Whether it's a script that has no document.</summary>
    public bool IsScriptAlone => File is null && Script is not null;

    /// <summary>Whether it's a game's <c>game.xml</c>, which has settings rather than a canvas.</summary>
    public bool IsGameFile => File?.Path is { } path && System.IO.Path.GetFileName(path) == GameFile.FileName;

    /// <summary>What the tab is about: the document, or a script by itself, or nothing when there's nothing open.</summary>
    public DocumentFile? Main => File ?? Script;

    /// <summary>Whether it has nowhere to be saved until someone says where.</summary>
    public bool IsUntitled => File is { IsUntitled: true };

    /// <summary>Tells its pictures from another document's, which can come after it's been left.</summary>
    public int Id { get; } = Interlocked.Increment(ref opened);

    /// <summary>The document's file, which Save As changes.</summary>
    public DocumentFile? File { get; set; }

    /// <summary>The text being edited, with its history.</summary>
    public TextDocument Text { get; }

    /// <summary>
    /// The document's script, which may not have a file yet, or <see langword="null"/> when it can't have one: outside a
    /// game, or before it's saved.
    /// </summary>
    public DocumentFile? Script { get; private set; }

    /// <summary>The script being edited, with a history of its own.</summary>
    public TextDocument ScriptText { get; private set; } = new();

    /// <summary>Why its script couldn't be opened, or <see langword="null"/>.</summary>
    public string? ScriptProblem { get; set; }

    /// <summary>Gives the document its script, or takes it away.</summary>
    public void SetScript(DocumentFile? script) => (Script, ScriptText) = (script, new TextDocument(script?.Text ?? ""));

    /// <summary>Goes on with the same script and history, as a change to the file as it is now.</summary>
    public void FollowScript(DocumentFile now) => Script = now;

    /// <summary>Whether the document's text differs from what's saved.</summary>
    public bool HasUnsavedText => File is { IsReadOnly: false } file && Text.Text != file.Text;

    /// <summary>Whether the script differs from what's saved.</summary>
    public bool HasUnsavedScript => Script is { } script && ScriptText.Text != script.Text;

    /// <summary>Whether the document or its script differs from what's saved.</summary>
    public bool HasUnsavedChanges => HasUnsavedText || HasUnsavedScript;

    /// <summary>The names of what has changes that aren't saved.</summary>
    public IEnumerable<string> UnsavedNames
    {
        get
        {
            if (HasUnsavedText)
                yield return File!.Name;
            if (HasUnsavedScript)
                yield return Script!.Name;
        }
    }

    /// <summary>The text as it was last read.</summary>
    public UIDocument? Design { get; set; }

    /// <summary>The same, for a <c>game.xml</c>.</summary>
    public GameText? Game { get; set; }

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

    /// <summary>The same, for its script.</summary>
    public (int Caret, Vector Scroll) ScriptLeft { get; set; }
}
