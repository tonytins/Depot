using Avalonia.Controls;
using AvaloniaEdit;
using Depot.Logging;
using Depot.Rendering;
using NLog;

namespace Depot.Tests;

/// <summary>The Log tab: what depot-render says on standard error, and what Hudini left out of each picture.</summary>
public sealed class LogTests : IDisposable
{
    private const string Document = """
        <UIScript version="1">
          <Window width="200" height="100"/>
          <Button name="ok" x="10" y="20" width="80" height="24" text="OK"/>
        </UIScript>
        """;

    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    private static FrameMap Frames(string[]? ignored = null, string[]? images = null, string[]? strings = null, string[]? notes = null) =>
        new("window", 200, 130, new FrameRect(0, 30, 200, 100), [], images ?? [], strings ?? [], ignored ?? [], notes ?? []);

    [Fact]
    public void EveryNoteOfTheFirstPictureIsNew()
    {
        var notes = DrawNotes.New(null, Frames(["Button.glow (line 3)"], ["art"], ["0x1:2"], ["line 4: a menu"]), "chat.uix");

        Assert.Equal(
        [
            (LogLevel.Warn, Words.Get(TextKeys.LogIgnored, "chat.uix", "Button.glow (line 3)")),
            (LogLevel.Warn, Words.Get(TextKeys.LogMissingImage, "chat.uix", "art")),
            (LogLevel.Warn, Words.Get(TextKeys.LogMissingString, "chat.uix", "0x1:2")),
            (LogLevel.Info, Words.Get(TextKeys.LogUisNote, "chat.uix", "line 4: a menu")),
        ], notes);
    }

    [Fact]
    public void ANoteIsNewOnlyWhenItAppears()
    {
        var before = Frames(["Button.glow (line 3)"]);

        Assert.Empty(DrawNotes.New(before, Frames(["Button.glow (line 3)"]), "chat.uix"));
        Assert.Equal(
            [(LogLevel.Warn, Words.Get(TextKeys.LogIgnored, "chat.uix", "Text.blink (line 5)"))],
            DrawNotes.New(before, Frames(["Button.glow (line 3)", "Text.blink (line 5)"]), "chat.uix"));
    }

    [Fact]
    public void ALineIsLoggedAsItWasSaid()
    {
        using DepotLog log = new();

        // depot-render's lines can hold braces, which NLog would otherwise read as a message template.
        log.Renderer.Info("couldn't load {font} at 0");

        Assert.EndsWith("depot-render: couldn't load {font} at 0", Assert.Single(log.Buffer.Lines));
    }

    [Fact]
    public void TheLogKeepsOnlyItsNewestLines()
    {
        using DepotLog log = new();

        for (var line = 0; line < LogBuffer.Capacity + 5; line++)
            log.Hudini.Info(line.ToString(System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(LogBuffer.Capacity, log.Buffer.Lines.Count);
        Assert.EndsWith("Hudini: 5", log.Buffer.Lines[0]);
    }

    [Fact]
    public void APicturesNotesAreLoggedOnceAndShownInTheLogTab() => TestApp.Run(() =>
    {
        FakeRenderer fake = new();
        // Hudini ignores an attribute in every picture of the document.
        MainWindow window = new(async request =>
        {
            var reply = await fake.RenderAsync(request);
            return reply with { Frames = reply.Frames! with { IgnoredAttributes = ["Button.glow (line 3)"] } };
        });
        var path = folder.File("chat.uix", Document);

        window.Open(path);
        window.Get<TextEditor>("Editor").Document.Insert(0, "<!-- edited -->\n");
        TestApp.RunUntil(() => fake.Requests.Count(request => request.Title == "chat") == 2, TimeSpan.FromSeconds(5));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var said = Words.Get(TextKeys.LogIgnored, "chat.uix", "Button.glow (line 3)");
        // Once, though both pictures of chat.uix ignored it. The window may have drawn another document first.
        Assert.Single(window.LogLines, line => line.EndsWith(said, StringComparison.Ordinal));
        Assert.Contains(said, window.Get<TextEditor>("LogView").Text);
    });

    [Fact]
    public void WhatDepotRenderSaysOnStandardErrorIsLogged() => TestApp.Run(() =>
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The stand-in for depot-render is a shell script.");
        if (OperatingSystem.IsWindows())
            return;
        var script = folder.File("depot-render", """
            #!/bin/sh
            while read line; do echo 'raylib: no font {x}' >&2; echo '{"error":"no picture"}'; done
            """);
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        MainWindow window = new(script);

        window.Open(folder.File("chat.uix", Document));
        TestApp.RunUntil(() => window.Get<TextEditor>("LogView").Text.Contains("raylib: no font {x}", StringComparison.Ordinal), TimeSpan.FromSeconds(5));

        Assert.Contains(window.LogLines, line => line.EndsWith("depot-render: raylib: no font {x}", StringComparison.Ordinal));
        window.Close();
    });
}
