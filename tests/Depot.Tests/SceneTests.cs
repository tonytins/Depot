using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using AvaloniaEdit;
using Depot.Designer;
using Depot.Interface;
using Depot.Parts;

namespace Depot.Tests;

/// <summary>Scenes in the window: designing one, and designing a document that places some.</summary>
public sealed class SceneTests : IDisposable
{
    private const string Scene = """
        <UIScript version="1">
          <Scene width="92" height="60"/>
          <Property name="press" sets="icon.text"/>
          <Button name="icon" x="0" y="0" width="92" height="40"/>
        </UIScript>
        """;

    // With the title bar: mail is at (20, 40), 24 by 24, and news at (100, 40), in a column.
    private const string Placing = """
        <UIScript version="1">
          <Window width="300" height="150"/>
          <Instance name="mail" scene="icon.uix" x="20" y="10">
            <Set property="press" value="Mail"/>
          </Instance>
          <VStack name="column" x="100" y="10" width="100">
            <Instance name="news" scene="icon.uix" repeats="true"/>
            <Button name="b" height="20"/>
          </VStack>
        </UIScript>
        """;

    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    private (MainWindow Window, FakeRenderer Renderer) Open(string name, string text)
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        Assert.True(window.Open(folder.File(name, text)));
        return (window, renderer);
    }

    private static int Named(MainWindow window, string name) =>
        window.Design!.Xml!.Children.ToList().FindIndex(each => each["name"] == name);

    [Fact]
    public void ASceneIsShownOnWhatStandsInForTheGame() => TestApp.Run(() =>
    {
        var (window, _) = Open("icon.uix", Scene);

        Assert.True(window.HasBackdrop);
        Assert.True(window.Get<Border>("BackdropFill").IsVisible);
        window.PressCanvas(new Point(50, 50));
        window.ReleaseCanvas();
        Assert.Equal("Scene", window.Design!.Xml!.Children[window.Selection!.Value].Name);
    });

    [Fact]
    public void APlacedSceneIsSelectedMovedAndCopiedLikeAControl() => TestApp.Run(() =>
    {
        var (window, _) = Open("main.uix", Placing);
        window.PressCanvas(new Point(25, 45));
        Assert.Equal(Named(window, "mail"), window.Selection);
        window.DragCanvas(new Point(35, 55));
        window.ReleaseCanvas();

        Assert.Contains("""<Instance name="mail" scene="icon.uix" x="30" y="20">""", window.Text);
        Assert.Equal(FrameDrag.Handles, FrameEdit.HandlesFor(window.Design!, Named(window, "mail")));

        Assert.True(window.DuplicateSelection());
        var copy = window.Design!.Script!.Instances.Single(each => each.Name == "mail2");
        Assert.Equal([("press", "Mail")], copy.Values.Select(each => (each.Property, each.Value.Value)));
    });

    [Fact]
    public void WhatRepeatsHasAPlaceInItsStackAndStaysInOne() => TestApp.Run(() =>
    {
        var (window, _) = Open("main.uix", Placing);
        window.Select(Named(window, "news"));
        Assert.True(window.Nudge(0, 1));
        Assert.Equal(["column", "b", "news"], window.Design!.Xml!.Children.Select(each => each["name"]).OfType<string>().Skip(1));

        // Out of the stack, nothing gives its rows a place.
        var before = window.Text;
        Assert.False(window.MoveOut());
        Assert.Equal(before, window.Text);
    });

    [Fact]
    public void WhatAPlacedSceneIsGivenIsListedByItsProperty() => TestApp.Run(() =>
    {
        var xml = UIDocument.Read(Placing).Xml!;
        var set = xml.Children.ToList().FindIndex(each => each.Name == "Set");

        Assert.Equal(new OutlineRow("Set", "press", "Set", 1), OutlineRow.For(xml, set));
        Assert.Equal([], UIScriptSchema.Roots.Concat(["Instance", "Property", "Set"]).Except(PartPicture.Kinds));
    });

    private (MainWindow Window, FakeRenderer Renderer) OpenGame()
    {
        folder.File("game.xml", """<Game version="1" name="G" start="menus/main.uix"/>""");
        Directory.CreateDirectory(Path.Combine(folder.Path, "menus"));
        folder.File("menus/main.uix", Placing);
        Directory.CreateDirectory(Path.Combine(folder.Path, "parts"));
        folder.File("parts/icon.uix", Scene);
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        Assert.True(window.OpenGameAsync(folder.Path).Result);
        return (window, renderer);
    }

    [Fact]
    public void AGamesScenesAreLookedForInAllOfIt() => TestApp.Run(() =>
    {
        var (window, renderer) = OpenGame();
        Assert.Equal(window.Game!.Folder, renderer.Requests[^1].Game);

        // A document elsewhere has only its own folder.
        using TemporaryFolder elsewhere = new();
        Assert.True(window.Open(elsewhere.File("other.uix", Placing)));
        Assert.Null(renderer.Requests[^1].Game);
    });

    [Fact]
    public void ASceneHasNoScript() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        var script = window.Get<TextEditor>("ScriptEditor");
        var hint = window.Get<TextBlock>("ScriptHint");
        window.Toggle(BottomPane.Script);
        Assert.False(script.IsReadOnly);

        Assert.True(window.Open(Path.Combine(folder.Path, "parts", "icon.uix")));
        window.Select(Named(window, "icon"));
        Assert.True(script.IsReadOnly);
        Assert.Equal(Words.Get(TextKeys.ScriptScene), hint.Text);
        Assert.Empty(window.Inspector.ScriptButtons);

        // Made a window, it can have one.
        window.Get<TextEditor>("Editor").Text = Scene.Replace("Scene", "Window", StringComparison.Ordinal).Replace("""<Property name="press" sets="icon.text"/>""", "", StringComparison.Ordinal);
        TestApp.RunUntil(() => !script.IsReadOnly, TimeSpan.FromSeconds(5));

        // What's been written isn't shut away when it's a scene again.
        script.Text = "x = 1";
        window.Get<TextEditor>("Editor").Text = Scene;
        TestApp.RunUntil(() => window.Design!.Script!.Window.Role == UIWindowRole.Scene, TimeSpan.FromSeconds(5));
        window.Select(0);
        Assert.False(script.IsReadOnly);
    });

    [Fact]
    public void AScriptAlreadyBesideASceneCanStillBeRead() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        folder.File("parts/icon.lua", "x = 1");
        Assert.True(window.Open(Path.Combine(folder.Path, "parts", "icon.uix")));
        window.Toggle(BottomPane.Script);

        var script = window.Get<TextEditor>("ScriptEditor");
        Assert.Equal(("x = 1", false), (script.Text, script.IsReadOnly));
    });

    [Fact]
    public void ComingBackToTheWindowDrawsItsScenesAgain() => TestApp.Run(() =>
    {
        var (window, renderer) = OpenGame();
        window.Show();
        window.Activate();
        var before = renderer.Requests.Count;
        Window other = new();
        other.Show();
        other.Activate();
        window.Activate();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        other.Close();

        Assert.True(renderer.Requests.Count > before);
        window.Close();
    });

    // A scene with something for each kind of field, and a document in another folder to place it in.
    private const string Card = """
        <UIScript version="1">
          <Scene width="92" height="60"/>
          <Property name="title" sets="caption.text"/>
          <Property name="picture" sets="art.image"/>
          <Property name="level" sets="bar.value"/>
          <Property name="on" sets="open.enabled"/>
          <Visual name="art" x="0" y="0" width="20" height="20"/>
          <Text name="caption" text="Caption" x="0" y="20" width="60" height="18"/>
          <ProgressBar name="bar" x="0" y="40" width="60" height="9"/>
          <Button name="open" x="60" y="0" width="30" height="20"/>
        </UIScript>
        """;

    private const string Main = """
        <UIScript version="1">
          <Shell width="300" height="150"/>
          <Image name="mail" path="mail.png"/>
          <VStack name="column" x="200" y="10" width="92">
            <Button name="b" height="20"/>
          </VStack>
          <HStack name="row" x="0" y="100" width="200">
            <Button name="c" width="20" height="20"/>
          </HStack>
        </UIScript>
        """;

    private MainWindow OpenCards()
    {
        folder.File("game.xml", """<Game version="1" name="G" start="menus/main.uix"/>""");
        Directory.CreateDirectory(Path.Combine(folder.Path, "menus"));
        folder.File("menus/main.uix", Main);
        Directory.CreateDirectory(Path.Combine(folder.Path, "parts"));
        folder.File("parts/card.uix", Card);
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        Assert.True(window.OpenGameAsync(folder.Path).Result);
        return window;
    }

    private string CardPath => Path.Combine(folder.Path, "parts", "card.uix");

    private static string? StatusOf(MainWindow window) => window.Get<TextBlock>("Status").Text;

    private static IReadOnlyList<Menus.MenuEntry> SceneMenu(MainWindow window) =>
        window.Menus.Single(each => each.Title == Words.Get(TextKeys.MenuInsert)).Entries
            .OfType<Menus.AppMenuGroup>().Single(each => each.Title == Words.Get(TextKeys.ItemScene)).Entries;

    [Fact]
    public void AGamesScenesArePlacedFromTheMenu() => TestApp.Run(() =>
    {
        var window = OpenCards();
        var listed = SceneMenu(window).OfType<Menus.MenuCommand>().ToList();
        Assert.Equal(["parts/card.uix", Words.Get(TextKeys.ItemChooseScene)], listed.Select(each => each.Title));

        listed[0].Run();

        // Over the row, which is in the way in the middle, and as large as the scene says, so it follows the scene.
        Assert.Contains("""<Instance name="card" scene="../parts/card.uix" x="104" y="32"/>""", window.Text);
        Assert.Equal(Named(window, "card"), window.Selection);

        window.Select(Named(window, "b"));
        listed[0].Run();
        Assert.Contains("""    <Instance name="card2" scene="../parts/card.uix"/>""", window.Text);
        window.Select(Named(window, "row"));
        listed[0].Run();
        Assert.Contains("""    <Instance name="card3" scene="../parts/card.uix" width="92"/>""", window.Text);

        Assert.True(window.Open(CardPath));
        Assert.Equal([Words.Get(TextKeys.ItemChooseScene)], SceneMenu(window).OfType<Menus.MenuCommand>().Select(each => each.Title));
    });

    [Fact]
    public void ASceneIsPlacedWhereItsDropped() => TestApp.Run(() =>
    {
        var window = OpenCards();
        window.CarryOver(new LibraryControl("Instance", 92, 60, null, "../parts/card.uix"), new Point(40, 30));
        Assert.Equal(92, window.Overlay.Drop!.Width);
        Assert.True(window.DropCarried());
        Assert.Contains("""<Instance name="card" scene="../parts/card.uix" x="40" y="30"/>""", window.Text);
    });

    [Fact]
    public void WhatCantBePlacedSaysWhyAndChangesNothing() => TestApp.Run(() =>
    {
        var window = OpenCards();
        void Refuses(string path, string key)
        {
            var before = window.Text;
            Assert.False(window.Place(path));
            Assert.Equal(before, window.Text);
            Assert.Matches(Said.Pattern(key), StatusOf(window));
        }

        using TemporaryFolder elsewhere = new();
        Refuses(elsewhere.File("card.uix", Card), TextKeys.StatusSceneOutside);
        Refuses(folder.File("menus/other.uix", Main), TextKeys.StatusSceneNot);

        // Hudini places a .uis file too, whatever its size.
        Assert.True(window.Place(folder.File("parts/old.uis", "<Begin>")));
        Assert.Contains("scene=\"../parts/old.uis\"", window.Text);

        // Around by another scene, as well as straight in itself.
        folder.File("parts/outer.uix", """<UIScript version="1"><Scene width="9" height="9"/><Instance name="c" scene="card.uix" x="0" y="0"/></UIScript>""");
        Assert.True(window.Open(CardPath));
        Refuses(CardPath, TextKeys.StatusSceneInside);
        Refuses(Path.Combine(folder.Path, "parts", "outer.uix"), TextKeys.StatusSceneInside);

        window.New(Depot.Documents.BlankDocument.Scene);
        Refuses(CardPath, TextKeys.StatusSceneUnsaved);
    });

    private MainWindow OpenPlacedCard()
    {
        var window = OpenCards();
        Assert.True(window.Place(CardPath));
        return window;
    }

    [Fact]
    public void APlacedScenesPropertiesAreFieldsForWhatTheyTake() => TestApp.Run(() =>
    {
        var window = OpenPlacedCard();
        var fields = window.Inspector.Values;
        Assert.Equal(["title", "picture", "level", "on", "shown", "enabled"], fields.Keys);
        Assert.Equal("Caption", ((TextBox)fields["title"].Editor).PlaceholderText);
        Assert.Equal([Words.Get(TextKeys.InspectorDefault), "mail"], ((ComboBox)fields["picture"].Editor).ItemsSource!.Cast<string>());

        ((ComboBox)fields["picture"].Editor).SelectedIndex = 1;
        ((ComboBox)fields["on"].Editor).SelectedIndex = 2;
        Assert.Equal(new[] { ("picture", "mail"), ("on", "false") },
            window.Design!.Script!.Instances.Single().Values.Select(each => (each.Property, each.Value.Value)));
        Assert.Equal(Named(window, "card"), window.Selection);

        // The same fields show another one's values, and none it doesn't have.
        ((ComboBox)fields["picture"].Editor).SelectedIndex = 0;
        Assert.Equal("on", Assert.Single(window.Design!.Script!.Instances.Single().Values).Property);
        window.Undo();
        Assert.Equal(1, ((ComboBox)fields["picture"].Editor).SelectedIndex);
        window.Select(Named(window, "b"));
        Assert.Empty(window.Inspector.Values);
    });

    [Fact]
    public void ANumberThatIsntOneIsRefusedBesideItsField() => TestApp.Run(() =>
    {
        var window = OpenPlacedCard();
        var before = window.Text;
        Assert.Matches(Said.Pattern(TextKeys.InspectorNeedsNumber), window.Inspector.CommitValue!("level", "half"));
        Assert.Equal(before, window.Text);
        Assert.Null(window.Inspector.CommitValue!("level", "0.5"));
        Assert.Contains("""<Set property="level" value="0.5"/>""", window.Text);
    });

    [Fact]
    public void WhatASceneDoesntHaveIsStillShownAndCanBeTakenAway() => TestApp.Run(() =>
    {
        var window = OpenCards();
        folder.File("menus/main.uix", """
            <UIScript version="1">
              <Shell width="300" height="150"/>
              <String name="hello" table="1" index="1"/>
              <Instance name="card" scene="../parts/card.uix" x="0" y="0">
                <Set property="titel" value="Mail"/>
                <Set property="title" string="hello"/>
                <Set property="picture" value="gone"/>
              </Instance>
            </UIScript>
            """);
        window.CloseTabAsync(window.Tabs[0]).Wait();
        Assert.True(window.Open(Path.Combine(folder.Path, "menus", "main.uix")));
        window.Select(Named(window, "card"));
        var fields = window.Inspector.Values;

        Assert.Equal("Mail", ((TextBox)fields["titel"].Editor).Text);
        Assert.Equal("gone", ((ComboBox)fields["picture"].Editor).SelectedItem);
        Assert.Equal(("", "hello"), (((TextBox)fields["title"].Editor).Text, ((TextBox)fields["title"].Editor).PlaceholderText));

        Assert.Null(window.Inspector.CommitValue!("titel", null));
        Assert.False(fields.ContainsKey("titel"));
        // Words written here take the string's place.
        Assert.Null(window.Inspector.CommitValue!("title", "News"));
        Assert.Contains("""<Set property="title" value="News"/>""", window.Text);
    });

    [Fact]
    public void RenamingAnImageFollowsIntoWhatASceneIsGiven() => TestApp.Run(() =>
    {
        var window = OpenPlacedCard();
        Assert.Null(window.Inspector.CommitValue!("picture", "mail"));
        Assert.Null(window.Inspector.CommitValue!("title", "mail"));
        window.Select(Named(window, "mail"));
        Assert.Null(window.Inspector.Commit!("name", "post"));

        Assert.Contains("""<Set property="picture" value="post"/>""", window.Text);
        Assert.Contains("""<Set property="title" value="mail"/>""", window.Text);
    });

    [Fact]
    public void APlacedSceneIsOpenedFromWhereItIs() => TestApp.Run(() =>
    {
        var window = OpenPlacedCard();
        var open = Menus.AppMenu.Find(window.Menus, Words.Get(TextKeys.MenuFile), Words.Get(TextKeys.ItemOpenScene))!;
        Assert.True(open.IsEnabled!());
        Assert.True(window.Inspector.OpenSceneButton.IsEnabled);
        window.Inspector.OpenScene!();
        Assert.Equal(CardPath, window.Document!.Path);

        // Nothing placed is selected here.
        Assert.False(open.IsEnabled!());
        Assert.False(window.OpenScene());
    });

    [Fact]
    public void WhatASceneLetsBeChangedIsNamedOnWhatItChanges() => TestApp.Run(() =>
    {
        var window = OpenCards();
        Assert.True(window.Open(CardPath));
        window.Select(Named(window, "caption"));
        var fields = window.Inspector.Offered;
        Assert.Equal(["text", "style", "shown"], fields.Keys);
        Assert.Equal("title", ((TextBox)fields["text"].Editor).Text);

        // A new one goes with the others, and the same thing stays selected, back through Undo too.
        Assert.Null(window.Inspector.CommitOffered!("shown", "titled"));
        Assert.Contains("""
              <Property name="on" sets="open.enabled"/>
              <Property name="titled" sets="caption.shown"/>
            """, window.Text);
        Assert.Equal(Named(window, "caption"), window.Selection);
        window.Undo();
        Assert.Equal(Named(window, "caption"), window.Selection);
        window.Redo();
        Assert.Equal(Named(window, "caption"), window.Selection);

        Assert.Null(window.Inspector.CommitOffered!("shown", "visible"));
        Assert.Contains("""<Property name="visible" sets="caption.shown"/>""", window.Text);
        Assert.NotNull(window.Inspector.CommitOffered!("shown", "title"));
        Assert.Null(window.Inspector.CommitOffered!("shown", null));
        Assert.Equal(Card, window.Text);
        Assert.Equal(Named(window, "caption"), window.Selection);

        // Only a scene is placed, so nothing else offers anything.
        Assert.True(window.Open(Path.Combine(folder.Path, "menus", "main.uix")));
        window.Select(Named(window, "b"));
        Assert.Empty(window.Inspector.Offered);
    });

    [Fact]
    public void ASceneOffersWhatASceneInItOffers() => TestApp.Run(() =>
    {
        var window = OpenCards();
        Assert.True(window.Open(folder.File("parts/outer.uix", """
            <UIScript version="1">
              <Scene width="99" height="99"/>
              <Instance name="c" scene="card.uix" x="0" y="0"/>
            </UIScript>
            """)));
        window.Select(Named(window, "c"));
        Assert.Equal(["title", "picture", "level", "on", "shown", "enabled"], window.Inspector.Offered.Keys);

        Assert.Null(window.Inspector.CommitOffered!("title", "heading"));
        Assert.Contains("""
              <Scene width="99" height="99"/>
              <Property name="heading" sets="c.title"/>
            """, window.Text);
    });

    private static Point At(MainWindow window, FileRow row) =>
        window.Get<ListBox>("Files").ContainerFromItem(row)!.TranslatePoint(new Point(20, 8), window)!.Value;

    private static Point OnCanvas(MainWindow window, double x, double y) =>
        window.Get<Image>("Canvas").TranslatePoint(new Point(x * window.Zoom, y * window.Zoom), window)!.Value;

    [Fact]
    public void ASceneIsDraggedFromTheFilesAndOpenedFromTheCanvas() => TestApp.Run(() =>
    {
        var window = OpenCards();
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var before = window.Text;
        var card = At(window, window.FileRows.Single(each => each.Kind == "Scene"));

        // Escape puts it back, and so does letting go off the canvas.
        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(OnCanvas(window, 40, 30));
        Assert.True(window.Get<Border>("Hand").IsVisible);
        Assert.NotNull(window.Overlay.Drop);
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Assert.Null(window.Overlay.Drop);
        window.MouseUp(OnCanvas(window, 40, 30), MouseButton.Left);
        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(OnCanvas(window, 40, 30));
        window.MouseMove(card + new Point(0, 20));
        window.MouseUp(card + new Point(0, 20), MouseButton.Left);
        Assert.Equal((before, false), (window.Text, window.Get<Border>("Hand").IsVisible));
        Assert.Single(window.Tabs);

        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(OnCanvas(window, 40, 30));
        window.MouseUp(OnCanvas(window, 40, 30), MouseButton.Left);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Contains("""<Instance name="card" scene="../parts/card.uix" x="40" y="30"/>""", window.Text);
        // The canvas has the keyboard, so the arrows place it and Undo takes it back.
        Assert.True(window.Get<Panel>("CanvasHost").IsKeyboardFocusWithin);

        window.MouseDown(OnCanvas(window, 45, 35), MouseButton.Left);
        window.MouseUp(OnCanvas(window, 45, 35), MouseButton.Left);
        Assert.Single(window.Tabs);
        window.MouseDown(OnCanvas(window, 45, 35), MouseButton.Left);
        window.MouseUp(OnCanvas(window, 45, 35), MouseButton.Left);
        Assert.Equal(CardPath, window.Document!.Path);

        // It can't go in itself, which is said once it's let go of.
        card = At(window, window.FileRows.Single(each => each.Kind == "Scene"));
        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(OnCanvas(window, 40, 30));
        Assert.Null(window.Overlay.Drop);
        window.MouseUp(OnCanvas(window, 40, 30), MouseButton.Left);
        Assert.Matches(Said.Pattern(TextKeys.StatusSceneInside), StatusOf(window));
        Assert.Equal(Card, window.Text);
        window.CloseTabAsync(window.Tabs[1]).Wait();
        window.Get<TextEditor>("Editor").Undo();
        window.Close();
    });

    [Fact]
    public void AScenesNewPropertiesAreThereOnComingBackToIt() => TestApp.Run(() =>
    {
        var window = OpenPlacedCard();
        Assert.True(window.OpenScene());
        window.Select(Named(window, "caption"));
        Assert.Null(window.Inspector.CommitOffered!("style", "look"));
        window.GoTo(window.Tabs[0]);
        // What's placed is the scene as it was last saved.
        Assert.DoesNotContain("look", window.Inspector.Values.Keys);
        window.GoTo(window.Tabs[1]);
        Assert.True(window.Save());
        File.SetLastWriteTimeUtc(CardPath, DateTime.UtcNow.AddSeconds(5));
        window.GoTo(window.Tabs[0]);
        Assert.Contains("look", window.Inspector.Values.Keys);
    });

    [Fact]
    public void RowsAreAGamesToGiveSoTheyHaveNoField() => TestApp.Run(() =>
    {
        var window = OpenCards();
        var list = folder.File("parts/list.uix", """
            <UIScript version="1">
              <Scene width="99" height="99"/>
              <Property name="saves" sets="c.rows"/>
              <VStack name="s" x="0" y="0" width="99"><Instance name="c" scene="card.uix" repeats="true"/></VStack>
            </UIScript>
            """);
        Assert.True(window.Place(list));
        Assert.Equal(["shown", "enabled"], window.Inspector.Values.Keys);

        // The scene can still offer them, for a script.
        Assert.True(window.OpenScene());
        window.Select(Named(window, "c"));
        Assert.Equal("saves", ((TextBox)window.Inspector.Offered["rows"].Editor).Text);
    });
}
