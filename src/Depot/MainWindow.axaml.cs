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
/// <remarks>MainWindow.Canvas.cs has the canvas and what's done on it, and MainWindow.Menus.cs the menus.</remarks>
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
    private readonly TextBlock sizeText;
    private readonly Button showLineButton;
    private readonly AddTray tray;
    private readonly Border hand;
    private readonly PartPicture handPicture;
    private readonly TextBlock handName;
    private readonly LineMark lineMark;
    private readonly ListBox outline;
    private readonly TextBlock inspectorHint;
    private readonly InspectorPanel inspector;
    private readonly DispatcherTimer redraw;
    private readonly string pictureFolder = Path.Combine(Path.GetTempPath(), $"depot-{Guid.NewGuid():N}");
    private readonly PreviewQueue? preview;
    private readonly IDisposable? renderOwner;

    private DocumentFile? document;
    private int documentId;
    private bool loading;
    private bool syncingOutline;
    private bool closingConfirmed;
    private UIDocument? design;
    private int[] outlineRows = [];
    private CanvasLook look = CanvasLook.Depot;
    private GridLength paneHeight;
    // The selection is following the text, or the text the selection, so neither sets the other off again.
    private bool syncingText;
    private readonly PageScroll scroll = new();
    // The picture before, of the open document, so a draw's notes are logged when they appear, not at every redraw.
    private FrameMap? notedFrames;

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
        sizeText = this.Get<TextBlock>("SizeText");
        showLineButton = this.Get<Button>("ShowLineButton");
        tray = this.Get<AddTray>("Tray");
        hand = this.Get<Border>("Hand");
        handPicture = this.Get<PartPicture>("HandPicture");
        handName = this.Get<TextBlock>("HandName");
        canvasMessage = this.Get<TextBlock>("CanvasMessage");
        outline = this.Get<ListBox>("Outline");
        inspectorHint = this.Get<TextBlock>("InspectorHint");
        inspector = this.Get<InspectorPanel>("InspectorView");
        renderOwner = owner;

        this.Get<WindowTitleBar>("TitleBar").Attach(this, TitleBars.Merges());

        outline.ItemTemplate = OutlineRow.Template;
        lineMark = new LineMark(() => this.TryFindResource("pressed", ActualThemeVariant, out var brush) ? brush as IBrush : null);
        editor.TextArea.TextView.BackgroundRenderers.Add(lineMark);

        Menus = BuildMenus();
        NativeMenu.SetMenu(this, nativeMenu);
        foreach (var (key, modifiers, run) in (ReadOnlySpan<(Key, KeyModifiers, Action)>)
                 [
                     (Key.N, KeyModifiers.Control, () => _ = NewAsync(BlankDocument.Window)),
                     (Key.N, KeyModifiers.Control | KeyModifiers.Shift, () => _ = NewAsync(BlankDocument.Panel)),
                     (Key.O, KeyModifiers.Control, () => _ = ChooseAndOpenAsync()),
                     (Key.S, KeyModifiers.Control, SaveOrAsk),
                     (Key.S, KeyModifiers.Control | KeyModifiers.Shift, () => _ = ChooseAndSaveAsAsync()),
                     (Key.W, KeyModifiers.Control, Close),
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
        appearanceButton.Click += (_, _) => ShowFlyout([.. AppearanceEntries(), new MenuSeparator(), .. LookEntries()], appearanceButton, PlacementMode.BottomEdgeAlignedRight);
        zoomButton.Click += (_, _) => ShowFlyout(ZoomEntries(), zoomButton, PlacementMode.TopEdgeAlignedRight);
        backdropButton.Click += (_, _) => ShowFlyout(BackdropEntries(), backdropButton, PlacementMode.TopEdgeAlignedRight);
        textToggle.Click += (_, _) => Toggle(BottomPane.Text);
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

        // XML highlighting, in colors that follow Depot's light or dark look.
        RegistryOptions highlightOptions = new(HighlightTheme());
        var highlighting = editor.InstallTextMate(highlightOptions);
        highlighting.SetGrammar(highlightOptions.GetScopeByLanguageId(highlightOptions.GetLanguageByExtension(".xml").Id));
        ActualThemeVariantChanged += (_, _) => highlighting.SetTheme(highlightOptions.LoadTheme(HighlightTheme()));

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
    public DocumentFile? Document => document;

    /// <summary>The text being edited.</summary>
    public string Text => editor.Text;

    /// <summary>Whether the text differs from what's saved.</summary>
    public bool HasUnsavedChanges => document is { IsReadOnly: false } && editor.Text != document.Text;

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
    public FrameMap? Frames { get; private set; }

    /// <summary>Where each element of the document was drawn, or <see langword="null"/> when it can't be designed.</summary>
    public DesignMap? Map { get; private set; }

    /// <summary>
    /// The text as a document, with what Hudini reads from it or why it refuses it; <see langword="null"/> without
    /// one open, and for a <c>.uis</c> file, which isn't designed.
    /// </summary>
    public UIDocument? Design
    {
        get
        {
            if (document is not { IsUis: false })
                return null;
            if (design is null || design.Text != editor.Text || !ReferenceEquals(design.Appearance, appearance))
                design = UIDocument.Read(editor.Text, appearance);
            return design;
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
        appearanceButton.Content = fullPath is null
            ? Words.Get(TextKeys.BarNoAppearance)
            : Words.Get(TextKeys.BarAppearance, Path.GetFileName(fullPath));
        ToolTip.SetTip(appearanceButton, fullPath ?? Words.Get(TextKeys.BarAppearanceTip));
        design = null;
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
    public int? Selection { get; private set; }

    /// <summary>The tab and pane the canvas shows, which follow the selection.</summary>
    public ShownParts Shown { get; private set; } = new();

    /// <summary>The inspector, for tests to read and edit.</summary>
    public InspectorPanel Inspector => inspector;

    /// <summary>The Log tab's lines, oldest first.</summary>
    public IReadOnlyList<string> LogLines => log.Buffer.Lines;

    /// <summary>depot-render answered for the open document, after the canvas and status bar show it.</summary>
    public event Action<RenderRequest, RenderReply>? Answered;

    /// <summary>Opens a document in place of the one open, which must be saved or let go of first.</summary>
    /// <returns>Whether it opened; when it didn't, the reason is in the status bar.</returns>
    public bool Open(string path)
    {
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

    /// <summary>Shows a document that's been opened, such as from the welcome window, in place of the one open.</summary>
    public void Show(DocumentFile opened)
    {
        ArgumentNullException.ThrowIfNull(opened);
        ShowDocument(opened, opened.IsReadOnly ? Words.Get(TextKeys.StatusUis, opened.Name) : "");
        Remember();
    }

    /// <summary>Where the documents opened here are listed for next time, or <see langword="null"/> to list none, as in tests.</summary>
    public RecentDocuments? Recent { get; init; }

    // Lists the open document, with what's needed to read it again. A list that can't be written costs no work, so it's
    // only logged.
    private void Remember()
    {
        if (Recent is null || document is not { Path: { } path })
            return;
        var kind = Design?.Xml is { } xml && RootOf(xml) is { } root ? xml.Children[root].Name : null;
        if (Recent.Add(new RecentDocument(path, DateTimeOffset.Now, kind, document.IsUis ? null : AppearancePath)) is { } problem)
            log.Depot.Warn(Words.Get(TextKeys.LogRecentFailed, problem));
    }

    /// <summary>
    /// Starts an untitled document from <paramref name="text"/>, such as <see cref="BlankDocument.Window"/>, in place
    /// of the one open, which must be saved or let go of first. Save asks where it goes.
    /// </summary>
    public void New(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ShowDocument(DocumentFile.Untitled(text), "");
    }

    /// <summary>
    /// Saves the text to <paramref name="path"/> and edits the document there from now on, keeping Undo's history.
    /// A file already there is replaced; the save dialog asks first. A <c>.uis</c> file is never written.
    /// </summary>
    /// <returns>Whether it saved; when it didn't, the reason is in the status bar.</returns>
    public bool SaveAs(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (document is not { IsReadOnly: false } open)
            return false;
        try
        {
            document = open.SaveAs(path, editor.Text);
        }
        catch (DocumentException exception)
        {
            ShowStatus(exception.Message, isProblem: true);
            return false;
        }

        ShowEdited();
        // The document has a folder now, or a different one, where its images are found.
        RequestPicture();
        Remember();
        ShowSaved(document);
        return true;
    }

    /// <summary>Asks where to save the document, giving the file to write, or <see langword="null"/>; tests answer it themselves.</summary>
    public Func<Task<string?>> AskWhereToSave { get; set; }

    // Shows a document in place of the one open, with nothing selected and nothing to undo, saying status until its
    // picture says otherwise.
    private void ShowDocument(DocumentFile opened, string status)
    {
        document = opened;
        documentId++;
        design = null;
        Selection = null;
        Shown = new();
        scroll.Clear();
        loading = true;
        try
        {
            editor.Text = opened.Text;
            editor.IsReadOnly = opened.IsReadOnly;
            editor.Document.UndoStack.ClearAll();
            editor.ScrollToHome();
        }
        finally
        {
            loading = false;
        }

        Frames = null;
        notedFrames = null;
        Map = null;
        canvas.Source = null;
        sizeText.Text = null;
        ShowZoom();
        ShowTitle();
        ShowEdited();
        ShowStatus(status, isProblem: false);
        RequestPicture();
        ShowPanels();
    }

    /// <summary>
    /// Saves the text to the document exactly as it is, even text Hudini would refuse, which the status bar then
    /// warns of.
    /// </summary>
    /// <returns>Whether it saved; when it didn't, the reason is in the status bar.</returns>
    public bool Save()
    {
        // An untitled document is saved with Save As.
        if (document is not { IsReadOnly: false, IsUntitled: false } open)
            return false;
        try
        {
            open.Save(editor.Text);
        }
        catch (DocumentException exception)
        {
            ShowStatus(exception.Message, isProblem: true);
            return false;
        }

        ShowEdited();
        ShowSaved(open);
        return true;
    }

    // Says a document was saved, and warns if Hudini wouldn't read what was.
    private void ShowSaved(DocumentFile saved)
    {
        if (Design?.Problem is { } problem)
            ShowStatus(Words.Get(TextKeys.StatusSavedUnreadable, saved.Name, problem.Message), isProblem: true);
        else
            ShowStatus(Words.Get(TextKeys.StatusSaved, saved.Name), isProblem: false);
    }

    // Save, as the menu and Ctrl+S have it: an untitled document asks where it goes.
    private void SaveOrAsk()
    {
        if (document is { IsUntitled: true })
            _ = ChooseAndSaveAsAsync();
        else
            Save();
    }

    /// <summary>Asks where the document goes, and saves it there.</summary>
    /// <returns>Whether it was saved; not choosing a file is not saving.</returns>
    private async Task<bool> ChooseAndSaveAsAsync()
    {
        if (document is not { IsReadOnly: false })
            return false;
        return await AskWhereToSave() is { } path && SaveAs(DocumentFile.WithUixExtension(path));
    }

    private async Task<string?> AskWhereToSaveAsync()
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Words.Get(TextKeys.ChooseSaveAs),
            SuggestedFileName = document?.Name,
            DefaultExtension = "uix",
            ShowOverwritePrompt = true,
            // macOS knows no type for .uix, so its panel doesn't see the extension in a typed name and adds it again
            // (chat.uix.uix). Without a filter it keeps the name as typed, and Depot adds .uix to a bare name.
            FileTypeChoices = OperatingSystem.IsMacOS() ? null : [new FilePickerFileType(Words.Get(TextKeys.FilesUix)) { Patterns = ["*.uix"] }],
        });
        return file?.TryGetLocalPath();
    }

    // New, after what's unsaved has been saved or let go of.
    private async Task NewAsync(string text)
    {
        if (await LetGoOfChangesAsync())
            New(text);
    }

    /// <summary>Undoes the last change to the text, typed or designed, and redraws.</summary>
    public void Undo()
    {
        if (!editor.CanUndo)
            return;
        editor.Undo();
        ShowUndone();
    }

    /// <summary>Redoes what <see cref="Undo"/> undid, and redraws.</summary>
    public void Redo()
    {
        if (!editor.CanRedo)
            return;
        editor.Redo();
        ShowUndone();
    }

    private void ShowUndone()
    {
        RedrawNow();
        // The editor goes to its caret, which designing never moves, so go back to what's selected unless someone's typing.
        if (!editor.TextArea.IsKeyboardFocusWithin)
            ShowSelectedLine();
    }

    /// <summary>Selects an element, by its index among the document's elements, or nothing.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The document has no such element.</exception>
    public void Select(int? element)
    {
        if (element is { } index && (Design?.Xml is not { } xml || index < 0 || index >= xml.Children.Count))
            throw new ArgumentOutOfRangeException(nameof(element), element, "The document has no such element.");
        Selection = element;

        // Something in a tab or pane that isn't shown, or scrolled away, is drawn once it's asked for; its outline
        // follows the picture.
        if (Design is { IsEditable: true } current)
        {
            var shown = Shown.Selecting(current, element);
            var isElsewhere = shown != Shown;
            Shown = shown;
            if ((element is { } onPage && scroll.Reveal(current, onPage, Map)) || isElsewhere)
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
        if (document is not { IsReadOnly: false })
            throw new InvalidOperationException("Open a UIScript document before designing one.");

        ReplaceEditorText(edited.Text);
        design = edited;
        // The last picture still says where everything that didn't change is, so edits can go on from it until the next.
        Map = Frames is { } frames && edited.IsEditable ? new DesignMap(edited, frames) : null;
        RedrawNow();
    }

    // Commits an inspector change to the selected element, or gives the reason it can't be made.
    private string? CommitAttribute(string attribute, string? value)
    {
        if (Selection is not { } element || Design is not { IsEditable: true } current)
            return Words.Get(TextKeys.InspectorSelectFirst);

        try
        {
            Apply(DesignEdits.SetAttribute(current, element, attribute, value, Map));
            // Its page was scrolled to it by its old name.
            if (attribute == "name" && scroll.Reveal(Design!, element, null))
                RequestPicture();
            ShowPanels();
            return null;
        }
        catch (Exception exception) when (exception is UIScriptException or ArgumentException)
        {
            return exception.Message;
        }
    }

    /// <summary>
    /// Puts edited text in the editor by replacing only what changed, so the editor keeps its place and its Undo
    /// takes the change back.
    /// </summary>
    private void ReplaceEditorText(string text)
    {
        var current = editor.Text;
        var prefix = 0;
        var limit = Math.Min(current.Length, text.Length);
        while (prefix < limit && current[prefix] == text[prefix])
            prefix++;
        var suffix = 0;
        while (suffix < limit - prefix && current[^(suffix + 1)] == text[^(suffix + 1)])
            suffix++;

        editor.Document.Replace(prefix, current.Length - prefix - suffix, text.Substring(prefix, text.Length - prefix - suffix));
    }

    private void RedrawNow()
    {
        redraw.Stop();
        RequestPicture();
        ShowPanels();
    }

    private async Task ChooseAndOpenAsync()
    {
        if (!await LetGoOfChangesAsync())
            return;
        if (await OpenDialog.AskAsync(this) is { } path)
            Open(path);
    }

    // Whether whatever's unsaved has been saved or let go of, asking if there's any.
    private async Task<bool> LetGoOfChangesAsync()
    {
        if (!HasUnsavedChanges || document is null)
            return true;
        var choice = await new UnsavedDialog(document.Name).ShowDialog<UnsavedChoice>(this);
        return choice switch
        {
            UnsavedChoice.Save => document.IsUntitled ? await ChooseAndSaveAsAsync() : Save(),
            UnsavedChoice.DontSave => true,
            _ => false,
        };
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (closingConfirmed || !HasUnsavedChanges)
            return;
        e.Cancel = true;
        try
        {
            if (await LetGoOfChangesAsync())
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
        if (document is not { } open)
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
            Appearance = open.IsUis ? null : AppearancePath,
            Tab = shown.Tab,
            Pane = shown.Pane,
            Reveal = !open.IsUis && Design is { } scrolled ? scroll.In(scrolled) : null,
            Output = Path.Combine(pictureFolder, "canvas.png"),
            DocumentId = documentId,
        });
    }

    private void ShowAnswer(RenderRequest request, RenderReply reply)
    {
        if (request.DocumentId != documentId)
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

        var old = canvas.Source as Bitmap;
        canvas.Source = picture;
        canvas.Opacity = 1;
        old?.Dispose();
        canvasMessage.IsVisible = false;
        Frames = reply.Frames;
        foreach (var (level, message) in DrawNotes.New(notedFrames, reply.Frames!, document!.Name))
            log.Hudini.Log(level, message);
        notedFrames = reply.Frames;
        Map = Design is { IsEditable: true } current ? new DesignMap(current, reply.Frames!) : null;
        ShowZoom();
        ShowBackdrop();
        sizeText.Text = Words.Get(TextKeys.StatusSize, $"{reply.Frames!.Width:0}", $"{reply.Frames.Height:0}");
        if (drag is null && carried is null)
        {
            ShowStatus(Describe(reply.Frames, document), isProblem: false);
            ShowSelection();
        }

        Answered?.Invoke(request, reply);
    }

    // The last good picture stays, faded, so the layout doesn't jump while a typo is fixed.
    private void ShowCanvasProblem(RenderRequest request, string message)
    {
        if (request.DocumentId != documentId)
            return;
        canvas.Opacity = canvas.Source is null ? 1 : 0.4;
        canvasMessage.IsVisible = canvas.Source is null;
        canvasMessage.Text = message;
        Map = null;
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
            Selection = null;

        var editable = current is { IsEditable: true };
        tray.IsEnabled = editable;
        undoButton.IsEnabled = editor.CanUndo && document is { IsReadOnly: false };
        redoButton.IsEnabled = editor.CanRedo && document is { IsReadOnly: false };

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

        inspectorHint.Text = document is null ? Words.Get(TextKeys.HintNoDocument)
            : document.IsUis ? Words.Get(TextKeys.HintUis)
            : !editable ? Words.Get(TextKeys.HintUnreadable, current?.Problem?.Message ?? "")
            : Selection is null ? Words.Get(TextKeys.HintSelect)
            : "";
        inspectorHint.IsVisible = inspectorHint.Text.Length > 0;
        inspector.Show(xml, editable ? Selection : null, appearance);
        ShowCrumbs(xml);
        ShowBackdrop();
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

    /// <summary>Shows a pane under the canvas in place of the one there, or puts it away if it's the one there.</summary>
    public void Toggle(BottomPane pane)
    {
        var wasShown = ShownPane != BottomPane.None;
        ShownPane = ShownPane == pane ? BottomPane.None : pane;
        var isShown = ShownPane != BottomPane.None;
        var (splitter, row) = (centre.RowDefinitions[2], centre.RowDefinitions[3]);
        if (wasShown && !isShown)
        {
            paneHeight = row.Height;
            (splitter.Height, row.Height) = (new GridLength(0), new GridLength(0));
        }
        else if (!wasShown && isShown)
        {
            (splitter.Height, row.Height) = (new GridLength(1), paneHeight);
        }

        this.Get<GridSplitter>("PaneSplitter").IsVisible = isShown;
        this.Get<Panel>("PaneHolder").IsVisible = isShown;
        editor.IsVisible = ShownPane == BottomPane.Text;
        logView.IsVisible = ShownPane == BottomPane.Log;
        textToggle.IsChecked = ShownPane == BottomPane.Text;
        logToggle.IsChecked = ShownPane == BottomPane.Log;
        ShowMistakeButton();
        ShowSelectedLine();
        RefreshMenus();
    }

    // A mistake can only be fixed in the text, so while the text is put away there's a way to it.
    private void ShowMistakeButton()
    {
        var line = Design?.Problem?.Line;
        showLineButton.IsVisible = line is not null && ShownPane != BottomPane.Text;
        if (line is { } number)
            showLineButton.Content = Words.Get(TextKeys.StatusShowLine, number);
    }

    private void ShowMistake()
    {
        if (Design?.Problem?.Line is not { } line)
            return;
        if (ShownPane != BottomPane.Text)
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

    private void ShowEdited()
    {
        RefreshMenus();
        undoButton.IsEnabled = editor.CanUndo && document is { IsReadOnly: false };
        redoButton.IsEnabled = editor.CanRedo && document is { IsReadOnly: false };
        ShowTitle();
    }

    private void ShowTitle() => Title = document is null ? Words.Get(TextKeys.AppName)
        : Words.Get(HasUnsavedChanges ? TextKeys.TitleDocumentEdited : TextKeys.TitleDocument, document.Name);

    private ThemeName HighlightTheme() => ActualThemeVariant == ThemeVariant.Dark ? ThemeName.DarkPlus : ThemeName.LightPlus;
}

/// <summary>What can be under the canvas.</summary>
public enum BottomPane
{
    /// <summary>Nothing: the canvas has the room.</summary>
    None,

    /// <summary>The document's text.</summary>
    Text,

    /// <summary>What Hudini and <c>depot-render</c> said.</summary>
    Log,
}
