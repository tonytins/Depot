using Avalonia.Controls;
using Avalonia.Threading;
using AvaloniaEdit;
using Depot.Documents;
using Depot.Playing;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>Playing a game from Depot, with a stand-in for depot-player.</summary>
public sealed class PlayTests : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly TemporaryFolder folder = new();

    public PlayTests()
    {
        folder.File(GameFile.FileName, "<Game version=\"1\" name=\"Zack\" start=\"closet.uix\"/>");
        folder.File("closet.uix", "<UIScript version=\"1\"><Shell width=\"300\" height=\"200\"/></UIScript>");
        folder.File("closet.lua", "one\ntwo\nthree\n");
    }

    public void Dispose() => folder.Dispose();

    // A stand-in that does what a script says, for a game whose folder is $1.
    private MainWindow OpenWith(string body)
    {
        var program = folder.File("player.sh", "#!/bin/sh\n" + body + "\n");
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        MainWindow window = new(rendererPath: null) { PlayerPath = program };
        Assert.True(window.OpenGameAsync(folder.Path).Result);
        return window;
    }

    private static string Status(MainWindow window) => window.Get<TextBlock>("Status").Text!;

    [Fact]
    public void PlayingSavesFirstAndLogsWhatsPrinted() => TestApp.Run(() =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The stand-in is a shell script.");
        var window = OpenWith("head -1 \"$1/closet.lua\"; echo \"$2\"");
        window.Get<TextEditor>("ScriptEditor").Document.Insert(0, "changed\n");
        Assert.True(window.Play());
        TestApp.RunUntil(() => !window.IsPlaying, Limit);
        Assert.Contains(window.LogLines, line => line.EndsWith("depot-player: changed", StringComparison.Ordinal));
        Assert.Contains(window.LogLines, line => line.EndsWith("--until-input-ends", StringComparison.Ordinal));
        Assert.False(window.HasUnsavedChanges);
        Assert.Matches(Said.Pattern(TextKeys.StatusPlayed), Status(window));
    });

    [Fact]
    public void StoppingLetsTheGameFinish() => TestApp.Run(() =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The stand-in is a shell script.");
        var window = OpenWith("cat >/dev/null; echo saved");
        Assert.True(window.Play());
        Assert.False(window.Play());
        Assert.True(window.IsPlaying);
        window.StopPlaying();
        TestApp.RunUntil(() => !window.IsPlaying, Limit);
        Assert.Contains(window.LogLines, line => line.EndsWith("saved", StringComparison.Ordinal));
    });

    [Fact]
    public void AGameThatWontStopIsEnded() => TestApp.Run(() =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The stand-in is a shell script.");
        var window = OpenWith("exec sleep 60");
        Assert.True(window.Play());
        window.StopPlaying();
        TestApp.RunUntil(() => !window.IsPlaying, Limit);
    });

    [Fact]
    public void AMistakeMarksItsScriptAndGoesToTheLine() => TestApp.Run(() =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The stand-in is a shell script.");
        var window = OpenWith("echo 'depot-player: closet.lua:3: no fan' >&2; echo 'depot-player: closet.lua:1: later' >&2");
        Assert.True(window.Play());
        TestApp.RunUntil(() => !window.IsPlaying, Limit);
        Assert.Equal("closet.lua:3: no fan", Status(window));
        Assert.Equal(Words.Get(TextKeys.FilesMistake, 3, "no fan"), window.FileRows.Single(row => row.Name == "closet.lua").Mistake);
        var button = window.Get<Button>("ShowLineButton");
        Assert.True(button.IsVisible);
        button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal((BottomPane.Script, 3), (window.ShownPane, window.Get<TextEditor>("ScriptEditor").TextArea.Caret.Line));

        // Changing the script takes the mark away, since the line may not be the one anymore.
        window.Get<TextEditor>("ScriptEditor").Document.Insert(0, "\n");
        Assert.Null(window.FileRows.Single(row => row.Name == "closet.lua").Mistake);
        Assert.False(button.IsVisible);
    });

    [Fact]
    public void AMistakeInASharedScriptOpensThatScript() => TestApp.Run(() =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The stand-in is a shell script.");
        folder.File("rules.lua", "one\n");
        var window = OpenWith("echo 'depot-player: rules.lua:1: no' >&2");
        Assert.True(window.Play());
        TestApp.RunUntil(() => !window.IsPlaying, Limit);
        Assert.NotNull(window.FileRows.Single(row => row.Name == "rules.lua").Mistake);
        var tabs = window.Tabs.Count;
        window.Get<Button>("ShowLineButton").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        // Whether the computer has a program for it isn't up to Depot.
        string[] said = [Words.Get(TextKeys.StatusOpenedOutside, "rules.lua"), Words.Get(TextKeys.StatusOpenOutsideFailed, "rules.lua")];
        TestApp.RunUntil(() => said.Contains(Status(window)), Limit);
        Assert.Equal(tabs, window.Tabs.Count);
    });

    [Fact]
    public void AGameThatCantBePlayedSaysWhy() => TestApp.Run(() =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The stand-in is a shell script.");
        var window = OpenWith("echo 'depot-player: no display' >&2; exit 1");
        Assert.True(window.Play());
        TestApp.RunUntil(() => !window.IsPlaying, Limit);
        Assert.Equal(Words.Get(TextKeys.StatusPlayerFailed, "Zack", "no display"), Status(window));

        MainWindow without = new(rendererPath: null) { PlayerPath = null };
        Assert.True(without.OpenGameAsync(folder.Path).Result);
        Assert.False(without.Play());
        Assert.Matches(Said.Pattern(TextKeys.StatusPlayerMissing), Status(without));

        MainWindow gone = new(rendererPath: null) { PlayerPath = Path.Combine(folder.Path, "nothing") };
        Assert.True(gone.OpenGameAsync(folder.Path).Result);
        Assert.False(gone.Play());
        Assert.False(gone.IsPlaying);
        Assert.Matches(Said.Pattern(TextKeys.StatusPlayerFailed), Status(gone));
    });

    [Fact]
    public void WhatCantBeSavedIsntPlayed() => TestApp.Run(() =>
    {
        var window = OpenWith("exit 0");
        window.Get<TextEditor>("ScriptEditor").Document.Insert(0, "changed\n");
        File.Delete(Path.Combine(folder.Path, "closet.lua"));
        Directory.CreateDirectory(Path.Combine(folder.Path, "closet.lua"));
        Assert.False(window.Play());
        Assert.Matches(Said.Pattern(TextKeys.DocumentUnsaved), Status(window));
        Assert.True(window.HasUnsavedChanges);
    });

    [Theory]
    [InlineData("closet.lua:31: nothing named \"a: b\"", "closet.lua", 31, "nothing named \"a: b\"")]
    [InlineData("rooms/hall.lua:2: x", "rooms/hall.lua", 2, "x")]
    [InlineData("closet.uix: ignored Button.new (line 3)", null, 0, null)]
    [InlineData("closet.lua:99999999999: x", null, 0, null)]
    public void AMistakeIsReadFromWhatThePlayerSays(string said, string? file, int line, string? what) =>
        Assert.Equal(file is null ? null : new ScriptMistake(file, line, what!), ScriptMistake.Read(said));

    [Fact]
    public void EachProgramIsFoundInItsOwnPlace()
    {
        var app = Directory.CreateDirectory(Path.Combine(folder.Path, "src", "Depot")).FullName;
        var built = Directory.CreateDirectory(Path.Combine(folder.Path, "depot-player", ".build", "debug")).FullName;
        var program = Path.Combine(built, ProgramLocation.FileName("depot-player"));
        File.WriteAllText(program, "");
        Assert.Equal(program, ProgramLocation.Find("depot-player", null, app, null));
        Assert.Null(RendererLocation.Find(null, app, null));
    }
}
