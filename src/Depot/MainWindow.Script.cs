using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Depot.Designer;
using Depot.Documents;

namespace Depot;

/// <summary>The script of the document shown, in the pane under the canvas, and the inspector's way to it.</summary>
public sealed partial class MainWindow
{
    private readonly TextEditor scriptEditor;
    private readonly TextBlock scriptHint;
    private readonly ToggleButton scriptToggle;
    private readonly ToggleButton expandToggle;
    // Whether the script had the keyboard last, rather than something that works on the document.
    private bool isInScript;

    /// <summary>Whether Undo and Redo are about the script, since it's what was worked on last.</summary>
    public bool IsWritingScript => ShownPane == BottomPane.Script && isInScript;

    private void AttachScript()
    {
        scriptEditor.TextChanged += (_, _) =>
        {
            if (loading)
                return;
            ForgetMistakeIn(tab.Script?.Path);
            ShowScriptHint();
            ShowScriptPlaces();
            ShowEdited();
        };
        AddHandler(GotFocusEvent, (_, e) =>
        {
            if (e.Source is not Avalonia.Visual focused)
                return;
            // The menus and the title bar's buttons act on what was worked on before them.
            bool? isNow = scriptEditor.IsVisualAncestorOf(focused) ? true
                : new Control[] { editor, canvasHost, outline, inspector, tray }.Any(each => each == focused || each.IsVisualAncestorOf(focused)) ? false
                : null;
            if (isNow is not { } now || now == isInScript)
                return;
            isInScript = now;
            ShowEdited();
        }, handledEventsToo: true);
        inspector.GoToScript = AnswerInScript;
    }

    // Gives a document the script beside it, when it's in the game.
    private void GiveScript(OpenDocument document)
    {
        document.ScriptProblem = null;
        if (document.File is not { IsUis: false, Path: { } path } || Game?.Holds(path) != true)
        {
            document.SetScript(null);
            return;
        }

        var beside = Path.ChangeExtension(path, ".lua");
        try
        {
            document.SetScript(File.Exists(beside) ? DocumentFile.Open(beside) : DocumentFile.ToCome(beside));
        }
        catch (DocumentException exception)
        {
            document.SetScript(null);
            document.ScriptProblem = exception.Message;
        }
    }

    // Where a document's script goes when the document is saved as another, or null for one without. One already there is
    // someone's work, and the question the save dialog asked was only about the document.
    private DocumentFile? ScriptGoingTo(string path)
    {
        var beside = Path.ChangeExtension(Path.GetFullPath(path), ".lua");
        if (tab.Script is not { } script || tab.ScriptText.TextLength == 0 || string.Equals(script.Path, beside, FilePaths.Comparison))
            return null;
        if (File.Exists(beside))
            throw new DocumentException(Words.Get(TextKeys.StatusScriptExists, Path.GetFileName(path), Path.GetFileName(beside)));
        return DocumentFile.ToCome(beside);
    }

    // Shows the open document's script in the script editor, without that counting as a change to it.
    private void ShowScript()
    {
        var was = loading;
        loading = true;
        try
        {
            scriptEditor.Document = tab.ScriptText;
            scriptEditor.IsReadOnly = tab.Script is null;
            scriptEditor.CaretOffset = Math.Min(tab.ScriptLeft.Caret, tab.ScriptText.TextLength);
        }
        finally
        {
            loading = was;
        }

        ShowScriptHint();
    }

    private void ShowScriptHint()
    {
        scriptHint.Text = tab.ScriptProblem
            ?? (tab.File is null ? Words.Get(TextKeys.CanvasNoDocument)
                : tab.Script is { } script ? Words.Get(TextKeys.ScriptNoneYet, tab.File.Name)
                : tab.File.IsUis ? Words.Get(TextKeys.ScriptUis)
                : Words.Get(TextKeys.ScriptUnsavedDocument));
        scriptHint.IsVisible = ShownPane == BottomPane.Script && tab.ScriptText.TextLength == 0;
    }

    // Shows in the inspector where the script answers what's selected.
    private void ShowScriptPlaces()
    {
        if (tab.Script is null || Selection is not { } element || Design is not { IsEditable: true, Xml: { } xml } || element >= xml.Children.Count)
        {
            inspector.ShowScript([]);
            return;
        }

        // Hudini reads nothing a script hears without a name.
        var name = xml.Children[element]["name"] ?? "";
        inspector.ShowScript([.. ScriptEdits.HeardBy(xml, element).Select(function => (function, ScriptEdits.LineFor(tab.ScriptText.Text, function, name)))]);
    }

    /// <summary>
    /// Goes to where the script answers the selection in <paramref name="function"/>, adding a place for it to when
    /// there's none, which Undo takes back.
    /// </summary>
    public void AnswerInScript(string function)
    {
        if (tab.Script is null || Selection is not { } element || Design?.Xml?.Children[element]["name"] is not { } name)
            return;
        if (ScriptEdits.LineFor(tab.ScriptText.Text, function, name) is { } line)
        {
            GoToScript(line);
            return;
        }

        var (script, caret) = ScriptEdits.Answer(tab.ScriptText.Text, function, name);
        ReplaceText(tab.ScriptText, script);
        GoToScript(tab.ScriptText.GetLineByOffset(caret).LineNumber, caret);
    }

    // Shows the script at a line, with the keyboard in it.
    private void GoToScript(int line, int? caret = null)
    {
        if (ShownPane != BottomPane.Script)
            Toggle(BottomPane.Script);
        var there = Math.Clamp(line, 1, tab.ScriptText.LineCount);
        scriptEditor.CaretOffset = caret ?? tab.ScriptText.GetLineByNumber(there).Offset;
        isInScript = true;
        // The pane may be new, and is laid out before it can be scrolled.
        Dispatcher.UIThread.Post(() =>
        {
            scriptEditor.ScrollTo(there, 1);
            scriptEditor.TextArea.Focus();
        }, DispatcherPriority.Loaded);
        ShowEdited();
    }
}
