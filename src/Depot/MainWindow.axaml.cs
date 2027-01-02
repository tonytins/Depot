using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.TextMate;
using Depot.Designer;
using Depot.Documents;
using Depot.Interface;
using Depot.Interface.Xml;
using Depot.Logging;
using Depot.Menus;
using Depot.Parts;
using Depot.Rendering;
using TextMateSharp.Grammars;
using Path = System.IO.Path;

namespace Depot;

/// <summary>
/// Depot's window: the outline of a document's elements at the left, the canvas Hudini draws in the middle, which
/// designs it, over the document's text or the log, and at the right the inspector over the tray of things to add.
/// Every change, typed or designed, is a change to the text, so Undo takes any of them back.
/// </summary>
/// <remarks>MainWindow.Canvas.cs has the canvas and what's done on it, MainWindow.Tabs.cs the documents open, MainWindow.Game.cs the game they're in, MainWindow.GameFile.cs its settings, MainWindow.Script.cs their scripts, MainWindow.Scenes.cs the scenes they place, and
/// MainWindow.Menus.cs the menus.</remarks>
public sealed partial class MainWindow : Window
{
    /// <summary>How long typing pauses before the canvas redraws.</summary>
    public static readonly TimeSpan RedrawDelay = TimeSpan.FromMilliseconds(200);

    private readonly TextEditor editor;
    private readonly TextEditor logView;
    private readonly DepotLog log = new();
    private readonly Button menuButton;
    private readonly NativeMenu nativeMenu = new();
    private readonly Button undoButton;
    private readonly Button redoButton;
    private readonly Button appearanceButton;
    private HudiniAppearance? appearance;
    private readonly TextBlock status;
    private readonly Image canvas;
    private readonly Panel canvasHost;
    private readonly CanvasOverlay overlay;
    private readonly ScrollViewer canvasScroll;
    private readonly Border backdropFill;
    private readonly Control backdropGroup;
    private readonly Button backdropButton;
    private readonly Button zoomButton;
    private readonly TextBlock canvasMessage;
    private readonly StackPanel crumbs;
    private readonly ScrollViewer crumbScroll;
    private readonly ToggleButton textToggle;
    private readonly ToggleButton logToggle;
    private readonly Grid centre;
    private readonly Border tabPane;
    private readonly StackPanel tabStrip;
    private readonly TextBlock sizeText;
    private readonly Button showLineButton;
    private readonly AddTray tray;
    private readonly Border hand;
    private readonly PartPicture handPicture;
    private readonly TextBlock handName;
    private readonly LineMark lineMark;
    private readonly ListBox outline;
    private readonly TextBlock outlineHint;
    private readonly TextBlock inspectorHint;
    private readonly InspectorPanel inspector;
    private readonly ScrollViewer inspectorScroll;
    private readonly DispatcherTimer redraw;
    private readonly string pictureFolder = Path.Combine(Path.GetTempPath(), $"depot-{Guid.NewGuid():N}");
    private readonly PreviewQueue? preview;
    private readonly IDisposable? renderOwner;

    // Never null: with no document open, it's one with no file.
    private OpenDocument tab = new(null);
    private bool loading;
    private bool syncingOutline;
    private bool closingConfirmed;
    private int[] outlineRows = [];
    private CanvasLook look = CanvasLook.Depot;
    private GridLength paneHeight;
    private bool isPaneExpanded;
    // The selection is following the text, or the text the selection, so neither sets the other off again.
    private bool syncingText;

    public MainWindow() : this(RendererLocation.Find()) { }

    /// <summary>A window drawing with depot-render at <paramref name="rendererPath"/>, or drawing nothing without one.</summary>
    public MainWindow(string? rendererPath) : this(rendererPath is null ? null : new Renderer(rendererPath)) { }

    private MainWindow(Renderer? renderer) : this(renderer is null ? null : renderer.RenderAsync, renderer)
    {
        if (renderer is not null)
            renderer.Said += line => log.Renderer.Info(line);
    }

