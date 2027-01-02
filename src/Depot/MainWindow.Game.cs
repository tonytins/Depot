using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Depot.Documents;
using Depot.Interface;
using Depot.Interface.Xml;
using Depot.Parts;
using Depot.Rendering;

namespace Depot;

/// <summary>The game open in the window, if there is one, and its files at the left.</summary>
public sealed partial class MainWindow
{
    private readonly DockPanel filesPane;
    private readonly ListBox files;
    private readonly HashSet<string> foldedGroups = [];
    // What each document is, by when it was changed, so listing them again doesn't read them again.
    private readonly Dictionary<string, (DateTime Changed, string Kind)> kindsRead = new(FilePaths.Comparer);
    private IReadOnlyList<GameEntry> gameEntries = [];
    private DateTime appearanceChanged;
    private bool syncingFiles;

    /// <summary>The game open, or <see langword="null"/> when documents are open by themselves.</summary>
    public GameFile? Game { get; private set; }

    /// <summary>The game the document showing is from, when that isn't the game open, or <see langword="null"/>.</summary>
    public GameFile? ItsGame { get; private set; }

    // What ItsGame was found for, since the title is shown again at every keystroke, and the games that were turned down.
    private (string? Document, string? Game) lookedFor;
    private readonly HashSet<string> turnedDown = new(FilePaths.Comparer);

    /// <summary>The rows of the Files pane.</summary>
    public IReadOnlyList<FileRow> FileRows => files.ItemsSource as FileRow[] ?? [];

