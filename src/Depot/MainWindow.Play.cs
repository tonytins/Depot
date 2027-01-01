using System.ComponentModel;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;
using Depot.Documents;
using Depot.Playing;
using Path = System.IO.Path;

namespace Depot;

/// <summary>Playing the game that's open, and what went wrong in its scripts.</summary>
public sealed partial class MainWindow
{
    // Exactly these, as the parts' pictures are: the shape says which it is, and the colour is only for character.
    private static readonly IBrush PlayGreen = new ImmutableSolidColorBrush(Color.FromRgb(0x4D, 0xB5, 0x6A));
    private static readonly IBrush StopRed = new ImmutableSolidColorBrush(Color.FromRgb(0xE8, 0x60, 0x4F));

    private readonly Button playButton;
    // The first thing that went wrong in each script since the game was last played, by the script's path.
    private readonly Dictionary<string, ScriptMistake> mistakes = new(FilePaths.Comparer);
    // The mistake the status bar has a button to.
    private (string Path, int Line)? mistakeShown;
    private GamePlayer? player;

    /// <summary>The depot-player that plays games, or <see langword="null"/> when there isn't one.</summary>
    public string? PlayerPath { get; init; } = PlayerLocation.Find();

    /// <summary>Whether the game is being played.</summary>
    public bool IsPlaying => player is not null;

    private void AttachPlayer()
    {
        playButton.Click += (_, _) =>
        {
            if (IsPlaying)
                StopPlaying();
            else
                Play();
        };
        ShowPlaying();
    }

    /// <summary>
    /// Saves everything that's changed, and plays the game in a window of its own. It isn't played if something couldn't be
    /// saved, since it wouldn't be what's on screen here.
    /// </summary>
    /// <returns>Whether it's being played; when it isn't, the reason is in the status bar.</returns>
    public bool Play()
    {
        if (Game is null || IsPlaying)
            return false;
        if (PlayerPath is null)
        {
            ShowStatus(Words.Get(TextKeys.StatusPlayerMissing, PlayerLocation.Variable), isProblem: true);
            return false;
        }

        if (!SaveAll())
            return false;
        ForgetMistakes();
        var (playing, name, lastSaid) = (GamePlayer.For(PlayerPath, Game.Folder), Game.Name, "");
        playing.Printed += line => log.Player.Info(line);
        playing.Reported += line =>
        {
            log.Player.Warn(line);
            Dispatcher.UIThread.Post(() =>
            {
                lastSaid = line;
                if (player == playing)
                    ShowReport(line);
            });
        };
        playing.Ended += status => Dispatcher.UIThread.Post(() =>
        {
            // Another may be playing by now.
            if (player != playing)
                return;
            player = null;
            ShowPlaying();
            if (status != 0)
                ShowStatus(Words.Get(TextKeys.StatusPlayerFailed, name, lastSaid.Length > 0 ? lastSaid : Words.Get(TextKeys.StatusPlayerQuit, status)), isProblem: true);
            else if (mistakes.Count == 0)
                ShowStatus(Words.Get(TextKeys.StatusPlayed, name), isProblem: false);
        });
        try
        {
            playing.Start();
        }
        catch (Win32Exception exception)
        {
            ShowStatus(Words.Get(TextKeys.StatusPlayerFailed, name, exception.Message), isProblem: true);
            return false;
        }

        player = playing;
        log.Player.Info(Words.Get(TextKeys.StatusPlaying, name));
        ShowPlaying();
        ShowStatus(Words.Get(TextKeys.StatusPlaying, name), isProblem: false);
        return true;
    }

    /// <summary>Ends the game being played, if one is. What it remembers is saved.</summary>
    public void StopPlaying() => player?.Stop();

    private void ShowPlaying()
    {
        Avalonia.Controls.Shapes.Path shape = IsPlaying
            ? new() { Data = Geometry.Parse("M1.5,1.5 H10.5 V10.5 H1.5 Z"), Fill = StopRed }
            : new() { Data = Geometry.Parse("M2,1 L11,6 L2,11 Z"), Fill = PlayGreen };
        (shape.Width, shape.Height, shape.VerticalAlignment) = (12, 12, VerticalAlignment.Center);
        var name = Words.Get(IsPlaying ? TextKeys.BarStop : TextKeys.BarPlay);
        playButton.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { shape, new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center } },
        };
        AutomationProperties.SetName(playButton, name);
        ToolTip.SetTip(playButton, Words.Get(IsPlaying ? TextKeys.BarStopTip : TextKeys.BarPlayTip));
        RefreshMenus();
    }

    // Says what went wrong, and marks the script it was in. A mistake is often made over and over, or leads to others, so
    // the first in a script is the one that's kept.
    private void ShowReport(string said)
    {
        if (ScriptMistake.Read(said) is not { } mistake || Game is null)
        {
            ShowStatus(said, isProblem: true);
            return;
        }

        var path = Path.GetFullPath(Path.Combine(Game.Folder, mistake.File));
        if (!mistakes.TryAdd(path, mistake))
            return;
        if (mistakes.Count == 1)
        {
            mistakeShown = (path, mistake.Line);
            ShowStatus(said, isProblem: true);
        }

        ShowFiles();
        ShowMistakeButton();
    }

    private void GoToPlayMistake()
    {
        if (mistakeShown is not { } mistake)
            return;
        // One that other scripts use has no document, and so no tab to show it in.
        if (gameEntries.FirstOrDefault(each => string.Equals(each.Path, mistake.Path, FilePaths.Comparison)) is { } script
            && !gameEntries.Any(each => each.Kind == GameFileKind.Document && IsScriptOf(script, each)))
            _ = OpenOutsideAsync(script);
        else if (Open(Path.ChangeExtension(mistake.Path, ".uix")))
            GoToScript(mistake.Line);
    }

    // Once a script's changed, where its mistake was and whether it's still there is anyone's guess.
    private void ForgetMistakeIn(string? path)
    {
        if (path is null || !mistakes.Remove(path))
            return;
        if (mistakeShown is { } shown && string.Equals(shown.Path, path, FilePaths.Comparison))
            mistakeShown = null;
        ShowFiles();
        ShowMistakeButton();
    }

    private void ForgetMistakes()
    {
        mistakes.Clear();
        mistakeShown = null;
        ShowFiles();
        ShowMistakeButton();
    }
}
