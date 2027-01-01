using Depot.Documents;
using Depot.Interface;

namespace Depot.Tests;

/// <summary>Finding the scenes documents place, and reading what each lets be changed.</summary>
public sealed class SceneFilesTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly SceneFiles scenes = new();

    public void Dispose() => folder.Dispose();

    private string Scene(string name, string contents) =>
        folder.File(name, $"""<UIScript version="1"><Scene width="92" height="60"/>{contents}</UIScript>""");

    [Fact]
    public void AScenesPropertiesSayWhatTheyTakeAndWhatTheyAreNow()
    {
        var path = Scene("icon.uix", """
            <Property name="title" sets="caption.text"/><Property name="picture" sets="icon.image"/>
            <Property name="plate" sets="back.style"/><Property name="level" sets="bar.value"/><Property name="on" sets="icon.enabled"/>
            <Image name="blank" path="b.png"/>
            <Box name="back" x="0" y="0" width="9" height="9"/><Button name="icon" image="blank" x="0" y="0" width="9" height="9"/>
            <Text name="caption" text="Untitled" x="0" y="0" width="9" height="9"/><ProgressBar name="bar" value="0.5" x="0" y="0" width="9" height="9"/>
            """);

        var read = scenes.Read(path, null, null)!;

        Assert.Equal(new UISize(92, 60), read.Size);
        Assert.Equal(
        [
            new SceneProperty("title", UIPropertyKind.Words, "Untitled"), new SceneProperty("picture", UIPropertyKind.Image, null),
            new SceneProperty("plate", UIPropertyKind.Style, null), new SceneProperty("level", UIPropertyKind.Number, "0.5"),
            new SceneProperty("on", UIPropertyKind.Flag, null),
        ], read.Properties);
    }

    [Fact]
    public void APropertyIsFollowedIntoASceneInsideAScene()
    {
        Directory.CreateDirectory(Path.Combine(folder.Path, "parts"));
        Scene("parts/badge.uix", """<Property name="label" sets="t.text"/><Property name="tint" sets="t.style"/><Text name="t" text="0" x="0" y="0" width="9" height="9"/>""");
        var card = Scene("card.uix", """
            <Property name="count" sets="one.label"/><Property name="tint" sets="one.tint"/><Property name="first" sets="two.label"/>
            <Property name="seen" sets="one.shown"/><Property name="gone" sets="lost.label"/><Property name="saves" sets="rows.rows"/>
            <Instance name="one" scene="parts/badge.uix" x="0" y="0"><Set property="label" value="3"/></Instance>
            <Instance name="two" scene="./parts/badge.uix" x="0" y="0"/><Instance name="lost" scene="nowhere.uix" x="0" y="0"/>
            <VStack name="column" x="0" y="0" width="9"><Instance name="rows" scene="parts/badge.uix" repeats="true"/></VStack>
            """);

        // What's in a scene that isn't there can't be known, so it isn't guessed at.
        Assert.Equal(
        [
            new SceneProperty("count", UIPropertyKind.Words, "3"), new SceneProperty("tint", UIPropertyKind.Style, null),
            new SceneProperty("first", UIPropertyKind.Words, "0"), new SceneProperty("seen", UIPropertyKind.Flag, null),
            new SceneProperty("saves", UIPropertyKind.Rows, null),
        ], scenes.Read(card, null, null)!.Properties);
    }

    [Fact]
    public void ASceneInsideItselfEnds()
    {
        var path = Scene("loop.uix", """<Property name="a" sets="me.a"/><Instance name="me" scene="loop.uix" x="0" y="0"/>""");
        Assert.Empty(scenes.Read(path, null, null)!.Properties);
        Assert.False(scenes.Places(path, Path.Combine(folder.Path, "other.uix"), null, null));
    }

    [Fact]
    public void WhatIsntASceneIsNone()
    {
        Assert.Null(scenes.Read(folder.File("w.uix", """<UIScript version="1"><Window width="9" height="9"/></UIScript>"""), null, null));
        Assert.Null(scenes.Read(folder.File("bad.uix", "<UIScript"), null, null));
        Assert.Null(scenes.Read(folder.File("old.uis", "<Begin>"), null, null));
        Assert.Null(scenes.Read(Path.Combine(folder.Path, "missing.uix"), null, null));
    }

    [Fact]
    public void ASceneThatsSavedAgainIsReadAgain()
    {
        var path = Scene("icon.uix", "");
        Assert.Empty(scenes.Read(path, null, null)!.Properties);
        Scene("icon.uix", """<Property name="title" sets="t.text"/><Text name="t" x="0" y="0" width="9" height="9"/>""");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(5));
        Assert.Single(scenes.Read(path, null, null)!.Properties);
    }

    [Fact]
    public void AScenesPathStaysInTheGameOrTheDocumentsFolder()
    {
        Directory.CreateDirectory(Path.Combine(folder.Path, "menus"));
        folder.File("menus/main.uix", """<UIScript version="1"><Shell width="9" height="9"/></UIScript>""");
        folder.File("game.xml", """<Game version="1" name="G" start="menus/main.uix"/>""");
        var game = GameFile.Open(folder.Path);
        var document = Path.Combine(game.Folder, "menus", "main.uix");
        var icon = Path.Combine(game.Folder, "parts", "icon.uix");

        Assert.Equal(icon, SceneFiles.Find(document, "../parts/icon.uix", game));
        Assert.Equal("../parts/icon.uix", SceneFiles.PathFrom(document, icon));
        Assert.Null(SceneFiles.Find(document, "../../icon.uix", game));

        Assert.Null(SceneFiles.Find(document, "../parts/icon.uix", null));
        Assert.Equal(Path.Combine(game.Folder, "menus", "a", "icon.uix"), SceneFiles.Find(document, "a/icon.uix", null));
        // A folder that only starts the same is another one.
        Assert.False(SceneFiles.IsInReach(document, Path.Combine(game.Folder, "menus2", "icon.uix"), null));
    }
}
