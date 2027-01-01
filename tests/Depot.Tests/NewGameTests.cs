using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Depot.Documents;
using Depot.Interface;
using Depot.Menus;

namespace Depot.Tests;

/// <summary>Making a game: the folder it gets, and where it's asked for.</summary>
public sealed class NewGameTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    private string At(params string[] names) => Path.Combine([folder.Path, .. names]);

    private DocumentException Refused(string name, string parent) => Assert.Throws<DocumentException>(() => NewGame.Make(name, parent, 1280, 720));

    [Theory]
    [InlineData("Lemonade Stand", "lemonade-stand")]
    [InlineData("  \"Salt & Pepper\" <2> ", "salt-pepper-2")]
    public void AGameGetsAFolderOfItsOwnWithAllItNeeds(string name, string id)
    {
        var made = NewGame.Make(name, folder.Path, 800, 600);

        Assert.Equal((At(id), name.Trim(), id), (made.Folder, made.Name, made.Id));
        Assert.Equal([At(id)], Directory.GetFileSystemEntries(folder.Path));
        Assert.Equal(
            ["appearance.xml", "art/awning.png", "art/cup.png", "art/stand.png", "book.lua", "book.uix", "game.xml", "main.lua", "main.uix", "question.lua", "question.uix", "stand.lua", "stand.uix"],
            Directory.GetFiles(made.Folder, "*", SearchOption.AllDirectories).Select(each => Path.GetRelativePath(made.Folder, each).Replace('\\', '/')).Order(StringComparer.Ordinal));
        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], File.ReadAllBytes(Path.Combine(made.Folder, "art", "cup.png"))[..4]);
        // Read as Hudini reads them.
        var appearance = HudiniAppearance.Load(made.Appearance!);
        Assert.All(Directory.GetFiles(made.Folder, "*.uix"), each => Assert.Null(UIDocument.Read(DocumentFile.Open(each).Text, appearance).Problem));
        // An appearance's colours aren't checked as it's read, so its styles are read as a document's own.
        var styles = string.Concat(File.ReadLines(made.Appearance!).Where(line => line.Contains("<Style", StringComparison.Ordinal)));
        Assert.Null(UIDocument.Read($"<UIScript version=\"1\"><Window width=\"9\" height=\"9\"/>{styles}</UIScript>").Problem);
        Assert.Contains("width=\"800\" height=\"600\"", DocumentFile.Open(made.Start).Text);
    }

    [Fact]
    public void AGameCanStartEmpty()
    {
        var made = NewGame.Make("Hats", folder.Path, 800, 600, GameStart.EmptyScreen);

        Assert.Equal((At("hats"), "Hats", "hats"), (made.Folder, made.Name, made.Id));
        Assert.Equal(["appearance.xml", "game.xml", "main.uix"], Directory.GetFileSystemEntries(made.Folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        var screen = UIDocument.Read(DocumentFile.Open(made.Start).Text, HudiniAppearance.Load(made.Appearance!));
        Assert.Null(screen.Problem);
        var shell = Assert.Single(screen.Xml!.Children);
        Assert.Equal(("Shell", "800", "600"), (shell.Name, shell["width"], shell["height"]));
    }

    [Fact]
    public void AnEmptyGameIsntGivenTheStartersNameAndKeepsWhatWasTyped() => TestApp.Run(() =>
    {
        NewGameDialog dialog = new(folder.Path);
        var offered = dialog.NameBox.Text;
        dialog.StartBox.SelectedIndex = (int)GameStart.EmptyScreen;
        Assert.Equal("", dialog.NameBox.Text);
        dialog.StartBox.SelectedIndex = (int)GameStart.LemonadeStand;
        Assert.Equal(offered, dialog.NameBox.Text);

        dialog.NameBox.Text = "Hats";
        dialog.StartBox.SelectedIndex = (int)GameStart.EmptyScreen;
        Assert.Equal("Hats", dialog.NameBox.Text);
        dialog.Create();
        Assert.False(File.Exists(At("hats", "stand.uix")));
        Assert.Equal(At("hats"), dialog.Made?.Folder);
    });

    [Theory]
    [MemberData(nameof(Sizes))]
    public void WhatsHeldToAnEdgeIsWrittenThereAtEverySize(int width, int height)
    {
        var made = NewGame.Make("Game", folder.Path, width, height);
        var held = Interface.Xml.FlatXml.Parse(DocumentFile.Open(made.Start).Text).Children.Where(each => each["edgeOffsetRight"] is not null).ToList();
        Assert.NotEmpty(held);
        foreach (var each in held)
        {
            int Number(string attribute) => int.Parse(each[attribute]!, System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(width, Number("x") + Number("width") + Number("edgeOffsetRight"));
            Assert.InRange(Number("x"), -16, width);
            if (each["edgeOffsetBottom"] is not null)
                Assert.Equal(height, Number("y") + Number("height") + Number("edgeOffsetBottom"));
        }
    }

    public static TheoryData<int, int> Sizes => [.. NewGame.Sizes];

    [Fact]
    public void WhatCantBeAGameIsRefusedAndLeavesNothing()
    {
        Assert.Equal(Words.Get(TextKeys.GameNeedsName), Refused("  ", folder.Path).Message);
        Assert.Equal(Words.Get(TextKeys.NewGameNeedsLetter), Refused("東京", folder.Path).Message);
        Assert.Equal(Words.Get(TextKeys.NewGameNoFolder, At("gone")), Refused("Game", At("gone")).Message);
        Assert.Equal(Words.Get(TextKeys.NewGameNoFolder, "here"), Refused("Game", "here").Message);
        Assert.Empty(Directory.GetFileSystemEntries(folder.Path));

        folder.File("game", "someone's");
        Assert.Equal(Words.Get(TextKeys.NewGameTaken, "game"), Refused("Game!", folder.Path).Message);
        Assert.Equal("someone's", File.ReadAllText(At("game")));
    }

    [Fact]
    public void AFolderThatCantBeWrittenToSaysSo()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Folders are locked another way on Windows.");
            return;
        }

        var mode = File.GetUnixFileMode(folder.Path);
        File.SetUnixFileMode(folder.Path, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Assert.Matches(Said.Pattern(TextKeys.NewGameFailed), Refused("Game", folder.Path).Message);
        }
        finally
        {
            File.SetUnixFileMode(folder.Path, mode);
        }

        Assert.Empty(Directory.GetFileSystemEntries(folder.Path));
    }

    [Fact]
    public void AnInvisibleCharacterInANameIsASpace() => Assert.Equal("Lemonade Stand", NewGame.Make("Lemonade\u0001Stand", folder.Path, 800, 600).Name);

    [Fact]
    public void TheDialogSaysWhyNotAndKeepsWhatWasTyped() => TestApp.Run(() =>
    {
        NewGameDialog dialog = new(At("gone"));
        dialog.NameBox.Text = "Lemonade Stand";
        dialog.Create();
        Assert.Equal(Words.Get(TextKeys.NewGameNoFolder, At("gone")), dialog.Problem);
        Assert.Null(dialog.Made);
        Assert.Equal("Lemonade Stand", dialog.NameBox.Text);

        dialog.FolderBox.Text = folder.Path;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Null(dialog.Problem);
        dialog.Create();
        Assert.Equal(At("lemonade-stand"), dialog.Made?.Folder);
    });

    [Fact]
    public void TheStartersNameIsOfferedUntilItsTaken() => TestApp.Run(() =>
    {
        NewGameDialog first = new(folder.Path);
        first.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Equal(first.NameBox.Text, first.NameBox.SelectedText);
        first.Create();
        Assert.NotNull(first.Made);
        Assert.Equal("", new NewGameDialog(folder.Path).NameBox.Text);
    });

    [Fact]
    public void TabGoesThroughTheDialogInOrder() => TestApp.Run(() =>
    {
        NewGameDialog dialog = new(folder.Path);
        dialog.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.True(dialog.NameBox.IsFocused);
        dialog.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        Assert.True(dialog.FolderBox.IsFocused);
        dialog.Close();
    });

    [Fact]
    public void ANewGameIsOfferedTheFolderTheLastOneIsIn() => TestApp.Run(() =>
    {
        RecentDocuments recent = new(At("recent.json"));
        var elsewhere = NewGameDialog.FolderToOffer(recent);
        Assert.NotEqual(folder.Path, elsewhere);
        recent.Add(new RecentDocument(NewGame.Make("Game", folder.Path, 800, 600).Path, DateTimeOffset.Now));
        recent.Add(new RecentDocument(At("later.uix"), DateTimeOffset.Now));
        Assert.Equal(folder.Path, NewGameDialog.FolderToOffer(recent));
    });

    [Fact]
    public void TheMenuMakesAGameAndOpensIt() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.Show();
        AppMenu.Find(window.Menus, Words.Get(TextKeys.MenuFile), Words.Get(TextKeys.ItemNewGame))!.Run();
        TestApp.RunUntil(() => window.OwnedWindows.Count == 1, TimeSpan.FromSeconds(5));
        var dialog = Assert.IsType<NewGameDialog>(window.OwnedWindows[0]);
        dialog.NameBox.Text = "Lemonade Stand";
        dialog.FolderBox.Text = folder.Path;
        dialog.Create();
        TestApp.RunUntil(() => window.Game is not null, TimeSpan.FromSeconds(5));

        Assert.Equal("Lemonade Stand", window.Game!.Name);
        Assert.Equal(At("lemonade-stand", "main.uix"), window.Document!.Path);
        Assert.False(window.HasUnsavedChanges);
        window.Close();
    });

    [Fact]
    public void UnsavedChangesAreAskedAboutBeforeAGameIsMade() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.Show();
        window.New(BlankDocument.Window);
        window.Get<AvaloniaEdit.TextEditor>("Editor").Document.Insert(0, " ");
        var making = window.NewGameAsync();
        TestApp.RunUntil(() => window.OwnedWindows.Count == 1, TimeSpan.FromSeconds(5));
        Assert.IsType<UnsavedDialog>(window.OwnedWindows[0]).Close(UnsavedChoice.Cancel);
        TestApp.RunUntil(() => making.IsCompleted, TimeSpan.FromSeconds(5));
        Assert.Empty(window.OwnedWindows);
        Assert.True(window.HasUnsavedChanges);
    });

    [Fact]
    public void TheWelcomeWindowsFirstTileMakesAGame() => TestApp.Run(() =>
    {
        WelcomeWindow welcome = new(new RecentDocuments(At("recent.json")));
        List<WelcomeChoice> chosen = [];
        welcome.Chosen += chosen.Add;
        var tile = (Button)welcome.Get<StackPanel>("Kinds").Children[0];

        welcome.AskForGame = () => Task.FromResult<GameFile?>(null);
        tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Empty(chosen);

        welcome.AskForGame = () => Task.FromResult<GameFile?>(NewGame.Make("Game", folder.Path, 800, 600));
        tile.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(At("game"), Assert.Single(chosen).Game?.Folder);
        Assert.Null(chosen[0].Document);
    });
}
