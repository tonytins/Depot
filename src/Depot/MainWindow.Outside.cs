using AvaloniaEdit.Document;
using Avalonia.Threading;
using Depot.Documents;

namespace Depot;

/// <summary>Documents and scripts that another program changes while they're open here.</summary>
public sealed partial class MainWindow
{
    private bool isAsking;
    // What was said about another program's change, to say again once it's drawn, since a new picture clears the status bar.
    private string? takenIn;

    /// <summary>A file changed both here and by another program.</summary>
    /// <param name="Tab">The tab it's in.</param>
    /// <param name="IsScript">Whether it's the document's script, rather than the document.</param>
    /// <param name="Now">The file as it is now.</param>
    private sealed record Conflict(OpenDocument Tab, bool IsScript, DocumentFile Now)
    {
        public TextDocument Text => IsScript ? Tab.ScriptText : Tab.Text;
    }

    /// <summary>
    /// Takes in what another program has changed, and asks about each file that has changes here too. Until that's
    /// answered, nothing is written over either.
    /// </summary>
    public async Task NoticeChangesAsync()
    {
        if (isAsking || TakeChanges().Count == 0)
            return;
        isAsking = true;
        try
        {
            // Another dialog may have just closed, and what was asked in it is done first.
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            while (IsVisible && OwnedWindows.Count == 0 && TakeChanges() is [var conflict, ..])
            {
                GoTo(conflict.Tab);
                if (await new ChangedDialog(conflict.Now.Name).ShowDialog<bool>(this))
                    Take(conflict);
                else
                    // What's kept is now a change to the newer file, and saving it replaces that knowingly.
                    Follow(conflict);
                ShowEdited();
            }
        }
        finally
        {
            isAsking = false;
        }
    }

    // Takes in every file that has changed on disk and not here, and gives the ones that have changed in both.
    private List<Conflict> TakeChanges()
    {
        List<Conflict> conflicts = [];
        List<string> taken = [];
        foreach (var each in tabs)
        {
            foreach (var (file, isScript, isUnsaved) in new[] { (each.File, false, each.HasUnsavedText), (each.Script, true, each.HasUnsavedScript) })
            {
                if (NowOf(file) is not { } now)
                    continue;
                Conflict change = new(each, isScript, now);
                if (isUnsaved && change.Text.Text != now.Text)
                {
                    conflicts.Add(change);
                    continue;
                }

                Take(change);
                taken.Add(now.Name);
            }
        }

        if (taken.Count > 0)
        {
            var said = Words.Get(TextKeys.StatusChangedOutside, string.Join(", ", taken));
            log.Depot.Info(said);
            ShowEdited();
            ShowStatus(said, isProblem: false);
            takenIn = said;
        }

        return conflicts;
    }

    private static DocumentFile? NowOf(DocumentFile? file)
    {
        try
        {
            return file?.ChangedOutside();
        }
        catch (DocumentException)
        {
            // What's here is still good to work on, and saving says what's wrong.
            return null;
        }
    }

    // As an edit, so Undo brings back what was here.
    private void Take(Conflict change)
    {
        if (change.Tab == tab)
            CancelDrag();
        Follow(change);
        ReplaceText(change.Text, change.Now.Text);
        if (change.IsScript)
            ForgetMistakeIn(change.Now.Path);
    }

    private static void Follow(Conflict change)
    {
        if (change.IsScript)
            change.Tab.FollowScript(change.Now);
        else
            change.Tab.File = change.Now;
    }
}
