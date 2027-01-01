using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Depot.Designer;
using Depot.Documents;
using Depot.Interface;
using Depot.Menus;
using Depot.Parts;

namespace Depot;

/// <summary>Scenes: placing one from the menu or the files, what a placed one is given, and opening it.</summary>
public sealed partial class MainWindow
{
    private readonly SceneFiles scenes = new();
    private (FileRow Row, Point Start)? pressedFile;
    private bool isFileOut;

    private void AttachScenes()
    {
        inspector.CommitValue = CommitValue;
        inspector.CommitOffered = CommitOffered;
        inspector.OpenScene = () => OpenScene();

        // The list handles the pointer for itself first, so these ask to hear of it anyway.
        files.AddHandler(PointerPressedEvent, (_, e) =>
        {
            pressedFile = e.GetCurrentPoint(files).Properties.IsLeftButtonPressed && RowUnder(e) is { File: not null, Kind: "Scene" } row
                ? (row, e.GetPosition(files)) : null;
        }, RoutingStrategies.Bubble, handledEventsToo: true);
        files.AddHandler(PointerMovedEvent, OnFileMoved, RoutingStrategies.Bubble, handledEventsToo: true);
        files.AddHandler(PointerReleasedEvent, OnFileReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        files.AddHandler(PointerCaptureLostEvent, (_, _) => PutFileBack(), RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void OnFileMoved(object? sender, PointerEventArgs e)
    {
        if (pressedFile is not { } held)
            return;
        var moved = e.GetPosition(files) - held.Start;
        if (!isFileOut && Math.Abs(moved.X) < AddTray.Slip && Math.Abs(moved.Y) < AddTray.Slip)
            return;
        isFileOut = true;
        ShowInHand("Scene", held.Row.Name, e);
        // One that can't go there says why when it's let go of.
        if (WhyNotPlace(held.Row.File!.Path) is null)
            CarryOver(ScenePart(held.Row.File.Path), PointOnCanvas(e));
    }

    private void OnFileReleased(object? sender, PointerReleasedEventArgs e)
    {
        var (held, wasOut) = (pressedFile, isFileOut);
        (pressedFile, isFileOut) = (null, false);
        if (held is not { } let || !wasOut)
            return;
        e.Handled = true;
        e.Pointer.Capture(null);
        hand.IsVisible = false;
        ChooseShownFile();
        if (PointOnCanvas(e) is null)
        {
            carried = null;
            ShowSelection();
        }
        else if (WhyNotPlace(let.Row.File!.Path) is { } reason)
        {
            ShowStatus(reason, isProblem: true);
        }
        else
        {
            // Before it's added, or the files, listed again, would take the keyboard back.
            canvasHost.Focus();
            DropCarried();
        }
    }

    // Stops carrying a file, and says whether one was.
    private bool PutFileBack()
    {
        var wasOut = isFileOut;
        (pressedFile, isFileOut) = (null, false);
        if (!wasOut)
            return false;
        hand.IsVisible = false;
        carried = null;
        ShowSelection();
        ChooseShownFile();
        return true;
    }

    // The game's scenes, by where they are in it, and a way to any other.
    private IReadOnlyList<MenuEntry> SceneEntries()
    {
        bool Editable() => Design is { IsEditable: true };
        MenuCommand[] listed = Game is null ? [] :
        [
            .. gameEntries.Where(each => each.Kind == GameFileKind.Document && KindOf(each) == "Scene"
                    && !string.Equals(each.Path, Document?.Path, FilePaths.Comparison))
                .Select(each => new MenuCommand(each.Folder.Length == 0 ? each.Name : $"{each.Folder}/{each.Name}", () => Place(each.Path), IsEnabled: Editable)),
        ];
        MenuCommand choose = new(Words.Get(TextKeys.ItemChooseScene), () => _ = ChooseAndPlaceAsync(), IsEnabled: Editable);
        return listed.Length == 0 ? [choose] : [.. listed, new MenuSeparator(), choose];
    }

    private async Task ChooseAndPlaceAsync()
    {
        if (Document?.Path is not { } path)
        {
            ShowStatus(Words.Get(TextKeys.StatusSceneUnsaved), isProblem: true);
            return;
        }

        var chosen = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Words.Get(TextKeys.ChooseScene),
            AllowMultiple = false,
            SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(Path.GetDirectoryName(path)!),
            FileTypeFilter = [new FilePickerFileType(Words.Get(TextKeys.FilesInterface)) { Patterns = ["*.uix", "*.uis"] }],
        });
        if (chosen is [var file] && file.TryGetLocalPath() is { } scene)
            Place(Path.GetFullPath(scene));
    }

    /// <summary>Places a scene in the document, in or beside what's selected, and selects it, or says why it can't be.</summary>
    /// <returns>Whether it was placed.</returns>
    public bool Place(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (Design is not { IsEditable: true })
            return false;
        if (WhyNotPlace(path) is { } reason)
        {
            ShowStatus(reason, isProblem: true);
            return false;
        }

        canvasHost.Focus();
        return EditNew(current => DesignEdits.Add(current, ScenePart(path), Selection, Map));
    }

    // Why the document can't place a file, or null when it can. Hudini would say most of these too, once it was there.
    private string? WhyNotPlace(string path)
    {
        if (Document?.Path is not { } document)
            return Words.Get(TextKeys.StatusSceneUnsaved);
        var name = Path.GetFileName(path);
        if (!SceneFiles.IsInReach(document, path, Game))
            return Words.Get(TextKeys.StatusSceneOutside, name, Game?.Holds(document) == true ? Game.Folder : Path.GetDirectoryName(document)!);
        if (!IsUis(path) && scenes.Read(path, Game, appearance) is null)
            return Words.Get(TextKeys.StatusSceneNot, name);
        return scenes.Places(path, document, Game, appearance) ? Words.Get(TextKeys.StatusSceneInside, Path.GetFileName(document)) : null;
    }

    private static bool IsUis(string path) => Path.GetExtension(path).Equals(".uis", StringComparison.OrdinalIgnoreCase);

    // What's placed for a scene, as large as it is. Depot doesn't know a .uis file's size until it's drawn.
    private LibraryControl ScenePart(string path)
    {
        var size = scenes.Read(path, Game, appearance)?.Size ?? new UISize(100, 100);
        return new LibraryControl("Instance", (int)MathF.Round(size.Width), (int)MathF.Round(size.Height), null, SceneFiles.PathFrom(Document!.Path!, path));
    }

    /// <summary>The file of the placed scene that's selected, or <see langword="null"/> when none is, or it can't be found from here.</summary>
    public string? PlacedScene => SelectedInstance is { } placed ? FileOf(placed) : null;

    private UIInstance? SelectedInstance =>
        SelectedElement is { Name: "Instance" } element ? Design?.Script?.Instances.FirstOrDefault(each => each.Name == element["name"]) : null;

    private string? FileOf(UIInstance placed) => Document?.Path is { } path ? SceneFiles.Find(path, placed.Scene, Game) : null;

    private SceneFile? SceneOf(UIInstance placed) => FileOf(placed) is { } file ? scenes.Read(file, Game, appearance) : null;

    /// <summary>Opens the placed scene that's selected, in a tab, or goes to its tab.</summary>
    /// <returns>Whether it opened.</returns>
    public bool OpenScene() => PlacedScene is { } path && Open(path);

    // What a property of a placed scene takes, or null when its scene can't say.
    private UIPropertyKind? KindOf(UIInstance placed, string property) =>
        UIScript.InstanceProperties.Contains(property) ? UIPropertyKind.Flag
            : SceneOf(placed)?.Properties.FirstOrDefault(each => each.Name == property)?.Kind;

    // Shows in the inspector what a placed scene is given, or what something in a scene offers.
    private void ShowProperties()
    {
        if (SelectedElement is not { } element || Design is not { IsEditable: true, Script: { } script } design)
        {
            inspector.ShowValues(null);
            inspector.ShowOffered(null);
            return;
        }

        inspector.ShowValues(SelectedInstance is { } placed ? ValuesOf(placed, design) : null, PlacedScene is not null);
        var canOffer = IsScene && (FrameEdit.IsFramed(element.Name) || element.Name == "Form");
        PropertyRow[] offers = canOffer
            ? [.. OffersOf(script, element["name"]!).Select(part =>
                new PropertyRow(new UIAttributeInfo(part, UIAttributeGroup.Behaviour, UIAttributeKind.Name), SceneEdits.Offered(design, Selection!.Value, part)))]
            : [];
        inspector.ShowOffered(offers.Length > 0 ? offers : null);
    }

    private List<PropertyRow> ValuesOf(UIInstance placed, UIDocument design)
    {
        var given = placed.Values.ToDictionary(each => each.Property, each => each.Value);
        List<SceneProperty> properties =
        [
            .. SceneOf(placed)?.Properties.Where(each => each.Kind != UIPropertyKind.Rows) ?? [],
            .. UIScript.InstanceProperties.Select(name => new SceneProperty(name, UIPropertyKind.Flag, null)),
        ];
        // What's given to a property the scene hasn't, or can't say it has, can still be seen and taken away.
        properties.AddRange(given.Keys.Except(properties.Select(each => each.Name)).ToArray().Select(name => new SceneProperty(name, UIPropertyKind.Words, null)));
        return [.. properties.Select(each =>
        {
            var written = given.GetValueOrDefault(each.Name);
            // Words from a string table are named by the string, which its own row in the outline can change.
            var (value, placeholder) = written is { IsReference: true } ? (null, written.Value) : (written?.Value, each.Default);
            UIAttributeInfo Info(UIAttributeKind kind, IReadOnlyList<string>? choices = null, string? refersTo = null) =>
                new(each.Name, UIAttributeGroup.Behaviour, kind, Choices: choices, RefersTo: refersTo);
            return each.Kind switch
            {
                UIPropertyKind.Image => new PropertyRow(Info(UIAttributeKind.Reference, refersTo: "Image"), value, Names: InspectorPanel.NamesFor(design.Xml!, "Image", appearance)),
                UIPropertyKind.Style => new PropertyRow(Info(UIAttributeKind.Reference, refersTo: "Style"), value, Names: InspectorPanel.NamesFor(design.Xml!, "Style", appearance)),
                UIPropertyKind.Flag => new PropertyRow(Info(UIAttributeKind.Choice, TrueOrFalse), value),
                UIPropertyKind.Number => new PropertyRow(Info(UIAttributeKind.Number), value, placeholder),
                _ => new PropertyRow(Info(UIAttributeKind.Text), value, placeholder),
            };
        })];
    }

    private static readonly string[] TrueOrFalse = ["true", "false"];

    // The parts of something in a scene that can be offered, with the properties of a scene placed in it.
    private IEnumerable<string> OffersOf(UIScript script, string name)
    {
        var inner = script.Instances.FirstOrDefault(each => each.Name == name) is { Repeats: false } placed ? SceneOf(placed)?.Properties ?? [] : [];
        return inner.Select(each => each.Name).Concat(script.PartsOf(name));
    }

    private string? CommitValue(string property, string? value) => CommitProperty(current =>
        (SceneEdits.SetValue(current, Selection!.Value, property, SelectedInstance is { } placed ? KindOf(placed, property) : null, value), Selection.Value));

    private string? CommitOffered(string part, string? name) => CommitProperty(current => SceneEdits.Offer(current, Selection!.Value, part, name));

    // Commits a change to what's selected from a property's field, or gives the reason it can't be made.
    private string? CommitProperty(Func<UIDocument, (UIDocument Document, int Element)> edit)
    {
        if (SelectedElement is null || Design is not { IsEditable: true } current)
            return Words.Get(TextKeys.InspectorSelectFirst);
        try
        {
            var (edited, element) = edit(current);
            // A property goes before what it changes, and it's still what's selected.
            tab.Selection = element;
            Apply(edited);
            return null;
        }
        catch (Exception exception) when (exception is UIScriptException or ArgumentException)
        {
            return exception.Message;
        }
    }
}
