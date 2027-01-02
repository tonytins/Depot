using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Depot.Documents;
using Depot.Menus;
using Depot.Parts;

namespace Depot;

/// <summary>The documents open in the window, each in a tab, and going from one to another.</summary>
public sealed partial class MainWindow
{
    private readonly List<OpenDocument> tabs = [];
    private TabRow[] tabRows = [];

    /// <summary>What a tab says: the document's picture and name, whether it's the one shown, and whether it's saved.</summary>
    private sealed record TabRow(int Id, string Kind, string Name, bool IsShown, bool HasUnsavedChanges);

    /// <summary>The documents open, in their tabs' order.</summary>
    public IReadOnlyList<OpenDocument> Tabs => tabs;

    /// <summary>The names of what has changes that aren't saved, in every tab.</summary>
    public IReadOnlyList<string> UnsavedNames => [.. tabs.SelectMany(each => each.UnsavedNames)];

    private OpenDocument? TabOf(string path) => tabs.Find(each => string.Equals(each.Main?.Path, path, FilePaths.Comparison));

    // Opens a document in a tab of its own, in place of an untitled one nobody has touched.
    private void AddTab(DocumentFile file, string status)
    {
        OpenDocument added = new(file);
        GiveScript(added);
        AddTab(added, status);
    }

    private void AddTab(OpenDocument added, string status)
    {
        var at = tabs.IndexOf(tab) + 1;
        var untouched = tab is { File.IsUntitled: true, HasUnsavedChanges: false, Text.UndoStack: { CanUndo: false, CanRedo: false } } ? tab : null;
        tabs.Insert(at, added);
        GoTo(added, status);
        if (untouched is not null)
            Remove(untouched);
    }

    /// <summary>Shows a document that's open, as it was left.</summary>
    public void GoTo(OpenDocument document) => GoTo(document, "");

    private void GoTo(OpenDocument next, string message)
    {
        ArgumentNullException.ThrowIfNull(next);
        if (next == tab)
            return;
        FinishSettings();
        CancelDrag();
        // What was typed last is read when its tab is shown again.
        redraw.Stop();
        tab.Left = (editor.CaretOffset, editor.TextArea.TextView.ScrollOffset);
        tab.ScriptLeft = (scriptEditor.CaretOffset, scriptEditor.TextArea.TextView.ScrollOffset);
        tab = next;
        loading = true;
        try
        {
            editor.Document = next.Text;
            editor.IsReadOnly = next.File is not { IsReadOnly: false };
            editor.CaretOffset = Math.Min(next.Left.Caret, next.Text.TextLength);
            ShowScript();
        }
        finally
        {
            loading = false;
        }

        LayOutFor(next);

        // The text is laid out again before it can be scrolled.
        Dispatcher.UIThread.Post(() =>
        {
            if (tab != next)
                return;
            editor.ScrollToVerticalOffset(next.Left.Scroll.Y);
            editor.ScrollToHorizontalOffset(next.Left.Scroll.X);
            scriptEditor.ScrollToVerticalOffset(next.ScriptLeft.Scroll.Y);
            scriptEditor.ScrollToHorizontalOffset(next.ScriptLeft.Scroll.X);
        }, DispatcherPriority.Loaded);

        canvas.Source = next.Picture;
        canvas.Opacity = 1;
        canvasMessage.IsVisible = next.File is null;
        canvasMessage.Text = Words.Get(TextKeys.CanvasNoDocument);
        ShowSize();
        ShowZoom();
        ShowEdited();
        ShowStatus(message, isProblem: false);
        RequestPicture();
        ShowSelection();
        ShowPanels();
        ChooseShownFile();
    }

    /// <summary>Goes to the tab after the one shown, or before it for -1, and around at the ends.</summary>
    public void GoToNext(int by)
    {
        if (tabs.Count > 1)
            GoTo(tabs[(tabs.IndexOf(tab) + by + tabs.Count) % tabs.Count]);
    }

    /// <summary>Closes a tab, once what's unsaved in it has been saved or let go of.</summary>
    /// <returns>Whether it closed.</returns>
    public async Task<bool> CloseTabAsync(OpenDocument closing)
    {
        ArgumentNullException.ThrowIfNull(closing);
        if (!tabs.Contains(closing))
            return false;
        FinishSettings();
        if (closing.HasUnsavedChanges)
        {
            // So it's plain which one is asked about.
            GoTo(closing);
            if (!await LetGoOfAsync([closing]))
                return false;
        }

        Remove(closing);
        return true;
    }

    // Takes a tab away, and shows the one beside it if it was the one shown.
    private void Remove(OpenDocument closing)
    {
        var at = tabs.IndexOf(closing);
        tabs.RemoveAt(at);
        if (closing == tab)
            GoTo(tabs.Count > 0 ? tabs[Math.Min(at, tabs.Count - 1)] : new OpenDocument(null));
        closing.Picture?.Dispose();
        closing.Picture = null;
        ShowTabs();
        RefreshMenus();
    }

    // Close Tab, which with the last one closes the window, as there's nothing left in it but a game's files.
    private async Task CloseShownAsync()
    {
        if (tabs.Count == 0 || (tabs.Count == 1 && Game is null))
            Close();
        else
            await CloseTabAsync(tab);
    }

