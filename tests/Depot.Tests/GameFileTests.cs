using Depot.Documents;

namespace Depot.Tests;

/// <summary>Reading a game's file and its folder, by the rules depot-core's GameTests hold the player to.</summary>
public sealed class GameFileTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public GameFileTests()
    {
        folder.File("start.uix", "");
        folder.File("look.xml", "");
    }

    public void Dispose() => folder.Dispose();

    private GameFile Parse(string attributes) => GameFile.Parse($"<Game {attributes}/>", folder.Path);

    [Fact]
    public void AFileIsInTheNearestGameThatCanBeRead()
    {
        Directory.CreateDirectory(Path.Combine(folder.Path, "parts/small"));
        var file = folder.File("parts/small/icon.uix", "");
        folder.File("parts/game.xml", "<Something/>");
        folder.File(GameFile.FileName, "<Game version=\"1\" name=\"G\" start=\"start.uix\"/>");
        Assert.Equal(Path.GetFullPath(folder.Path), GameFile.Around(file)?.Folder);
        folder.File("parts/game.xml", "<Game version=\"1\" name=\"Nearer\" start=\"small/icon.uix\"/>");
        Assert.Equal("Nearer", GameFile.Around(file)?.Name);
        using TemporaryFolder alone = new();
        Assert.Null(GameFile.Around(alone.File("a.uix", "")));
    }

    [Fact]
    public void AGameSaysWhatItIs()
    {
        var game = Parse("version=\"1\" name=\" Dress Up Zack! \" start=\"start.uix\" appearance=\"look.xml\" mode=\"light\"");
        Assert.Equal(("Dress Up Zack!", "dress-up-zack", true), (game.Name, game.Id, game.IsLight));
        Assert.Equal((Path.Combine(folder.Path, "start.uix"), Path.Combine(folder.Path, "look.xml")), (game.Start, game.Appearance));

        var plain = GameFile.Parse("<Game version=\"1\" name=\"G\" start=\"start.uix\" new=\"1\"><Newer><Deeper/></Newer></Game>", folder.Path);
        Assert.Equal((null, false), (plain.Appearance, plain.IsLight));
    }

    [Theory]
    [InlineData("name=\"G\" start=\"start.uix\"", TextKeys.GameVersion)]
    [InlineData("version=\"0\" name=\"G\" start=\"start.uix\"", TextKeys.GameVersion)]
    [InlineData("version=\"1\" name=\" \" start=\"start.uix\"", TextKeys.GameName)]
    [InlineData("version=\"1\" name=\"G\"", TextKeys.GameStart)]
    [InlineData("version=\"1\" name=\"日本\" start=\"start.uix\"", TextKeys.GameId)]
    [InlineData("version=\"1\" name=\"G\" id=\"../g\" start=\"start.uix\"", TextKeys.GameId)]
    [InlineData("version=\"1\" name=\"G\" start=\"start.uix\" mode=\"dim\"", TextKeys.GameMode)]
    [InlineData("version=\"1\" name=\"G\" start=\"a/../start.uix\"", TextKeys.GameOutside)]
    [InlineData("version=\"1\" name=\"G\" start=\"/start.uix\"", TextKeys.GameOutside)]
    [InlineData("version=\"1\" name=\"G\" start=\"gone.uix\"", TextKeys.GameMissing)]
    [InlineData("version=\"1\" name=\"G\" start=\"start.uix\" appearance=\"gone.xml\"", TextKeys.GameMissing)]
    public void AGameThatWouldntPlayIsRefusedWithTheReason(string attributes, string reason)
    {
        // The reason is the last thing said, after the line.
        var said = Assert.Throws<DocumentException>(() => Parse(attributes)).Message;
        Assert.Matches(Said.Pattern(TextKeys.GameUnreadable), said);
        Assert.Matches(Said.Pattern(reason), said);
    }

    [Fact]
    public void AFolderWithoutAGameFileIsntAGame()
    {
        Assert.True(GameFile.IsGame(folder.Path));
        Assert.False(GameFile.IsGame(Path.Combine(folder.Path, "start.uix")));
        Assert.Matches(Said.Pattern(TextKeys.GameNotAGame), Assert.Throws<DocumentException>(() => GameFile.Open(folder.Path)).Message);
        Assert.Matches(Said.Pattern(TextKeys.GameTooNew), Assert.Throws<DocumentException>(() => Parse("version=\"2\"")).Message);
    }

    [Fact]
    public void ChangingAGameKeepsTheRestOfItsFileAndTheIdItHad()
    {
        const string Written = "<?xml version=\"1.0\"?>\n<!-- Mine. -->\n<Game version=\"1\" name=\"Old Name\" start=\"start.uix\" newer=\"yes\"/>\n";
        var path = folder.File(GameFile.FileName, Written);
        folder.File("other.uix", "");

        var changed = GameFile.Open(folder.Path).Change("New & Better", "other.uix", "look.xml", isLight: true);
        Assert.Equal(("New & Better", "old-name", true), (changed.Name, changed.Id, changed.IsLight));
        Assert.Equal(changed.Start, GameFile.Open(folder.Path).Start);
        var text = File.ReadAllText(path);
        Assert.StartsWith("<?xml version=\"1.0\"?>\n<!-- Mine. -->\n<Game version=\"1\" name=\"New &amp; Better\" start=\"other.uix\" newer=\"yes\"", text, StringComparison.Ordinal);

        Assert.Throws<DocumentException>(() => changed.Change("X", "gone.uix", null, isLight: true));
        Assert.Equal(text, File.ReadAllText(path));
    }

    [Fact]
    public void WhatsInAGameIsListedByWhatItIs()
    {
        folder.File(GameFile.FileName, "<Game version=\"1\" name=\"G\" start=\"start.uix\" appearance=\"look.xml\"/>");
        Directory.CreateDirectory(Path.Combine(folder.Path, "art"));
        foreach (var name in new[] { "start.lua", "art/b.PNG", "art/a.png", "font.ttf", "words.json", "README.md", "other.xml", ".start.uix.saving", ".hidden.uix" })
            folder.File(name, "");
        Assert.Equal(
            ["font.ttf Font", "look.xml Appearance", "start.lua Script", "start.uix Document", "words.json Data", "a.png Picture art", "b.PNG Picture art"],
            GameFiles.List(GameFile.Open(folder.Path)).Select(each => $"{each.Name} {each.Kind} {each.Folder}".TrimEnd()));
    }

    [Fact]
    public void AddingPicturesReplacesNothing()
    {
        folder.File(GameFile.FileName, "<Game version=\"1\" name=\"G\" start=\"start.uix\"/>");
        var game = GameFile.Open(folder.Path);
        using TemporaryFolder elsewhere = new();
        var hat = elsewhere.File("hat.png", "one");
        Assert.Equal([Path.Combine(folder.Path, "art", "hat.png")], GameFiles.AddPictures(game, [hat]));
        elsewhere.File("hat.png", "two");
        var second = Assert.Single(GameFiles.AddPictures(game, [hat]));
        Assert.Equal("hat-2.png", Path.GetFileName(second));
        Assert.Equal(("one", "two"), (File.ReadAllText(Path.Combine(folder.Path, "art", "hat.png")), File.ReadAllText(second)));
        // One that's in the game already is left where it is.
        Assert.Equal([second], GameFiles.AddPictures(game, [second]));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(folder.Path, "art")).Length);
    }
}
