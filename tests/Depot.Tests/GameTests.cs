using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using AvaloniaEdit;
using Depot.Documents;
using Depot.Menus;
using Depot.Parts;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>A game open in the window: its files, its scripts, and what it's drawn with.</summary>
public sealed class GameTests : IDisposable
{
    private const string Closet = "<UIScript version=\"1\"><Shell width=\"300\" height=\"200\"/><Button name=\"fan\" text=\"Fan\" x=\"0\" y=\"0\" width=\"50\" height=\"20\"/><Text name=\"said\" text=\"?\" x=\"0\" y=\"40\" width=\"50\" height=\"20\"/></UIScript>";
    private const string Credits = "<UIScript version=\"1\"><Window width=\"200\" height=\"100\"/></UIScript>";
    private const string Script = "function on_press(it)\n  if it.name == \"fan\" then\n  end\nend\n";
    private const string Look = "<Appearance version=\"1\"/>";

    private readonly TemporaryFolder folder = new();

    public GameTests()
    {
        folder.File(GameFile.FileName, "<Game version=\"1\" name=\"Zack\" start=\"closet.uix\" appearance=\"look.xml\" mode=\"light\"/>");
        folder.File("look.xml", Look);
        folder.File("closet.uix", Closet);
        folder.File("closet.lua", Script);
        folder.File("credits.uix", Credits);
    }

    public void Dispose() => folder.Dispose();

    private string At(string name) => Path.Combine(folder.Path, name);

    private static TextEditor Editor(MainWindow window, string name = "Editor") => window.Get<TextEditor>(name);

    private static TextEditor ScriptEditor(MainWindow window) => Editor(window, "ScriptEditor");

    private static FileRow Row(MainWindow window, string name) => window.FileRows.Single(row => row.Name == name);