    /// <summary>
    /// Saves every tab with changes. One that can't be saved is said in the status bar, and the rest still are.
    /// An untitled one is left, since it has nowhere to go yet.
    /// </summary>
    /// <returns>Whether everything with a file was saved.</returns>
    public bool SaveAll()
    {
        FinishSettings();
        TakeChanges();
        string? problem = null;
        var savesGame = tabs.Exists(each => each is { IsGameFile: true, HasUnsavedChanges: true });
        foreach (var each in tabs.Where(each => each is { HasUnsavedChanges: true, IsUntitled: false }))
        {
            // Saved whatever happened to the ones before it.
            var refused = SaveTab(each);
            problem ??= refused;
        }

        var unplayable = savesGame ? ReadGameAgain() : null;
        FindFiles();
        ShowEdited();
        if (problem is not null)
        {
            ShowStatus(problem, isProblem: true);
            _ = NoticeChangesAsync();
        }
        else if (unplayable is not null)
            ShowStatus(Words.Get(TextKeys.StatusSavedGameUnplayable, GameFile.FileName, unplayable), isProblem: true);
        else
            ShowStatus(Words.Get(TextKeys.StatusSavedAll), isProblem: false);
        return problem is null;
    }

    // Writes a tab's text to its file, and its script to its own, giving the reason it couldn't, or null.
    private static string? SaveTab(OpenDocument saving)
    {
        try
        {
            // Asked to save with nothing changed, the document is what's meant.
            if (saving.File is { } file && (saving.HasUnsavedText || !saving.HasUnsavedScript))
                file.Save(saving.Text.Text);
            if (saving.HasUnsavedScript || saving.IsScriptAlone)
                saving.Script!.Save(saving.ScriptText.Text);
            return null;
        }
        catch (DocumentException exception)
        {
            return exception.Message;
        }
    }

    // Whether what's unsaved in some tabs has been saved or let go of, asking once about them all.
    private async Task<bool> LetGoOfAsync(IReadOnlyList<OpenDocument> leaving)
    {
        OpenDocument[] unsaved = [.. leaving.Where(each => each.HasUnsavedChanges)];
        if (unsaved.Length == 0)
            return true;
        var choice = await new UnsavedDialog([.. unsaved.SelectMany(each => each.UnsavedNames)]).ShowDialog<UnsavedChoice>(this);
        if (choice != UnsavedChoice.Save)
            return choice == UnsavedChoice.DontSave;
        foreach (var each in unsaved)
        {
            GoTo(each);
            if (!(each.IsUntitled ? await ChooseAndSaveAsAsync() : Save()))
                return false;
        }

        return true;
    }

    // A lone document needs no tab, and looks as it would without any.
    private void ShowTabs()
    {
        ShowFiles();
        TabRow[] rows = tabs.Count < 2 ? [] : [.. tabs.Select(each => new TabRow(each.Id, KindOf(each), each.Main!.Name, each == tab, each.HasUnsavedChanges))];
        if (rows.SequenceEqual(tabRows))
            return;
        tabRows = rows;
        tabPane.IsVisible = rows.Length > 0;
        tabStrip.Children.Clear();
        foreach (var (row, each) in rows.Zip(tabs))
            tabStrip.Children.Add(TabView(row, each));
        if (rows.Length > 0)
            Dispatcher.UIThread.Post(() => tabStrip.Children.ElementAtOrDefault(tabs.IndexOf(tab))?.BringIntoView(), DispatcherPriority.Loaded);
    }

    // Read when it's shown, and kept from then on, so a mistake halfway through typing doesn't change its picture.
    private string KindOf(OpenDocument shown)
    {
        if (shown.IsScriptAlone)
            return PartPicture.Script;
        if (shown.IsGameFile)
            return PartPicture.Game;
        if (shown.File is not { IsUis: false })
            return "";
        var read = shown.Design ??= Interface.UIDocument.Read(shown.Text.Text, appearance);
        return read.Xml is { } xml && RootOf(xml) is { } root ? xml.Children[root].Name : "";
    }

    private Control TabView(TabRow row, OpenDocument shown)
    {
        Button name = new()
        {
            Classes = { "tabName" },
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 7,
                Children =
                {
                    new PartPicture { Kind = row.Kind, VerticalAlignment = VerticalAlignment.Center },
                    new TextBlock { Text = row.Name, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 200, TextTrimming = TextTrimming.CharacterEllipsis },
                    new Avalonia.Controls.Shapes.Ellipse { Classes = { "unsaved" }, IsVisible = row.HasUnsavedChanges, VerticalAlignment = VerticalAlignment.Center },
                },
            },
        };
        AutomationProperties.SetName(name, row.HasUnsavedChanges ? Words.Get(TextKeys.TitleDocumentEdited, row.Name) : row.Name);
        ToolTip.SetTip(name, shown.Main?.Path ?? row.Name);
        name.Click += (_, _) => GoTo(shown);
        Button close = new() { Classes = { "tabClose" }, Content = "×" };
        AutomationProperties.SetName(close, Words.Get(TextKeys.TabClose, row.Name));
        ToolTip.SetTip(close, Words.Get(TextKeys.TabClose, row.Name));
        close.Click += (_, _) => _ = CloseTabAsync(shown);
        Border view = new() { Classes = { "tab" }, Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { name, close } } };
        view.Classes.Set("shown", row.IsShown);
        view.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            if (e.InitialPressMouseButton != MouseButton.Middle)
                return;
            e.Handled = true;
            _ = CloseTabAsync(shown);
        }, RoutingStrategies.Tunnel);
        return view;
    }
}
