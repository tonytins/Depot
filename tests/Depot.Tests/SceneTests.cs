using Avalonia;
using Avalonia.Controls;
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
}