    private (MainWindow Window, FakeRenderer Drawn) OpenGame(bool shown = false)
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        if (shown)
            window.Show();
        Assert.True(window.OpenGameAsync(folder.Path).Result);
        return (window, renderer);
    }

    [Fact]
    public void AGameOpensAtItsStartAndIsDrawnAsItsPlayed() => TestApp.Run(() =>
    {
        var (window, renderer) = OpenGame();
        Assert.Equal(At("closet.uix"), window.Document!.Path);
        Assert.Equal((At("look.xml"), CanvasLook.StandardLight), (window.AppearancePath, window.Look));
        Assert.Equal(("standard-light", At("look.xml")), (renderer.Requests[^1].Theme, renderer.Requests[^1].Appearance));
        Assert.Equal(Words.Get(TextKeys.TitleInGame, "closet.uix", "Zack"), window.Title);
        Assert.True(window.Get<DockPanel>("FilesPane").IsVisible);
        Assert.Equal(["Zack", Words.Get(TextKeys.FilesDocuments), "closet.uix", "closet.lua", "credits.uix", Words.Get(TextKeys.FilesAppearanceGroup), "look.xml"], window.FileRows.Select(row => row.Name));
        Assert.Equal(("Shell", Words.Get(TextKeys.FilesStart)), (Row(window, "closet.uix").Kind, Row(window, "closet.uix").Note));
        Assert.Equal((PartPicture.Script, 2), (Row(window, "closet.lua").Kind, Row(window, "closet.lua").Depth));
    });

    [Fact]
    public void WithoutAGameThereAreNoFilesAndNoScripts() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.Open(At("closet.uix"));
        window.Select(1);
        Assert.False(window.Get<DockPanel>("FilesPane").IsVisible);
        Assert.False(window.Get<ToggleButton>("ScriptToggle").IsVisible);
        Assert.Empty(window.Inspector.ScriptButtons);
        Assert.Null(window.Tabs[0].Script);
    });

    private static Border Offer(MainWindow window) => window.Get<Border>("GameOffer");

    private static void Click(MainWindow window, string button) =>
        window.Get<Button>(button).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [Fact]
    public void ADocumentFromAGameOffersTheGameAndComesAlong() => TestApp.Run(() =>
    {
        Directory.CreateDirectory(At("parts"));
        var part = folder.File("parts/icon.uix", "<UIScript version=\"1\"><Scene width=\"20\" height=\"20\"/></UIScript>");
        MainWindow window = new(rendererPath: null);
        window.Open(part);
        Assert.True(Offer(window).IsVisible);
        Assert.Equal(Words.Get(TextKeys.OfferGame, "icon.uix", "Zack"), window.Get<TextBlock>("GameOfferText").Text);
        Assert.Null(window.Game);

        Click(window, "GameOfferOpen");
        Assert.Equal("Zack", window.Game!.Name);
        Assert.Equal(part, window.Document!.Path);
        Assert.Equal(At("look.xml"), window.AppearancePath);
        Assert.Single(window.Tabs);
        Assert.False(Offer(window).IsVisible);
        window.Open(At("closet.uix"));
        Assert.False(Offer(window).IsVisible);
    });

    [Fact]
    public void AGameTurnedDownIsntOfferedAgainButIsInTheMenu() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        var item = window.Menus.SelectMany(menu => menu.Entries).OfType<MenuCommand>().Single(each => each.Title == Words.Get(TextKeys.ItemOpenItsGame));
        window.New(BlankDocument.Window);
        Assert.False(Offer(window).IsVisible);
        Assert.False(item.IsEnabled!());
        window.Open(At("closet.uix"));
        Assert.True(Offer(window).IsVisible);
        Click(window, "GameOfferHide");
        Assert.False(Offer(window).IsVisible);
        window.Open(At("credits.uix"));
        Assert.False(Offer(window).IsVisible);
        Assert.True(item.IsEnabled!());
        item.Run();
        Assert.Equal(("Zack", At("credits.uix")), (window.Game!.Name, window.Document!.Path));
    });

    [Fact]
    public void TakingTheOfferAsksAboutWhatsUnsaved() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.Show();
        window.Open(At("credits.uix"));
        Editor(window).Document.Insert(0, " ");
        var opening = window.OpenItsGameAsync();
        TestApp.RunUntil(() => window.OwnedWindows.Count == 1, TimeSpan.FromSeconds(5));
        ((UnsavedDialog)window.OwnedWindows[0]).Close(UnsavedChoice.Cancel);
        TestApp.RunUntil(() => opening.IsCompleted, TimeSpan.FromSeconds(5));
        Assert.False(opening.Result);
        Assert.Null(window.Game);
        Assert.Equal(" " + Credits, window.Text);
        Assert.True(Offer(window).IsVisible);
        window.Undo();
        window.Close();
    });

    [Fact]
    public void OpeningAGameAsksAboutWhatItTakesThePlaceOf() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.Show();
        window.New(BlankDocument.Window);
        Editor(window).Document.Insert(0, " ");
        var opening = window.OpenGameAsync(folder.Path);
        TestApp.RunUntil(() => window.OwnedWindows.Count == 1, TimeSpan.FromSeconds(5));
        ((UnsavedDialog)window.OwnedWindows[0]).Close(UnsavedChoice.Cancel);
        TestApp.RunUntil(() => opening.IsCompleted, TimeSpan.FromSeconds(5));
        Assert.False(opening.Result);
        Assert.Null(window.Game);
        Assert.True(Assert.Single(window.Tabs).File!.IsUntitled);
        window.Undo();
        window.Close();
    });

    [Fact]
    public void AGameThatCantBeReadLeavesWhatsOpen() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        using TemporaryFolder other = new();
        Assert.False(window.OpenGameAsync(other.Path).Result);
        Assert.Matches(Said.Pattern(TextKeys.GameNotAGame), window.Get<TextBlock>("Status").Text!);
        Assert.Equal("Zack", window.Game!.Name);
        Assert.Single(window.Tabs);
    });

    [Fact]
    public void AnAppearanceHudiniRefusesLeavesTheGameOpenWithoutIt() => TestApp.Run(() =>
    {
        folder.File("look.xml", "<Nonsense/>");
        MainWindow window = new(rendererPath: null);
        Assert.True(window.OpenGameAsync(folder.Path).Result);
        Assert.Null(window.AppearancePath);
        Assert.Matches(Said.Pattern(TextKeys.StatusAppearanceRefusedNone), window.Get<TextBlock>("Status").Text!);
        Assert.Equal(At("closet.uix"), window.Document!.Path);
    });

    [Fact]
    public void SavingSavesTheDocumentAndItsScript() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        ScriptEditor(window).Document.Insert(0, "-- 1\n");
        Assert.Equal(["closet.lua"], window.UnsavedNames);
        Assert.True(Row(window, "closet.lua").IsUnsaved);
        Assert.False(Row(window, "closet.uix").IsUnsaved);

        Assert.True(window.Save());
        Assert.Equal("-- 1\n" + Script, File.ReadAllText(At("closet.lua")));
        Assert.Equal(Closet, File.ReadAllText(At("closet.uix")));
        Assert.False(window.HasUnsavedChanges);
        Assert.False(Row(window, "closet.lua").IsUnsaved);
    });

    [Fact]
    public void AScriptIsMadeOnlyWhenSomethingsWrittenInIt() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        window.Open(At("credits.uix"));
        window.Save();
        Assert.False(File.Exists(At("credits.lua")));

        ScriptEditor(window).Document.Insert(0, "x = 1\n");
        Assert.Equal(["credits.lua"], window.UnsavedNames);
        // Someone else's, made in the meantime, isn't replaced.
        folder.File("credits.lua", "theirs");
        Assert.False(window.Save());
        Assert.Equal(Words.Get(TextKeys.DocumentChangedOutside, "credits.lua"), window.Get<TextBlock>("Status").Text);
        Assert.Equal("theirs", File.ReadAllText(At("credits.lua")));

        File.Delete(At("credits.lua"));
        Assert.True(window.Save());
        Assert.Equal("x = 1\n", File.ReadAllText(At("credits.lua")));
        Assert.Equal(2, Row(window, "credits.lua").Depth);
        ScriptEditor(window).Document.Insert(0, "y = 1\n");
        Assert.True(window.Save());
    });

    [Fact]
    public void TheInspectorGoesToTheLineThatAnswersAControl() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        window.Select(1);
        var button = window.Inspector.ScriptButtons["on_press"];
        Assert.Equal(Words.Get(TextKeys.InspectorScriptLine, 2), button.Content);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(BottomPane.Script, window.ShownPane);
        Assert.Equal(2, ScriptEditor(window).TextArea.Caret.Line);
        Assert.False(window.HasUnsavedChanges);

        // Words by themselves do nothing for a script to hear.
        window.Select(2);
        Assert.Empty(window.Inspector.ScriptButtons);
    });

    [Fact]
    public void AddToScriptWritesAPlaceForAControlThatUndoTakesBack() => TestApp.Run(() =>
    {
        folder.File("closet.lua", "-- Mine.\n");
        var (window, _) = OpenGame();
        window.Select(1);
        var button = window.Inspector.ScriptButtons["on_press"];
        Assert.Equal(Words.Get(TextKeys.InspectorAddToScript), button.Content);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.Equal("-- Mine.\n\nfunction on_press(it)\n  if it.name == \"fan\" then\n    \n  end\nend\n", ScriptEditor(window).Text);
        Assert.Equal((5, 5), (ScriptEditor(window).TextArea.Caret.Line, ScriptEditor(window).TextArea.Caret.Column));
        Assert.Equal(Words.Get(TextKeys.InspectorScriptLine, 4), button.Content);
        Assert.Equal(Closet, window.Text);

        Assert.True(window.Get<Button>("UndoButton").IsEnabled);
        window.Undo();
        Assert.Equal("-- Mine.\n", ScriptEditor(window).Text);
        Assert.False(window.HasUnsavedChanges);
    });

    [Fact]
    public void UndoIsAboutWhatWasWorkedOnLast() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame(shown: true);
        window.Toggle(BottomPane.Script);
        Dispatcher.UIThread.RunJobs();
        ScriptEditor(window).TextArea.Focus();
        ScriptEditor(window).Document.Insert(0, "-- 1\n");
        Assert.True(window.IsWritingScript);
        // Designing with the script on show, then undoing, takes back the design.
        window.Get<Panel>("CanvasHost").Focus();
        window.Select(1);
        window.Nudge(1, 0);
        Assert.False(window.IsWritingScript);
        window.Undo();
        Assert.Equal((Closet, "-- 1\n" + Script), (window.Text, ScriptEditor(window).Text));

        // A button isn't work, so it leaves Undo with the script.
        ScriptEditor(window).TextArea.Focus();
        window.Get<Button>("UndoButton").Focus();
        window.Undo();
        Assert.Equal(Script, ScriptEditor(window).Text);
        window.Close();
    });

    [Fact]
    public void EachTabKeepsItsScript() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        ScriptEditor(window).Document.Insert(0, "-- 1\n");
        window.Open(At("credits.uix"));
        Assert.Equal("", ScriptEditor(window).Text);
        window.GoToNext(1);
        Assert.Equal("-- 1\n" + Script, ScriptEditor(window).Text);
        ScriptEditor(window).Undo();
        Assert.Equal(Script, ScriptEditor(window).Text);
        window.Undo();
    });

    [Fact]
    public void SavingAsAnotherDocumentTakesTheScriptAlongAndReplacesNone() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        folder.File("taken.lua", "theirs");
        Assert.False(window.SaveAs(At("taken.uix")));
        Assert.Matches(Said.Pattern(TextKeys.StatusScriptExists), window.Get<TextBlock>("Status").Text!);
        Assert.False(File.Exists(At("taken.uix")));
        Assert.Equal("theirs", File.ReadAllText(At("taken.lua")));

        ScriptEditor(window).Document.Insert(0, "-- 1\n");
        Assert.True(window.SaveAs(At("copy.uix")));
        Assert.Equal((Script, "-- 1\n" + Script), (File.ReadAllText(At("closet.lua")), File.ReadAllText(At("copy.lua"))));
        Assert.Equal(At("copy.lua"), window.Tabs[0].Script!.Path);
        Assert.False(window.HasUnsavedChanges);
    });

    [Fact]
    public void TheLowerPaneCanHaveTheWholeMiddle() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        var rows = window.Get<Grid>("Centre").RowDefinitions;
        window.Toggle(BottomPane.Script);
        rows[3].Height = new GridLength(150);
        window.IsPaneExpanded = true;
        Assert.Equal((new GridLength(0), GridLength.Star), (rows[0].Height, rows[3].Height));
        Assert.False(window.Get<Panel>("CanvasPane").IsVisible);
        // Another pane has the same room, and how tall it was is kept.
        window.Toggle(BottomPane.Text);
        Assert.True(window.IsPaneExpanded);
        window.IsPaneExpanded = false;
        Assert.Equal((GridLength.Star, new GridLength(150)), (rows[0].Height, rows[3].Height));

        // Putting the pane away can't leave the middle empty.
        window.IsPaneExpanded = true;
        window.Toggle(BottomPane.Text);
        Assert.False(window.IsPaneExpanded);
        Assert.True(window.Get<Panel>("CanvasPane").IsVisible);
        window.IsPaneExpanded = true;
        Assert.Equal(BottomPane.Text, window.ShownPane);
        window.IsPaneExpanded = false;
        Assert.Equal(new GridLength(150), rows[3].Height);
    });

    [Fact]
    public void RowsOpenDocumentsAndScriptsAndFoldGroups() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        window.Use(Row(window, "credits.uix"), opensOutside: false);
        Assert.Equal(At("credits.uix"), window.Document!.Path);
        window.Use(Row(window, "closet.lua"), opensOutside: false);
        Assert.Equal((At("closet.uix"), BottomPane.Script), (window.Document!.Path, window.ShownPane));

        window.Use(Row(window, Words.Get(TextKeys.FilesDocuments)), opensOutside: false);
        Assert.DoesNotContain(window.FileRows, row => row.Name == "closet.uix");
        window.Use(Row(window, Words.Get(TextKeys.FilesDocuments)), opensOutside: false);
        Assert.Contains(window.FileRows, row => row.Name == "closet.uix");
    });

    [Fact]
    public void AScriptWithNoDocumentHasATabOfItsOwn() => TestApp.Run(() =>
    {
        folder.File("rules.lua", "return {}\n");
        var (window, _) = OpenGame();
        var (canvas, text, expand) = (window.Get<Panel>("CanvasPane"), window.Get<ToggleButton>("TextToggle"), window.Get<ToggleButton>("ExpandToggle"));
        window.Use(Row(window, "rules.lua"), opensOutside: false);
        Assert.Equal((2, "return {}\n"), (window.Tabs.Count, ScriptEditor(window).Text));
        Assert.Equal(Words.Get(TextKeys.TitleInGame, "rules.lua", "Zack"), window.Title);
        Assert.Equal((BottomPane.Script, false, false, false), (window.ShownPane, canvas.IsVisible, text.IsEnabled, expand.IsEnabled));
        Assert.Equal("rules.lua", (window.Get<ListBox>("Files").SelectedItem as FileRow)?.Name);

        // Nothing takes it off the screen but the log, which gives it back.
        window.Toggle(BottomPane.Script);
        window.Toggle(BottomPane.Text);
        window.IsPaneExpanded = false;
        Assert.Equal((BottomPane.Script, true), (window.ShownPane, window.IsPaneExpanded));
        window.Toggle(BottomPane.Log);
        window.Toggle(BottomPane.Log);
        Assert.Equal(BottomPane.Script, window.ShownPane);

        ScriptEditor(window).Document.Insert(0, "-- Mine.\n");
        Assert.Equal(["rules.lua"], window.UnsavedNames);
        window.Undo();
        Assert.False(window.HasUnsavedChanges);
        window.Redo();
        Assert.True(window.Save());
        Assert.True(window.Save());
        Assert.Equal("-- Mine.\nreturn {}\n", File.ReadAllText(At("rules.lua")));

        // The document is as it was left, and so is what's under its canvas.
        window.GoTo(window.Tabs[0]);
        Assert.Equal((BottomPane.Text, false, true, true), (window.ShownPane, window.IsPaneExpanded, canvas.IsVisible, text.IsEnabled));
        Assert.True(window.Open(At("rules.lua")));
        Assert.Equal(2, window.Tabs.Count);
        ScriptEditor(window).Document.Insert(0, "-- More.\n");
        window.GoTo(window.Tabs[0]);
        Assert.True(window.SaveAll());
        Assert.StartsWith("-- More.", File.ReadAllText(At("rules.lua")), StringComparison.Ordinal);
        Assert.True(window.CloseTabAsync(window.Tabs[1]).Result);
    });

    [Fact]
    public void ANewSharedScriptReplacesNothingAndStaysInTheGame() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        Assert.True(window.AddScript(At("rules")));
        Assert.Equal((At("rules.lua"), Depot.Designer.ScriptEdits.Shared), (window.Tabs[^1].Script!.Path, File.ReadAllText(At("rules.lua"))));
        Assert.Contains(window.FileRows, row => row.Name == "rules.lua");

        // One that's there is opened, and a document's own is opened with its document.
        Assert.True(window.AddScript(At("closet.lua")));
        Assert.Equal((At("closet.uix"), Script), (window.Document!.Path, File.ReadAllText(At("closet.lua"))));

        var outside = Path.Combine(Path.GetTempPath(), $"depot-{Guid.NewGuid():N}.lua");
        Assert.False(window.AddScript(outside));
        Assert.False(File.Exists(outside));
        Assert.Matches(Said.Pattern(TextKeys.StatusScriptOutside), window.Get<TextBlock>("Status").Text!);
    });

    [Fact]
    public void AnotherProgramsChangeToASharedScriptIsTakenIn() => TestApp.Run(() =>
    {
        folder.File("rules.lua", "return {}\n");
        var (window, _) = OpenGame();
        Assert.True(window.Open(At("rules.lua")));
        File.WriteAllText(At("rules.lua"), "return { 1 }\n");
        window.NoticeChangesAsync().Wait();
        Assert.Equal("return { 1 }\n", ScriptEditor(window).Text);
        Assert.False(window.HasUnsavedChanges);
    });

    [Fact]
    public void ClosingTheLastTabLeavesTheGameOpen() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame(shown: true);
        window.Menus.SelectMany(menu => menu.Entries).OfType<Depot.Menus.MenuCommand>().Single(item => item.Title == Words.Get(TextKeys.ItemCloseTab)).Run();
        Dispatcher.UIThread.RunJobs();
        Assert.True(window.IsVisible);
        Assert.Empty(window.Tabs);
        Assert.Equal("Zack", window.Title);
        window.Use(Row(window, "closet.uix"), opensOutside: false);
        Assert.Single(window.Tabs);
        window.Close();
    });

    [Fact]
    public void SettingsAreWrittenOrSayWhyNot() => TestApp.Run(() =>
    {
        var (window, _) = OpenGame();
        GameDialog dialog = new(window.Game!, GameFiles.List(window.Game!));
        Assert.Equal(["closet.uix", "credits.uix"], (IEnumerable<string>)dialog.StartBox.ItemsSource!);
        Assert.Equal([Words.Get(TextKeys.GameNoAppearance), "look.xml"], (IEnumerable<string>)dialog.AppearanceBox.ItemsSource!);
        dialog.NameBox.Text = " ";
        dialog.Save();
        Assert.Equal(Words.Get(TextKeys.GameNeedsName), dialog.Problem);

        dialog.NameBox.Text = "Zack Again";
        dialog.AppearanceBox.SelectedIndex = 0;
        dialog.ModeBox.SelectedIndex = 0;
        dialog.Save();
        var saved = GameFile.Open(folder.Path);
        Assert.Equal(("Zack Again", "zack", null, false), (saved.Name, saved.Id, saved.Appearance, saved.IsLight));
    });
}
