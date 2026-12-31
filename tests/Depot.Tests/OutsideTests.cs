using Avalonia.Controls;
using AvaloniaEdit;
using Depot.Documents;

namespace Depot.Tests;

/// <summary>Files changed by another program while they're open.</summary>
public sealed class OutsideTests : IDisposable
{
    private const string First = "<UIScript version=\"1\"><Window width=\"200\" height=\"100\"/></UIScript>";
    private const string Theirs = "<UIScript version=\"1\"><Window width=\"300\" height=\"100\"/></UIScript>";

    private readonly TemporaryFolder folder = new();

    public OutsideTests()
    {
        folder.File(GameFile.FileName, "<Game version=\"1\" name=\"G\" start=\"a.uix\"/>");
        folder.File("a.uix", First);
        folder.File("a.lua", "a = 1\n");
        folder.File("b.uix", First);
    }

    public void Dispose() => folder.Dispose();

    private string At(string name) => Path.Combine(folder.Path, name);

    private string Read(string name) => File.ReadAllText(At(name));

    private static string Status(MainWindow window) => window.Get<TextBlock>("Status").Text!;

    private static void Type(MainWindow window, string text, string editor = "Editor") => window.Get<TextEditor>(editor).Document.Insert(0, text);

    private MainWindow OpenGame(bool shown = false)
    {
        MainWindow window = new(rendererPath: null);
        if (shown)
            window.Show();
        Assert.True(window.OpenGameAsync(folder.Path).Result);
        return window;
    }

    private static void Answer(MainWindow window, bool useTheirs)
    {
        TestApp.RunUntil(() => window.OwnedWindows.Count == 1, TimeSpan.FromSeconds(5));
        Assert.IsType<ChangedDialog>(window.OwnedWindows[0]).Close(useTheirs);
        TestApp.RunUntil(() => window.OwnedWindows.Count == 0, TimeSpan.FromSeconds(5));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public void WhatsOnlyChangedOutsideIsTakenInAndUndoBringsItBack() => TestApp.Run(() =>
    {
        var window = OpenGame();
        window.Open(At("b.uix"));
        folder.File("a.lua", "a = 2\n");
        folder.File("a.uix", Theirs);
        folder.File("b.uix", Theirs);
        Assert.True(window.NoticeChangesAsync().IsCompletedSuccessfully);

        Assert.Equal(Theirs, window.Text);
        Assert.Equal(Words.Get(TextKeys.StatusChangedOutside, "a.uix, a.lua, b.uix"), Status(window));
        Assert.Empty(window.UnsavedNames);
        window.Undo();
        Assert.Equal(First, window.Text);
        Assert.Equal(["b.uix"], window.UnsavedNames);

        window.Open(At("a.uix"));
        Assert.Equal((Theirs, "a = 2\n"), (window.Text, window.Tabs[0].ScriptText.Text));
    });

    [Fact]
    public void WhatWasTakenInIsStillSaidOnceItsDrawn() => TestApp.Run(() =>
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        window.OpenGameAsync(folder.Path).Wait();
        folder.File("a.uix", Theirs);
        Assert.True(window.NoticeChangesAsync().IsCompletedSuccessfully);
        TestApp.RunUntil(() => window.Frames?.Width == 300, TimeSpan.FromSeconds(5));
        Assert.Equal(Words.Get(TextKeys.StatusChangedOutside, "a.uix"), Status(window));
    });

    [Fact]
    public void SavingWhatWasntChangedHereKeepsTheOtherChange() => TestApp.Run(() =>
    {
        var window = OpenGame();
        folder.File("a.uix", Theirs);
        Assert.True(window.Save());
        Assert.Equal((Theirs, Theirs), (Read("a.uix"), window.Text));
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatsChangedInBothIsAskedAboutAndNeverWrittenOver(bool useTheirs) => TestApp.Run(() =>
    {
        var window = OpenGame(shown: true);
        Type(window, "-- mine\n", "ScriptEditor");
        folder.File("a.lua", "-- theirs\n");
        Assert.False(window.Save());
        Assert.Equal(Words.Get(TextKeys.DocumentChangedOutside, "a.lua"), Status(window));
        Assert.Equal("-- theirs\n", Read("a.lua"));

        Answer(window, useTheirs);
        Assert.Equal("-- theirs\n", Read("a.lua"));
        var script = window.Tabs[0].ScriptText;
        Assert.Equal(useTheirs ? "-- theirs\n" : "-- mine\na = 1\n", script.Text);
        Assert.Equal(!useTheirs, window.HasUnsavedChanges);
        if (useTheirs)
        {
            script.UndoStack.Undo();
            Assert.Equal("-- mine\na = 1\n", script.Text);
        }

        // It's been answered, so it saves without asking again.
        Assert.True(window.Save());
        Assert.Equal("-- mine\na = 1\n", Read("a.lua"));
        Assert.Empty(window.OwnedWindows);
    });

    [Fact]
    public void EachFileChangedInBothIsAskedAboutOnce() => TestApp.Run(() =>
    {
        var window = OpenGame(shown: true);
        Type(window, " ");
        Type(window, "-- mine\n", "ScriptEditor");
        folder.File("a.uix", Theirs);
        folder.File("a.lua", "-- theirs\n");
        var noticing = window.NoticeChangesAsync();
        Assert.True(window.NoticeChangesAsync().IsCompletedSuccessfully);
        TestApp.RunUntil(() => window.OwnedWindows.Count == 1, TimeSpan.FromSeconds(5));
        ((ChangedDialog)window.OwnedWindows[0]).Close(true);
        TestApp.RunUntil(() => window.Text == Theirs && window.OwnedWindows.Count == 1, TimeSpan.FromSeconds(5));
        ((ChangedDialog)window.OwnedWindows[0]).Close(false);
        TestApp.RunUntil(() => noticing.IsCompleted, TimeSpan.FromSeconds(5));
        Assert.Equal(["a.lua"], window.UnsavedNames);
    });

    [Fact]
    public void AFileThatsGoneIsMadeAgainAndOneChangedToTheSameNeedsNoAnswer() => TestApp.Run(() =>
    {
        var window = OpenGame();
        Type(window, " ");
        File.Delete(At("a.uix"));
        Assert.True(window.Save());
        Assert.Equal(" " + First, Read("a.uix"));

        Type(window, " ");
        folder.File("a.uix", "  " + First);
        Assert.True(window.Save());
        Assert.False(window.HasUnsavedChanges);
    });

    [Fact]
    public void AFileThatCantBeReadNowIsLeftAlone() => TestApp.Run(() =>
    {
        var window = OpenGame();
        Type(window, " ");
        byte[] theirs = [0xC3, 0x28];
        File.WriteAllBytes(At("a.uix"), theirs);
        Assert.True(window.NoticeChangesAsync().IsCompletedSuccessfully);
        Assert.False(window.Save());
        Assert.Equal(Words.Get(TextKeys.DocumentNotUtf8, "a.uix"), Status(window));
        Assert.Equal(theirs, File.ReadAllBytes(At("a.uix")));
        Assert.Equal(" " + First, window.Text);
    });
}