    private void AttachGame()
    {
        files.ItemTemplate = FileRow.Template;
        files.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.Enter || files.SelectedItem is not FileRow row)
                return;
            e.Handled = true;
            Use(row, opensOutside: true);
        }, RoutingStrategies.Tunnel);
        // A click opens what Depot has a place for. Anything else opens in another program, which takes two.
        files.Tapped += (_, e) => Use(RowUnder(e), opensOutside: false);
        files.DoubleTapped += (_, e) =>
        {
            if (RowUnder(e) is { File: not null } row && !IsForDepot(row))
                Use(row, opensOutside: true);
        };
        this.Get<Button>("GameOfferOpen").Click += (_, _) => _ = OpenItsGameAsync();
        this.Get<Button>("GameOfferHide").Click += (_, _) =>
        {
            if (ItsGame is { } game)
                turnedDown.Add(game.Folder);
            ShowGameOffer();
        };
        var add = this.Get<Button>("FilesButton");
        add.Click += (_, _) => ShowFlyout(
            [.. NewEntries(), NewScriptEntry(), new Menus.MenuSeparator(), new Menus.MenuCommand(Words.Get(TextKeys.ItemAddPictures), () => _ = ChooseAndAddPicturesAsync())],
            add, PlacementMode.BottomEdgeAlignedRight);
        // Something else may have changed the files while someone was away.
        Activated += (_, _) =>
        {
            _ = NoticeChangesAsync();
            ReadGameAgain();
            // A placed scene has no tab of its own to notice it in.
            if (drag is null && Design?.Script?.Instances.Count > 0)
            {
                RequestPicture();
                ShowPanels();
            }
        };
    }

    /// <summary>Opens a game, given its folder or its <c>game.xml</c>, or a document.</summary>
    /// <returns>Whether it opened.</returns>
    public async Task<bool> OpenAnyAsync(string path) => GameFile.IsGame(path) ? await OpenGameAsync(path) : Open(path);

    /// <summary>
    /// Opens a game in place of what's open, once what's unsaved has been saved or let go of, at the document it starts
    /// with.
    /// </summary>
    /// <param name="at">The document to open in it, in place of the one it starts with.</param>
    /// <returns>Whether it opened; when it couldn't be read, the reason is in the status bar.</returns>
    public async Task<bool> OpenGameAsync(string path, string? at = null)
    {
        GameFile opened;
        try
        {
            opened = GameFile.Open(path);
        }
        catch (DocumentException exception)
        {
            // Its text can be put right here, and then the game is offered.
            var file = Directory.Exists(path) ? Path.Combine(path, GameFile.FileName) : path;
            if (!File.Exists(file) || !Open(file))
                ShowStatus(exception.Message, isProblem: true);
            return false;
        }

        if (!await LetGoOfAsync(tabs))
            return false;
        Show(opened, at);
        return true;
    }

    /// <summary>Opens the game the document showing is from, and the document in it.</summary>
    /// <returns>Whether it opened.</returns>
    public async Task<bool> OpenItsGameAsync() => ItsGame is { } game && await OpenGameAsync(game.Path, tab.Main!.Path);

    // Finds the game the document showing is from, and offers it. A game already open has its own documents.
    private void ShowGameOffer()
    {
        var document = tab.Main?.Path;
        if (lookedFor != (document, Game?.Folder))
        {
            lookedFor = (document, Game?.Folder);
            ItsGame = document is null || Game?.Holds(document) == true ? null : GameFile.Around(document);
            RefreshMenus();
        }

        this.Get<Border>("GameOffer").IsVisible = ItsGame is not null && !turnedDown.Contains(ItsGame.Folder);
        if (ItsGame is { } game)
            this.Get<TextBlock>("GameOfferText").Text = Words.Get(TextKeys.OfferGame, tab.Main!.Name, game.Name);
    }

    /// <summary>
    /// Asks what a new game is, makes it, and opens it in place of what's open. What's unsaved is asked about first, so a
    /// game is never made and then not opened.
    /// </summary>
    public async Task NewGameAsync()
    {
        if (await LetGoOfAsync(tabs) && await new NewGameDialog(NewGameDialog.FolderToOffer(Recent)).ShowDialog<GameFile?>(this) is { } made)
            Show(made);
    }

    /// <summary>Shows a game that's been opened, in place of what's open.</summary>
    /// <param name="at">The document to open in it, in place of the one it starts with.</param>
    public void Show(GameFile opened, string? at = null)
    {
        ArgumentNullException.ThrowIfNull(opened);
        StopPlaying();
        ForgetMistakes();
        OpenDocument[] closing = [.. tabs];
        tabs.Clear();
        Game = opened;
        GoTo(new OpenDocument(null));
        foreach (var each in closing)
            each.Picture?.Dispose();

        ShowGame();
        FindFiles();
        var refused = ReadAsGame();
        Open(at ?? opened.Start);
        ShowStatus(refused ?? Words.Get(TextKeys.StatusOpenedGame, opened.Name), isProblem: refused is not null);
        if (Recent?.Add(new RecentDocument(opened.Path, DateTimeOffset.Now, PartPicture.Game, Name: opened.Name)) is { } problem)
            log.Depot.Warn(Words.Get(TextKeys.LogRecentFailed, problem));
    }

    // Reads documents as the game does, giving the reason its appearance can't be used, or null. One that's refused isn't
    // stood in for by the last game's.
    private string? ReadAsGame()
    {
        Look = Game!.IsLight ? CanvasLook.StandardLight : CanvasLook.Standard;
        appearanceChanged = ChangedAt(Game.Appearance);
        if (UseAppearance(Game.Appearance))
            return null;
        var refused = status.Text ?? "";
        log.Depot.Warn(refused);
        if (!string.Equals(AppearancePath, Game.Appearance, FilePaths.Comparison))
            UseAppearance(null);
        return refused;
    }

    private void ShowGame()
    {
        var isOpen = Game is not null;
        var rows = this.Get<Grid>("Left").RowDefinitions;
        (rows[0].Height, rows[1].Height) = (isOpen ? GridLength.Star : new GridLength(0), new GridLength(isOpen ? 1 : 0));
        filesPane.IsVisible = isOpen;
        this.Get<GridSplitter>("FilesSplitter").IsVisible = isOpen;
        scriptToggle.IsVisible = isOpen;
        playButton.IsVisible = isOpen;
        ShowTitle();
        RefreshMenus();
    }

    // Reads the game again if something else may have changed it: its game.xml, its appearance, and what's in its folder.
    // Gives the reason it can't be played as it is now, or null.
    private string? ReadGameAgain()
    {
        // One that wasn't open may be a game now, and is offered.
        lookedFor = default;
        if (Game is null)
        {
            ShowTitle();
            return null;
        }

        string? problem = null;
        try
        {
            var read = GameFile.Open(Game.Path);
            var isChanged = read.Appearance != Game.Appearance || read.IsLight != Game.IsLight || ChangedAt(read.Appearance) != appearanceChanged;
            Game = read;
            if (isChanged)
                ReadAsGame();
        }
        catch (DocumentException exception)
        {
            // The game as it was is still good to work on.
            problem = exception.Message;
            ShowStatus(problem, isProblem: true);
        }

        FindFiles();
        ShowTitle();
        return problem;
    }

    // Looks in the game's folder again, and shows what's there.
    private void FindFiles()
    {
        if (Game is null)
            return;
        try
        {
            gameEntries = GameFiles.List(Game);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            gameEntries = [];
            ShowStatus(Words.Get(TextKeys.StatusFolderUnreadable, exception.Message), isProblem: true);
        }

        ShowFiles();
        // Insert lists the scenes among them.
        RefreshMenus();
    }

    // Shows the files as they are now: which are unsaved, and which had a mistake in them.
    private void ShowFiles()
    {
        if (Game is null)
            return;
        FileRow[] rows = [.. Rows(Game)];
        if (files.ItemsSource is FileRow[] shown && shown.SequenceEqual(rows))
            return;
        var selected = (files.SelectedItem is FileRow chosen ? PathOf(chosen) : null) ?? tab.Main?.Path;
        var hadKeyboard = files.IsKeyboardFocusWithin;
        syncingFiles = true;
        files.ItemsSource = rows;
        files.SelectedIndex = Array.FindIndex(rows, row => string.Equals(PathOf(row), selected, FilePaths.Comparison));
        syncingFiles = false;
        if (hadKeyboard)
            Avalonia.Threading.Dispatcher.UIThread.Post(() => (files.ContainerFromIndex(files.SelectedIndex) ?? files).Focus(), Avalonia.Threading.DispatcherPriority.Loaded);
    }

    // The document shown is the one selected, however it came to be.
    private void ChooseShownFile()
    {
        if (Game is null || syncingFiles)
            return;
        files.SelectedIndex = tab.Main is { } main ? FileRows.ToList().FindIndex(row => string.Equals(PathOf(row), main.Path, FilePaths.Comparison)) : -1;
    }

    // The file a row is for: the game's own is its game.xml.
    private string? PathOf(FileRow row) => row.Kind == PartPicture.Game ? Game?.Path : row.File?.Path;

    private IEnumerable<FileRow> Rows(GameFile game)
    {
        yield return new FileRow(PartPicture.Game, game.Name, null, 0) { Icon = game.Icon, Changed = ChangedAt(game.Icon), IsUnsaved = TabOf(game.Path)?.HasUnsavedText == true };
        // The same name in two folders says which it's in.
        var repeated = gameEntries.GroupBy(each => each.Name, FilePaths.Comparer).Where(same => same.Count() > 1).Select(same => same.Key).ToHashSet(FilePaths.Comparer);
        string? FolderOf(GameEntry entry) => repeated.Contains(entry.Name) && entry.Folder.Length > 0 ? entry.Folder : null;
        ILookup<GameFileKind, GameEntry> byKind = gameEntries.ToLookup(each => each.Kind);
        var scripts = byKind[GameFileKind.Script].ToDictionary(each => each.Path, FilePaths.Comparer);

        foreach (var (kind, title) in ((GameFileKind, string)[])
                 [
                     (GameFileKind.Document, TextKeys.FilesDocuments),
                     (GameFileKind.Data, TextKeys.FilesData),
                     (GameFileKind.Picture, TextKeys.FilesPictures),
                     (GameFileKind.Font, TextKeys.FilesFonts),
                     (GameFileKind.Appearance, TextKeys.FilesAppearanceGroup),
                 ])
        {
            var listed = byKind[kind].ToList();
            // One without a document is there for other scripts to use, or its document is gone.
            GameEntry[] alone = kind == GameFileKind.Document ? [.. scripts.Values.Where(script => !listed.Exists(each => IsScriptOf(script, each)))] : [];
            if (listed.Count + alone.Length == 0)
                continue;
            var isOpen = !foldedGroups.Contains(title);
            yield return new FileRow(null, Words.Get(title), $"{listed.Count + alone.Length}", 0) { IsOpen = isOpen };
            if (!isOpen)
                continue;
            foreach (var entry in listed)
            {
                var isStart = string.Equals(entry.Path, game.Start, FilePaths.Comparison);
                yield return RowFor(entry, isStart ? Words.Get(TextKeys.FilesStart) : FolderOf(entry), 1);
                if (kind == GameFileKind.Document && scripts.TryGetValue(entry.ScriptPath, out var script) && IsScriptOf(script, entry))
                    yield return RowFor(script, null, 2);
            }

            foreach (var script in alone)
                yield return RowFor(script, FolderOf(script), 1);
        }
    }

    private static bool IsScriptOf(GameEntry script, GameEntry document) =>
        Path.GetExtension(document.Path).Equals(".uix", StringComparison.OrdinalIgnoreCase) && string.Equals(document.ScriptPath, script.Path, FilePaths.Comparison);

    private FileRow RowFor(GameEntry entry, string? note, int depth)
    {
        var picture = entry.Kind switch
        {
            GameFileKind.Document => KindOf(entry),
            GameFileKind.Script => PartPicture.Script,
            GameFileKind.Font => PartPicture.Font,
            GameFileKind.Appearance => PartPicture.Appearance,
            GameFileKind.Data => PartPicture.Data,
            _ => "Image",
        };
        return new FileRow(picture, entry.Name, note, depth)
        {
            File = entry,
            Changed = entry.Kind == GameFileKind.Picture ? ChangedAt(entry.Path) : default,
            Mistake = mistakes.TryGetValue(entry.Path, out var mistake) ? Words.Get(TextKeys.FilesMistake, mistake.Line, mistake.What) : null,
            IsUnsaved = entry.Kind switch
            {
                GameFileKind.Document => TabOf(entry.Path)?.HasUnsavedText == true,
                GameFileKind.Script => tabs.Exists(each => each.HasUnsavedScript && string.Equals(each.Script!.Path, entry.Path, FilePaths.Comparison)),
                _ => false,
            },
        };
    }

    // Which picture a document has: a window's, a shell's, or a plain one for one that can't be read.
    private string KindOf(GameEntry document)
    {
        var changed = ChangedAt(document.Path);
        if (kindsRead.TryGetValue(document.Path, out var known) && known.Changed == changed)
            return known.Kind;
        var kind = "";
        try
        {
            if (Path.GetExtension(document.Path).Equals(".uix", StringComparison.OrdinalIgnoreCase))
            {
                var xml = FlatXml.Parse(DocumentFile.Open(document.Path).Text, allowNesting: true);
                kind = xml.Children.FirstOrDefault(child => UIScriptSchema.Roots.Contains(child.Name))?.Name ?? "";
            }
        }
        catch (Exception exception) when (exception is DocumentException or FlatXmlException)
        {
            // Opening it says what's wrong with it.
        }

        kindsRead[document.Path] = (changed, kind);
        return kind;
    }

    private static DateTime ChangedAt(string? path) => path is null ? default : File.GetLastWriteTimeUtc(path);

    private static FileRow? RowUnder(RoutedEventArgs e) =>
        ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true))?.DataContext as FileRow;

    private bool IsForDepot(FileRow row) => row.File is null or { Kind: GameFileKind.Document or GameFileKind.Script };

    /// <summary>
    /// Does what a row is for: opens a document or its script, folds a group, or shows the game's settings. A picture, a
    /// font, or anything else opens in the computer's own program for it, when that's asked for.
    /// </summary>
    public void Use(FileRow? row, bool opensOutside)
    {
        switch (row)
        {
            case null:
                break;
            case { Kind: null }:
                var group = new[] { TextKeys.FilesDocuments, TextKeys.FilesData, TextKeys.FilesPictures, TextKeys.FilesFonts, TextKeys.FilesAppearanceGroup }.First(key => Words.Get(key) == row.Name);
                if (!foldedGroups.Remove(group))
                    foldedGroups.Add(group);
                ShowFiles();
                files.SelectedIndex = FileRows.ToList().FindIndex(each => each.Kind is null && each.Name == row.Name);
                break;
            case { File: null }:
                OpenGameSettings();
                break;
            case { File: { Kind: GameFileKind.Document or GameFileKind.Script } own }:
                Open(own.Path);
                break;
            case { File: { } other } when opensOutside:
                _ = OpenOutsideAsync(other);
                break;
        }
    }

    private async Task OpenOutsideAsync(GameEntry entry)
    {
        var isOpened = await Launcher.LaunchFileInfoAsync(new FileInfo(entry.Path));
        ShowStatus(Words.Get(isOpened ? TextKeys.StatusOpenedOutside : TextKeys.StatusOpenOutsideFailed, entry.Name), isProblem: !isOpened);
    }

    private async Task OpenFolderAsync()
    {
        if (Game is null || await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(Game.Folder)))
            return;
        ShowStatus(Words.Get(TextKeys.StatusOpenOutsideFailed, Game.Folder), isProblem: true);
    }

    private async Task ChooseAndAddPicturesAsync()
    {
        if (Game is null)
            return;
        var chosen = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Words.Get(TextKeys.ChoosePictures),
            AllowMultiple = true,
            FileTypeFilter = [new FilePickerFileType(Words.Get(TextKeys.FilesPicturesType)) { Patterns = [.. GameFiles.PictureExtensions.Select(extension => $"*{extension}")] }],
        });
        AddPictures([.. chosen.Select(each => each.TryGetLocalPath()).OfType<string>()]);
    }

    /// <summary>Copies pictures into the game, and lists them. Nothing there is replaced.</summary>
    public void AddPictures(IReadOnlyList<string> pictures)
    {
        ArgumentNullException.ThrowIfNull(pictures);
        if (Game is null || pictures.Count == 0)
            return;
        try
        {
            var added = GameFiles.AddPictures(Game, pictures);
            FindFiles();
            ShowStatus(added is [var one] ? Words.Get(TextKeys.StatusPicturesAdded, Path.GetRelativePath(Game.Folder, one)) : Words.Get(TextKeys.StatusPicturesAddedMany, added.Count), isProblem: false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            FindFiles();
            ShowStatus(Words.Get(TextKeys.StatusPicturesFailed, exception.Message), isProblem: true);
        }

        // A picture the document names may be there now.
        RequestPicture();
    }
}