    /// <summary>
    /// A window drawing with <paramref name="render"/>, such as a stand-in in tests, or nothing without one;
    /// <paramref name="owner"/> is disposed of when the window closes.
    /// </summary>
    public MainWindow(Func<RenderRequest, Task<RenderReply>>? render, IDisposable? owner = null)
    {
        AvaloniaXamlLoader.Load(this);
        editor = this.Get<TextEditor>("Editor");
        logView = this.Get<TextEditor>("LogView");
        menuButton = this.Get<Button>("MenuButton");
        undoButton = this.Get<Button>("UndoButton");
        redoButton = this.Get<Button>("RedoButton");
        appearanceButton = this.Get<Button>("AppearanceButton");
        status = this.Get<TextBlock>("Status");
        canvas = this.Get<Image>("Canvas");
        canvasHost = this.Get<Panel>("CanvasHost");
        overlay = this.Get<CanvasOverlay>("OverCanvas");
        canvasScroll = this.Get<ScrollViewer>("CanvasScroll");
        backdropFill = this.Get<Border>("BackdropFill");
        backdropGroup = this.Get<StackPanel>("BackdropGroup");
        backdropButton = this.Get<Button>("BackdropButton");
        zoomButton = this.Get<Button>("ZoomButton");
        crumbs = this.Get<StackPanel>("Crumbs");
        crumbScroll = this.Get<ScrollViewer>("CrumbScroll");
        textToggle = this.Get<ToggleButton>("TextToggle");
        logToggle = this.Get<ToggleButton>("LogToggle");
        centre = this.Get<Grid>("Centre");
        tabPane = this.Get<Border>("TabPane");
        tabStrip = this.Get<StackPanel>("TabStrip");
        sizeText = this.Get<TextBlock>("SizeText");
        scriptEditor = this.Get<TextEditor>("ScriptEditor");
        scriptHint = this.Get<TextBlock>("ScriptHint");
        scriptToggle = this.Get<ToggleButton>("ScriptToggle");
        expandToggle = this.Get<ToggleButton>("ExpandToggle");
        filesPane = this.Get<DockPanel>("FilesPane");
        files = this.Get<ListBox>("Files");
        showLineButton = this.Get<Button>("ShowLineButton");
        tray = this.Get<AddTray>("Tray");
        hand = this.Get<Border>("Hand");
        handPicture = this.Get<PartPicture>("HandPicture");
        handName = this.Get<TextBlock>("HandName");
        canvasMessage = this.Get<TextBlock>("CanvasMessage");
        outline = this.Get<ListBox>("Outline");
        outlineHint = this.Get<TextBlock>("OutlineHint");
        gameForm = this.Get<GameForm>("GameSettings");
        inspectorHint = this.Get<TextBlock>("InspectorHint");
        inspector = this.Get<InspectorPanel>("InspectorView");
        inspectorScroll = this.Get<ScrollViewer>("InspectorScroll");
        playButton = this.Get<Button>("PlayButton");
        renderOwner = owner;
        AttachGame();
        AttachGameForm();
        AttachPlayer();
        AttachScript();
        AttachScenes();

        this.Get<WindowTitleBar>("TitleBar").Attach(this, TitleBars.Merges());

        outline.ItemTemplate = OutlineRow.Template;
        lineMark = new LineMark(() => this.TryFindResource("pressed", ActualThemeVariant, out var brush) ? brush as IBrush : null);
        editor.TextArea.TextView.BackgroundRenderers.Add(lineMark);

        Menus = BuildMenus();
        NativeMenu.SetMenu(this, nativeMenu);
        foreach (var (key, modifiers, run) in (ReadOnlySpan<(Key, KeyModifiers, Action)>)
                 [
                     (Key.N, KeyModifiers.Control, () => New(BlankDocument.Window)),
                     (Key.N, KeyModifiers.Control | KeyModifiers.Shift, () => New(BlankDocument.Panel)),
                     (Key.O, KeyModifiers.Control, () => _ = ChooseAndOpenAsync()),
                     (Key.O, KeyModifiers.Control | KeyModifiers.Shift, () => OpenScene()),
                     (Key.S, KeyModifiers.Control, SaveOrAsk),
                     (Key.S, KeyModifiers.Control | KeyModifiers.Shift, () => _ = ChooseAndSaveAsAsync()),
                     (Key.S, KeyModifiers.Control | KeyModifiers.Alt, () => SaveAll()),
                     (Key.W, KeyModifiers.Control, () => _ = CloseShownAsync()),
                     (Key.W, KeyModifiers.Control | KeyModifiers.Shift, Close),
                     (Key.Tab, KeyModifiers.Control, () => GoToNext(1)),
                     (Key.Tab, KeyModifiers.Control | KeyModifiers.Shift, () => GoToNext(-1)),
                     (Key.E, KeyModifiers.Control | KeyModifiers.Shift, () => IsPaneExpanded = !IsPaneExpanded),
                     (Key.F5, KeyModifiers.None, () => Play()),
                     (Key.F5, KeyModifiers.Shift, StopPlaying),
                     (Key.Q, KeyModifiers.Control, Close),
                 ])
        {
            // Bound to the window, so they act only when the focused control, such as the editor, hasn't already.
            // Undo, Redo, and the designer's keys are the editor's and the canvas's own (OnCanvasKeyDown).
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(key, modifiers), Command = AppMenu.Command(run) });
        }

        menuButton.Click += (_, _) => ShowFlyout(Menus, menuButton, PlacementMode.BottomEdgeAlignedLeft);
        undoButton.Click += (_, _) => Undo();
        redoButton.Click += (_, _) => Redo();
        appearanceButton.Click += (_, _) => ShowAppearanceChoices();
        zoomButton.Click += (_, _) => ShowFlyout(ZoomEntries(), zoomButton, PlacementMode.TopEdgeAlignedRight);
        backdropButton.Click += (_, _) => ShowFlyout(BackdropEntries(), backdropButton, PlacementMode.TopEdgeAlignedRight);
        textToggle.Click += (_, _) => Toggle(BottomPane.Text);
        scriptToggle.Click += (_, _) => Toggle(BottomPane.Script);
        expandToggle.Click += (_, _) => IsPaneExpanded = !IsPaneExpanded;
        logToggle.Click += (_, _) => Toggle(BottomPane.Log);
        showLineButton.Click += (_, _) => ShowMistake();

        redraw = new DispatcherTimer { Interval = RedrawDelay };
        redraw.Tick += (_, _) =>
        {
            redraw.Stop();
            RequestPicture();
            ShowPanels();
        };
        editor.TextChanged += (_, _) =>
        {
            if (loading)
                return;
            ShowEdited();
            redraw.Stop();
            redraw.Start();
        };

        Highlight(editor, ".xml");
        Highlight(scriptEditor, ".lua");

        if (render is not null)
        {
            preview = new PreviewQueue(render);
            preview.Answered += ShowAnswer;
            preview.Failed += (request, exception) => ShowCanvasProblem(request, exception.Message);
        }

        AskWhereToSave = AskWhereToSaveAsync;

        canvasHost.PointerPressed += OnCanvasPressed;
        canvasHost.PointerMoved += OnCanvasMoved;
        canvasHost.PointerReleased += OnCanvasReleased;
        canvasHost.PointerCaptureLost += (_, _) => CancelDrag();
        canvasHost.PointerWheelChanged += OnCanvasWheel;
        canvasHost.KeyDown += OnCanvasKeyDown;
        canvasScroll.SizeChanged += (_, _) => ShowZoom();
        tray.Chosen += AddFromTray;
        tray.Dragged += OnTrayDragged;
        tray.Dropped += OnTrayDropped;
        tray.Cancelled += OnTrayCancelled;
        // Whatever has the keyboard, since a drag has the pointer.
        AddHandler(KeyDownEvent, (_, e) => e.Handled = e.Key == Key.Escape && CancelDrag(), RoutingStrategies.Tunnel);
        // However short the window is, the inspector keeps nearly half the side.
        var side = this.Get<Grid>("Side");
        side.SizeChanged += (_, e) => this.Get<Border>("TrayPane").MaxHeight = e.NewSize.Height * 0.55;
        editor.TextArea.Caret.PositionChanged += (_, _) => SelectAtCaret();
        outline.SelectionChanged += (_, _) =>
        {
            if (!syncingOutline)
                Select(outline.SelectedIndex >= 0 && outline.SelectedIndex < outlineRows.Length ? outlineRows[outline.SelectedIndex] : null);
        };
        outline.KeyDown += OnCanvasKeyDown;
        inspector.Commit = CommitAttribute;
        inspector.MovePlace = by => _ = by < 0 ? SendBackward() : BringForward();

        // The Log tab follows the log; depot-render's lines are logged on the thread that reads them.
        logView.Text = string.Join("\n", log.Buffer.Lines);
        Action<string> follow = line =>
        {
            if (Dispatcher.UIThread.CheckAccess())
                ShowLogLine(line);
            else
                Dispatcher.UIThread.Post(() => ShowLogLine(line));
        };
        log.Buffer.Added += follow;

        Closing += OnClosing;
        Closed += (_, _) =>
        {
            renderOwner?.Dispose();
            StopPlaying();
            foreach (var each in tabs)
                each.Picture?.Dispose();
            log.Buffer.Added -= follow;
            log.Dispose();
            try
            {
                if (Directory.Exists(pictureFolder))
                    Directory.Delete(pictureFolder, recursive: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Pictures left in the temporary folder are the system's to clear.
            }
        };
        ShowTitle();
        ShowPanels();
        ShowZoom();
    }

    /// <summary>The document open, if any.</summary>
    public DocumentFile? Document => tab.File;

    /// <summary>The text being edited.</summary>
    public string Text => editor.Text;

    /// <summary>Whether the document or its script differs from what's saved.</summary>
    public bool HasUnsavedChanges => tab.HasUnsavedChanges;

    /// <summary>The look the canvas draws in.</summary>
    public CanvasLook Look
    {
        get => look;
        set
        {
            look = value;
            RequestPicture();
            RefreshMenus();
        }
    }

    /// <summary>The newest picture shown, and where Hudini placed what it shows.</summary>
    public FrameMap? Frames => tab.Frames;

    /// <summary>Where each element of the document was drawn, or <see langword="null"/> when it can't be designed.</summary>
    public DesignMap? Map => tab.Map;

    /// <summary>
    /// The text as a document, with what Hudini reads from it or why it refuses it; <see langword="null"/> without
    /// one open, and for a <c>.uis</c> file or a <c>game.xml</c>, which aren't designed.
    /// </summary>
    public UIDocument? Design
    {
        get
        {
            if (Document is not { IsUis: false } || tab.IsGameFile)
                return null;
            if (tab.Design is null || tab.Design.Text != editor.Text || !ReferenceEquals(tab.Design.Appearance, appearance))
                tab.Design = UIDocument.Read(editor.Text, appearance);
            return tab.Design;
        }
    }

    /// <summary>
    /// The Hudini appearance file documents are read and drawn with, as a game reads its windows, or
    /// <see langword="null"/> for none. A <c>.uis</c> file is read without one, as Hudini reads it.
    /// </summary>
    public string? AppearancePath { get; private set; }

    /// <summary>
    /// Reads documents with the appearance at <paramref name="path"/> from now on, or with none for
    /// <see langword="null"/>, and draws the open one again. An appearance Hudini wouldn't read is refused, saying why
    /// in the status bar, and the one in use stays.
    /// </summary>
    /// <returns>Whether the appearance is in use.</returns>
    public bool UseAppearance(string? path)
    {
        HudiniAppearance? loaded = null;
        string? fullPath = null;
        if (path is not null)
        {
            try
            {
                fullPath = Path.GetFullPath(path);
                loaded = HudiniAppearance.Load(fullPath);
            }
            catch (Exception exception) when (exception is UIScriptException or IOException or UnauthorizedAccessException or ArgumentException)
            {
                // What stands in is said, since nothing else on screen changes.
                var name = Path.GetFileName(path);
                ShowStatus(AppearancePath is { } kept
                    ? Words.Get(TextKeys.StatusAppearanceRefused, name, exception.Message, Path.GetFileName(kept))
                    : Words.Get(TextKeys.StatusAppearanceRefusedNone, name, exception.Message), isProblem: true);
                return false;
            }
        }

        appearance = loaded;
        AppearancePath = fullPath;
        RefreshMenus();
        appearanceButton.Content = Game is not null ? Words.Get(TextKeys.ItemGameSettings) : fullPath is null
            ? Words.Get(TextKeys.BarNoAppearance)
            : Words.Get(TextKeys.BarAppearance, Path.GetFileName(fullPath));
        ToolTip.SetTip(appearanceButton, Game is not null ? Words.Get(TextKeys.BarGameAppearanceTip) : fullPath ?? Words.Get(TextKeys.BarAppearanceTip));
        tab.Design = null;
        RequestPicture();
        ShowPanels();
        Remember();
        return true;
    }

    private async Task ChooseAppearanceAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Words.Get(TextKeys.ChooseAppearance),
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType(Words.Get(TextKeys.FilesAppearance)) { Patterns = ["*.xml"] }],
        });
        if (files is [var file] && file.TryGetLocalPath() is { } path)
            UseAppearance(path);
    }

    /// <summary>The selected element, by its index among the document's elements, or <see langword="null"/>.</summary>
    public int? Selection => tab.Selection;

    /// <summary>The tab and pane the canvas shows, which follow the selection.</summary>
    public ShownParts Shown => tab.Shown;

    /// <summary>The inspector, for tests to read and edit.</summary>
    public InspectorPanel Inspector => inspector;

    /// <summary>The Log tab's lines, oldest first.</summary>
    public IReadOnlyList<string> LogLines => log.Buffer.Lines;

    /// <summary>depot-render answered for the open document, after the canvas and status bar show it.</summary>
    public event Action<RenderRequest, RenderReply>? Answered;

    /// <summary>Opens a document in a tab, or goes to its tab if it's open.</summary>
    /// <returns>Whether it opened; when it didn't, the reason is in the status bar.</returns>
    public bool Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (TabOf(Path.GetFullPath(path)) is { } already)
        {
            GoTo(already);
            return true;
        }

        if (Path.GetExtension(path).Equals(".lua", StringComparison.OrdinalIgnoreCase))
            return OpenScript(Path.GetFullPath(path));

        DocumentFile opened;
        try
        {
            opened = DocumentFile.Open(path);
        }
        catch (DocumentException exception)
        {
            ShowStatus(exception.Message, isProblem: true);
            return false;
        }

        Show(opened);
        return true;
    }

    /// <summary>Shows a document that's been opened, such as from the welcome window, in a tab.</summary>
    public void Show(DocumentFile opened)
    {
        ArgumentNullException.ThrowIfNull(opened);
        AddTab(opened, opened.IsReadOnly ? Words.Get(TextKeys.StatusUis, opened.Name) : "");
        Remember();
    }

    /// <summary>Where the documents opened here are listed for next time, or <see langword="null"/> to list none, as in tests.</summary>
    public RecentDocuments? Recent { get; init; }

    // Lists the open document, with what's needed to read it again. A list that can't be written costs no work, so it's
    // only logged.
    private void Remember()
    {
        // What's in a game is found through the game.
        if (Recent is null || tab.IsGameFile || Document is not { Path: { } path } || Game?.Holds(path) == true)
            return;
        var kind = Design?.Xml is { } xml && RootOf(xml) is { } root ? xml.Children[root].Name : null;
        if (Recent.Add(new RecentDocument(path, DateTimeOffset.Now, kind, Document.IsUis ? null : AppearancePath)) is { } problem)
            log.Depot.Warn(Words.Get(TextKeys.LogRecentFailed, problem));
    }

    /// <summary>
    /// Starts an untitled document from <paramref name="text"/>, such as <see cref="BlankDocument.Window"/>, in a tab.
    /// Save asks where it goes.
    /// </summary>
    public void New(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        AddTab(DocumentFile.Untitled(text), "");
    }

    /// <summary>
    /// Saves the text to <paramref name="path"/> and edits the document there from now on, keeping Undo's history.
    /// A file already there is replaced; the save dialog asks first. A <c>.uis</c> file is never written.
    /// </summary>
    /// <returns>Whether it saved; when it didn't, the reason is in the status bar.</returns>
    public bool SaveAs(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!CanSaveAs || Document is not { } open)
            return false;
        if (TabOf(Path.GetFullPath(path)) is { } other && other != tab)
        {
            ShowStatus(Words.Get(TextKeys.StatusSaveAsOpen, Path.GetFileName(path)), isProblem: true);
            return false;
        }

        try
        {
            // Its script goes along, beside the copy.
            var script = ScriptGoingTo(path);
            tab.File = open.SaveAs(path, editor.Text);
            script?.Save(tab.ScriptText.Text);
        }
        catch (DocumentException exception)
        {
            ShowStatus(exception.Message, isProblem: true);
            return false;
        }

        GiveScript(tab);
        ShowScript();
        FindFiles();

        ShowEdited();
        // The document has a folder now, or a different one, where its images are found.
        RequestPicture();
        Remember();
        ShowSaved(Document!.Name);
        return true;
    }

    // A game.xml is one by its name and place.
    private bool CanSaveAs => Document is { IsReadOnly: false } && !tab.IsGameFile;

    /// <summary>Asks where to save the document, giving the file to write, or <see langword="null"/>; tests answer it themselves.</summary>
    public Func<Task<string?>> AskWhereToSave { get; set; }

    /// <summary>
    /// Saves the text to the document exactly as it is, even text Hudini would refuse, which the status bar then
    /// warns of.
    /// </summary>
    /// <returns>Whether it saved; when it didn't, the reason is in the status bar.</returns>
    public bool Save()
    {
        // An untitled document is saved with Save As.
        if (tab.Main is not { IsReadOnly: false, IsUntitled: false } open)
            return false;
        FinishSettings();
        TakeChanges();
        string[] changed = [.. tab.UnsavedNames];
        if (SaveTab(tab) is { } problem)
        {
            ShowEdited();
            ShowStatus(problem, isProblem: true);
            _ = NoticeChangesAsync();
            return false;
        }

        var unplayable = tab.IsGameFile ? ReadGameAgain() ?? ShownGame?.Stopping?.Message : null;
        FindFiles();
        ShowEdited();
        if (unplayable is not null)
            ShowStatus(Words.Get(TextKeys.StatusSavedGameUnplayable, open.Name, unplayable), isProblem: true);
        else
            ShowSaved(changed.Length > 0 ? string.Join(", ", changed) : open.Name);
        return true;
    }

    // Says a document was saved, and warns if Hudini wouldn't read what was.
    private void ShowSaved(string saved)
    {
        if (Design?.Problem is { } problem)
            ShowStatus(Words.Get(TextKeys.StatusSavedUnreadable, saved, problem.Message), isProblem: true);
        else
            ShowStatus(Words.Get(TextKeys.StatusSaved, saved), isProblem: false);
    }

    // Save, as the menu and Ctrl+S have it: an untitled document asks where it goes.
    private void SaveOrAsk()
    {
        if (Document is { IsUntitled: true })
            _ = ChooseAndSaveAsAsync();
        else
            Save();
    }

    /// <summary>Asks where the document goes, and saves it there.</summary>
    /// <returns>Whether it was saved; not choosing a file is not saving.</returns>
    private async Task<bool> ChooseAndSaveAsAsync()
    {
        if (!CanSaveAs)
            return false;
        return await AskWhereToSave() is { } path && SaveAs(DocumentFile.WithUixExtension(path));
    }

    private async Task<string?> AskWhereToSaveAsync()
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Words.Get(TextKeys.ChooseSaveAs),
            SuggestedFileName = Document?.Name,
            // A new document in a game belongs in the game.
            SuggestedStartLocation = Document is { IsUntitled: true } && Game is not null ? await StorageProvider.TryGetFolderFromPathAsync(Game.Folder) : null,
            DefaultExtension = "uix",
            ShowOverwritePrompt = true,
            // macOS knows no type for .uix, so its panel doesn't see the extension in a typed name and adds it again
            // (chat.uix.uix). Without a filter it keeps the name as typed, and Depot adds .uix to a bare name.
            FileTypeChoices = OperatingSystem.IsMacOS() ? null : [new FilePickerFileType(Words.Get(TextKeys.FilesUix)) { Patterns = ["*.uix"] }],
        });
        return file?.TryGetLocalPath();
    }

    /// <summary>
    /// Undoes the last change to the text, typed or designed, and redraws; or the last to the script, when that's what
    /// was being written.
    /// </summary>
    public void Undo()
    {
        if (IsWritingScript)
        {
            scriptEditor.Undo();
            return;
        }

        if (!editor.CanUndo)
            return;
        var selected = SelectedElement;
        editor.Undo();
        ShowUndone(selected);
    }

    /// <summary>Redoes what <see cref="Undo"/> undid, and redraws.</summary>
    public void Redo()
    {
        if (IsWritingScript)
        {
            scriptEditor.Redo();
            return;
        }

        if (!editor.CanRedo)
            return;
        var selected = SelectedElement;
        editor.Redo();
        ShowUndone(selected);
    }

    private FlatXmlElement? SelectedElement =>
        Selection is { } element && Design?.Xml is { } xml && element < xml.Children.Count ? xml.Children[element] : null;

    private void ShowUndone(FlatXmlElement? selected)
    {
        // What came or went before it moved it along, and it's still what's selected.
        if (selected?["name"] is { } name && Design?.Xml is { } xml)
        {
            var now = xml.Children.ToList().FindIndex(each => each.Name == selected.Name && each["name"] == name);
            if (now >= 0)
                tab.Selection = now;
        }

        RedrawNow();
        // The editor goes to its caret, which designing never moves, so go back to what's selected unless someone's typing.
        if (!editor.TextArea.IsKeyboardFocusWithin)
            ShowSelectedLine();
    }

    /// <summary>Selects an element, by its index among the document's elements, or nothing.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The document has no such element.</exception>
    public void Select(int? element) => Select(element, isInView: false);

    // What was pressed on the canvas is in view already, so its page stays where it was scrolled to.
    private void Select(int? element, bool isInView)
    {
        if (element is { } index && (Design?.Xml is not { } xml || index < 0 || index >= xml.Children.Count))
            throw new ArgumentOutOfRangeException(nameof(element), element, "The document has no such element.");
        tab.Selection = element;

        // Something in a tab or pane that isn't shown, or scrolled away, is drawn once it's asked for; its outline
        // follows the picture.
        if (Design is { IsEditable: true } current)
        {
            var shown = Shown.Selecting(current, element);
            var isElsewhere = shown != Shown;
            tab.Shown = shown;
            if ((!isInView && element is { } onPage && tab.Scroll.Reveal(current, onPage, Map)) || isElsewhere)
                RequestPicture();
        }

        ShowSelection();
        ShowPanels();
        ShowSelectedLine();
    }

    /// <summary>
    /// Shows an edited document, such as one the designer changed, by replacing only the text that changed, so the
    /// editor keeps its place and Undo takes the edit back, and redraws now.
    /// </summary>
    /// <exception cref="InvalidOperationException">No document Depot designs is open.</exception>
    public void Apply(UIDocument edited)
    {
        ArgumentNullException.ThrowIfNull(edited);
        if (Document is not { IsReadOnly: false })
            throw new InvalidOperationException("Open a UIScript document before designing one.");

        isInScript = false;
        ReplaceText(editor.Document, edited.Text);
        tab.Design = edited;
        // The last picture still says where everything that didn't change is, so edits can go on from it until the next.
        tab.Map = Frames is { } frames && edited.IsEditable ? new DesignMap(edited, frames) : null;
        RedrawNow();
    }

    // Commits an inspector change to the selected element, or gives the reason it can't be made.
    private string? CommitAttribute(string attribute, string? value)
    {
        if (Selection is not { } element || Design is not { IsEditable: true } current)
            return Words.Get(TextKeys.InspectorSelectFirst);

        try
        {
            var edited = DesignEdits.SetAttribute(current, element, attribute, value, Map, KindOf);
            // Its page was scrolled to it by its old name.
            if (attribute == "name" && FrameEdit.IsFramed(current.Xml!.Children[element].Name)
                && current.Xml.Children[element]["name"] is { } from && edited.Xml?.Children[element]["name"] is { } to)
            {
                tab.Scroll.Rename(from, to);
            }

            Apply(edited);
            ShowPanels();
            return null;
        }
        catch (Exception exception) when (exception is UIScriptException or ArgumentException)
        {
            return exception.Message;
        }
    }

    /// <summary>
    /// Puts edited text in an editor by replacing only what changed, so the editor keeps its place and its Undo
    /// takes the change back.
    /// </summary>
    private static void ReplaceText(AvaloniaEdit.Document.TextDocument document, string text)
    {
        var current = document.Text;
        var prefix = 0;
        var limit = Math.Min(current.Length, text.Length);
        while (prefix < limit && current[prefix] == text[prefix])
            prefix++;
        var suffix = 0;
        while (suffix < limit - prefix && current[^(suffix + 1)] == text[^(suffix + 1)])
            suffix++;

        document.Replace(prefix, current.Length - prefix - suffix, text.Substring(prefix, text.Length - prefix - suffix));
    }

    private void RedrawNow()
    {
        redraw.Stop();
        RequestPicture();
        ShowPanels();
    }

    private async Task ChooseAndOpenAsync()
    {
        if (await OpenDialog.AskAsync(this) is { } path)
            await OpenAnyAsync(path);
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        FinishSettings();
        if (closingConfirmed || UnsavedNames.Count == 0)
            return;
        e.Cancel = true;
        try
        {
            if (await LetGoOfAsync(tabs))
            {
                closingConfirmed = true;
                Close();
            }
        }
        catch (Exception exception)
        {
            // Asking failed, so the window stays open and the work with it.
            ShowStatus(Words.Get(TextKeys.StatusUnsavedFailed, exception.Message), isProblem: true);
        }
    }

    private void RequestPicture() => RequestPicture(editor.Text);

    // A .uis file is drawn from disk, as Hudini reads it; a UIScript document from its text, saved or not, or from
    // a drag's text before it reaches the editor.
    private void RequestPicture(string text)
    {
        if (Document is not { } open || tab.IsGameFile)
            return;
        if (preview is null)
        {
            canvasMessage.Text = Words.Get(TextKeys.CanvasNoRenderer, RendererLocation.Variable);
            canvasMessage.IsVisible = true;
            return;
        }

        Directory.CreateDirectory(pictureFolder);
        var shown = !open.IsUis && Design is { } current ? Shown.In(current) : new ShownParts();
        preview.Request(new RenderRequest
        {
            Document = open.IsUis ? null : text,
            Path = open.IsUis ? open.Path : null,
            Format = open.IsUis ? "uis" : "uix",
            Theme = Look.Name(),
            Title = Path.GetFileNameWithoutExtension(open.Name),
            // An untitled document has no folder, so its images and strings aren't found until it's saved.
            Directory = open.Path is null ? null : Path.GetDirectoryName(open.Path),
            Game = Game?.Holds(open.Path) == true ? Game.Folder : null,
            Appearance = open.IsUis ? null : AppearancePath,
            Tab = shown.Tab,
            Pane = shown.Pane,
            Scroll = !open.IsUis && Design is { } paged ? tab.Scroll.OffsetsIn(paged) : null,
            Reveal = !open.IsUis && Design is { } scrolled ? tab.Scroll.In(scrolled) : null,
            Output = Path.Combine(pictureFolder, "canvas.png"),
            DocumentId = tab.Id,
        });
    }

    private void ShowAnswer(RenderRequest request, RenderReply reply)
    {
        if (request.DocumentId != tab.Id)
            return;
        if (reply.Error is { } error)
        {
            ShowCanvasProblem(request, error);
            Answered?.Invoke(request, reply);
            return;
        }

        Bitmap picture;
        try
        {
            // Read whole, so the file is free for the next picture.
            using MemoryStream bytes = new(File.ReadAllBytes(request.Output));
            picture = new Bitmap(bytes);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            ShowCanvasProblem(request, Words.Get(TextKeys.StatusPictureUnreadable, exception.Message));
            Answered?.Invoke(request, reply);
            return;
        }

        var old = tab.Picture;
        (tab.Picture, canvas.Source) = (picture, picture);
        canvas.Opacity = 1;
        old?.Dispose();
        canvasMessage.IsVisible = false;
        tab.Frames = reply.Frames;
        foreach (var (level, message) in DrawNotes.New(tab.NotedFrames, reply.Frames!, Document!.Name))
            log.Hudini.Log(level, message);
        tab.NotedFrames = reply.Frames;
        tab.Map = Design is { IsEditable: true } current ? new DesignMap(current, reply.Frames!) : null;
        ShowZoom();
        ShowBackdrop();
        ShowSize();
        if (drag is null && carried is null)
        {
            var described = Describe(reply.Frames!, Document);
            ShowStatus(described.Length == 0 && takenIn is { } taken && request.Document == Text ? taken : described, isProblem: false);
            if (request.Document == Text)
                takenIn = null;
            ShowSelection();
        }

        Answered?.Invoke(request, reply);
    }

    // The last good picture stays, faded, so the layout doesn't jump while a typo is fixed.
    private void ShowCanvasProblem(RenderRequest request, string message)
    {
        if (request.DocumentId != tab.Id)
            return;
        canvas.Opacity = canvas.Source is null ? 1 : 0.4;
        canvasMessage.IsVisible = canvas.Source is null;
        canvasMessage.Text = message;
        tab.Map = null;
        ShowSelection();
        ShowStatus(message, isProblem: true);
    }

    /// <summary>What the status bar says about a picture: anything Hudini left out or couldn't find, or else the tab and pane shown.</summary>
    public static string Describe(FrameMap frames, DocumentFile? document)
    {
        ArgumentNullException.ThrowIfNull(frames);
        List<string> notes = [];
        if (document is { IsReadOnly: true })
            notes.Add(Words.Get(TextKeys.StatusUis, document.Name));
        if (frames.IgnoredAttributes.Count > 0)
            notes.Add(Words.Get(TextKeys.StatusIgnored, string.Join(", ", frames.IgnoredAttributes)));
        if (frames.MissingImages.Count > 0)
            notes.Add(Words.Get(TextKeys.StatusMissingImages, string.Join(", ", frames.MissingImages)));
        if (frames.MissingStrings.Count > 0)
            notes.Add(frames.MissingStrings.Count == 1 ? Words.Get(TextKeys.StatusMissingString) : Words.Get(TextKeys.StatusMissingStrings, frames.MissingStrings.Count));
        // An untitled document has no folder to find them in yet.
        if (document is { IsUntitled: true } && (frames.MissingImages.Count > 0 || frames.MissingStrings.Count > 0))
            notes.Add(Words.Get(TextKeys.StatusUntitled));
        if (frames.Notes.Count > 0)
            notes.Add(frames.Notes.Count == 1 ? Words.Get(TextKeys.StatusUisPart) : Words.Get(TextKeys.StatusUisParts, frames.Notes.Count));
        if (notes.Count > 0)
            return string.Join(" ", notes);
        return (frames.Tab, frames.Pane) switch
        {
            ({ } tab, { } pane) => Words.Get(TextKeys.StatusTabPane, tab, pane),
            ({ } tab, null) => Words.Get(TextKeys.StatusTab, tab),
            (null, { } pane) => Words.Get(TextKeys.StatusPane, pane),
            _ => "",
        };
    }

    /// <summary>
    /// Shows the document's elements in the outline, and the selected one's attributes in the inspector. A document
    /// Hudini refuses stays listed but can't be designed until it reads.
    /// </summary>
    private void ShowPanels()
    {
        var current = Design;
        var xml = current?.Xml;
        if (Selection is { } selected && (xml is null || selected >= xml.Children.Count))
            tab.Selection = null;

        var editable = current is { IsEditable: true };
        tray.IsEnabled = editable;
        (undoButton.IsEnabled, redoButton.IsEnabled) = (CanUndo, CanRedo);

        syncingOutline = true;
        try
        {
            outlineRows = xml is null ? [] : [.. Enumerable.Range(0, xml.Children.Count)];
            // New rows take the keyboard away from the old ones, so they're only made when the rows say something else.
            OutlineRow[] rows = xml is null ? [] : [.. outlineRows.Select(row => OutlineRow.For(xml, row))];
            var hadKeyboard = outline.IsKeyboardFocusWithin;
            var isChanged = outline.ItemsSource is not OutlineRow[] shown || !shown.SequenceEqual(rows);
            if (isChanged)
                outline.ItemsSource = rows;
            outline.SelectedIndex = Selection is { } row ? Array.IndexOf(outlineRows, row) : -1;
            if (isChanged && hadKeyboard)
                Dispatcher.UIThread.Post(FocusOutline, DispatcherPriority.Loaded);
        }
        finally
        {
            syncingOutline = false;
        }

        inspectorHint.Text = tab.IsScriptAlone ? Words.Get(TextKeys.HintScript)
            : Document is null ? Words.Get(TextKeys.HintNoDocument)
            : Document.IsUis ? Words.Get(TextKeys.HintUis)
            : tab.IsGameFile ? ""
            : !editable ? Words.Get(TextKeys.HintUnreadable, current?.Problem?.Message ?? "")
            : Selection is null ? Words.Get(TextKeys.HintSelect)
            : "";
        inspectorHint.IsVisible = inspectorHint.Text.Length > 0;
        inspector.Show(xml, editable ? Selection : null, appearance);
        ShowProperties();
        ShowScriptHint();
        ShowScriptPlaces();
        ShowGameForm();
        ShowCrumbs(xml);
        ShowBackdrop();
        ShowTabs();
        ShowMistakeButton();
        lineMark.Line = Selection is { } marked ? xml?.Children[marked].Line : null;
        editor.TextArea.TextView.InvalidateLayer(lineMark.Layer);
        RefreshMenus();
    }

    // What the selection is in, from the outermost to itself. The window holds everything, though the text has it beside
    // the rest rather than around it, so it comes first.
    private void ShowCrumbs(FlatXmlDocument? xml)
    {
        List<int> path = [];
        for (var at = Selection ?? UIDocument.Root; at != UIDocument.Root && xml is not null; at = xml.Children[at].Parent)
            path.Insert(0, at);
        if (path.Count > 0 && RootOf(xml!) is { } root && path[0] != root && FrameEdit.Placement(Design!, path[^1]) is not null)
            path.Insert(0, root);

        crumbs.Children.Clear();
        foreach (var element in path)
        {
            if (crumbs.Children.Count > 0)
                crumbs.Children.Add(new TextBlock { Text = "›", Classes = { "secondary", "caption" }, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
            Button crumb = new() { Content = AppMenu.Words(xml!.Children[element]["name"] ?? xml.Children[element].Name), Classes = { "crumb" } };
            crumb.Classes.Set("current", element == path[^1]);
            crumb.Click += (_, _) =>
            {
                canvasHost.Focus();
                Select(element);
            };
            crumbs.Children.Add(crumb);
        }

        Dispatcher.UIThread.Post(crumbScroll.ScrollToEnd, DispatcherPriority.Loaded);
    }

    private static int? RootOf(FlatXmlDocument xml)
    {
        for (var index = 0; index < xml.Children.Count; index++)
        {
            if (UIScriptSchema.Roots.Contains(xml.Children[index].Name))
                return index;
        }

        return null;
    }

    /// <summary>What's under the canvas: the text, the log, or nothing, which leaves the canvas all the room.</summary>
    public BottomPane ShownPane { get; private set; } = BottomPane.Text;

    /// <summary>
    /// Whether the pane under the canvas has the whole middle, for writing something long. Putting the pane away brings
    /// the canvas back.
    /// </summary>
    public bool IsPaneExpanded
    {
        get => isPaneExpanded;
        set
        {
            if (tab.IsScriptAlone)
            {
                expandToggle.IsChecked = true;
                return;
            }

            // The room is for a pane, so asking for it with none there shows the text.
            if (value && ShownPane == BottomPane.None)
                Toggle(BottomPane.Text);
            if (value != isPaneExpanded)
                LayOutPane(ShownPane, value);
        }
    }

    /// <summary>Shows a pane under the canvas in place of the one there, or puts it away if it's the one there.</summary>
    public void Toggle(BottomPane pane)
    {
        var next = ShownPane == pane ? BottomPane.None : pane;
        // A game.xml has no script.
        if (tab.IsGameFile && next == BottomPane.Script)
            return;
        if (tab.IsScriptAlone)
        {
            // There's no canvas to give the room back to, and no text but the script.
            LayOutPane(next == BottomPane.Log ? next : BottomPane.Script, isExpanded: true);
            return;
        }

        LayOutPane(next, isPaneExpanded && next != BottomPane.None);
    }

    private void LayOutPane(BottomPane pane, bool isExpanded)
    {
        var (room, row) = (centre.RowDefinitions[0], centre.RowDefinitions[2]);
        // How tall someone made it, for when it's back under the canvas.
        if (ShownPane != BottomPane.None && !isPaneExpanded)
            paneHeight = row.Height;
        (ShownPane, isPaneExpanded) = (pane, isExpanded);
        var isShown = pane != BottomPane.None;
        var isUnder = isShown && !isExpanded;
        room.Height = isExpanded ? new GridLength(0) : GridLength.Star;
        row.Height = isUnder ? paneHeight : isShown ? GridLength.Star : new GridLength(0);

        this.Get<Panel>("CanvasPane").IsVisible = !isExpanded;
        this.Get<Border>("PaneEdge").IsVisible = this.Get<GridSplitter>("PaneSplitter").IsVisible = isUnder;
        this.Get<Panel>("PaneHolder").IsVisible = isShown;
        editor.IsVisible = pane == BottomPane.Text;
        scriptEditor.IsVisible = pane == BottomPane.Script;
        logView.IsVisible = pane == BottomPane.Log;
        textToggle.IsChecked = pane == BottomPane.Text;
        scriptToggle.IsChecked = pane == BottomPane.Script;
        logToggle.IsChecked = pane == BottomPane.Log;
        expandToggle.IsChecked = isExpanded;
        textToggle.IsEnabled = expandToggle.IsEnabled = !tab.IsScriptAlone;
        scriptToggle.IsEnabled = !tab.IsGameFile;
        if (pane != BottomPane.Script)
            isInScript = false;
        ShowScriptHint();
        ShowEdited();
        ShowMistakeButton();
        ShowSelectedLine();
        RefreshMenus();
    }

    // The line what's wrong with the text is on.
    private int? ProblemLine => Design?.Problem?.Line ?? (ShownGame is { } game ? (game.Stopping ?? game.Problems.FirstOrDefault())?.Line : null);

    // A mistake can only be fixed in the text, so while the text is put away there's a way to it.
    private void ShowMistakeButton()
    {
        var line = ProblemLine;
        showLineButton.IsVisible = (line is not null && ShownPane != BottomPane.Text) || mistakeShown is not null;
        // What's wrong with the document is why it can't be designed, so it comes first.
        if (line is { } number && ShownPane != BottomPane.Text)
            showLineButton.Content = Words.Get(TextKeys.StatusShowLine, number);
        else if (mistakeShown is { } mistake)
            showLineButton.Content = Words.Get(TextKeys.StatusShowScriptLine, Path.GetFileName(mistake.Path), mistake.Line);
    }

    private void ShowMistake()
    {
        if (ProblemLine is not { } line || ShownPane == BottomPane.Text)
        {
            GoToPlayMistake();
            return;
        }

        Toggle(BottomPane.Text);
        editor.TextArea.Caret.Line = Math.Clamp(line, 1, editor.Document.LineCount);
        editor.TextArea.Caret.Column = 1;
        editor.ScrollTo(line, 1);
        editor.TextArea.Focus();
    }

    // Brings the selected element's line into view in the text, unless it was the text that selected it.
    private void ShowSelectedLine()
    {
        if (!syncingText && ShownPane == BottomPane.Text && lineMark.Line is { } line && line <= editor.Document.LineCount)
            editor.ScrollTo(line, 1);
    }

    // Moving through the text selects what's there. Typing doesn't, since the text comes and goes as a document then.
    private void SelectAtCaret()
    {
        if (loading || syncingText || !editor.TextArea.IsKeyboardFocusWithin || editor.Document.IsInUpdate || Design is not { IsEditable: true, Xml: { } xml })
            return;
        var offset = editor.CaretOffset;
        int? at = null;
        for (var index = 0; index < xml.Children.Count; index++)
        {
            // What's in something comes after it, so the last that holds the caret is the innermost.
            if (xml.Children[index].Source is { } source && offset >= source.Span.Start && offset <= source.Span.End)
                at = index;
        }

        if (at is null || at == Selection)
            return;
        syncingText = true;
        try
        {
            Select(at);
        }
        finally
        {
            syncingText = false;
        }
    }

    // Gives the keyboard to the selected row, once it's been made.
    private void FocusOutline()
    {
        if (outline.SelectedIndex >= 0 && outline.ContainerFromIndex(outline.SelectedIndex) is { } row)
            row.Focus();
        else
            outline.Focus();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // Where the desktop shows the menus in its own menu bar, ☰ would only repeat them.
        if (change.Property == NativeMenu.IsNativeMenuExportedProperty && menuButton is not null)
            menuButton.IsVisible = !NativeMenu.GetIsNativeMenuExported(this);
    }

    /// <summary>Adds a logged line to the Log tab, keeping it to the log's length, and scrolls to it.</summary>
    private void ShowLogLine(string line)
    {
        var text = logView.Document;
        text.Insert(text.TextLength, text.TextLength == 0 ? line : "\n" + line);
        if (text.LineCount > LogBuffer.Capacity)
            text.Remove(0, text.GetLineByNumber(text.LineCount - LogBuffer.Capacity + 1).Offset);
        logView.ScrollToEnd();
    }

    private void ShowStatus(string message, bool isProblem)
    {
        status.Text = message;
        status.Classes.Set("problem", isProblem);
    }

    private void ShowSize() =>
        sizeText.Text = Frames is { } frames ? Words.Get(TextKeys.StatusSize, $"{frames.Width:0}", $"{frames.Height:0}") : null;

    private void ShowEdited()
    {
        ShowTabs();
        RefreshMenus();
        (undoButton.IsEnabled, redoButton.IsEnabled) = (CanUndo, CanRedo);
        ShowTitle();
    }

    private bool CanUndo => IsWritingScript ? scriptEditor.CanUndo : editor.CanUndo && Document is { IsReadOnly: false };

    private bool CanRedo => IsWritingScript ? scriptEditor.CanRedo : editor.CanRedo && Document is { IsReadOnly: false };

    private void ShowTitle()
    {
        var shown = tab.Main is not { } main ? Game?.Name ?? Words.Get(TextKeys.AppName)
            : Game?.Holds(main.Path) == true ? Words.Get(TextKeys.TitleInGame, main.Name, Game.Name)
            : main.Name;
        Title = Words.Get(HasUnsavedChanges ? TextKeys.TitleDocumentEdited : TextKeys.TitleDocument, shown);
        ShowGameOffer();
    }

    // Highlighting in colors that follow Depot's light or dark look.
    private void Highlight(TextEditor shown, string extension)
    {
        RegistryOptions options = new(HighlightTheme());
        var highlighting = shown.InstallTextMate(options);
        highlighting.SetGrammar(options.GetScopeByLanguageId(options.GetLanguageByExtension(extension).Id));
        ActualThemeVariantChanged += (_, _) => highlighting.SetTheme(options.LoadTheme(HighlightTheme()));
    }

    private ThemeName HighlightTheme() => ActualThemeVariant == ThemeVariant.Dark ? ThemeName.DarkPlus : ThemeName.LightPlus;
}

/// <summary>What can be under the canvas.</summary>
public enum BottomPane
{
    /// <summary>Nothing: the canvas has the room.</summary>
    None,

    /// <summary>The document's text.</summary>
    Text,

    /// <summary>The document's script, in a game.</summary>
    Script,

    /// <summary>What Hudini and <c>depot-render</c> said.</summary>
    Log,
}
