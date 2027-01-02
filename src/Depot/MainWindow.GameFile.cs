using Avalonia.Controls;
using Depot.Designer;
using Depot.Documents;

namespace Depot;

/// <summary>A game's <c>game.xml</c> in a tab, with its settings where a document has its canvas.</summary>
public sealed partial class MainWindow
{
    private readonly GameForm gameForm;
    // What's wrong with game.xml that the status bar says, so it's taken back once it's put right.
    private string? gameProblemShown;

    /// <summary>The game's settings, for tests to read and change.</summary>
    public GameForm GameForm => gameForm;

    private void AttachGameForm() => gameForm.Commit = CommitSetting;

    // What the game.xml shown says as it's written now, or null when something else is shown.
    private GameText? ShownGame => tab is { IsGameFile: true, File.Path: { } path }
        ? tab.Game is { } read && read.Text == editor.Text ? read : tab.Game = GameText.Read(editor.Text, Path.GetDirectoryName(path)!)
        : null;

    /// <summary>Shows the game's settings, in a tab.</summary>
    /// <returns>Whether it opened; when it didn't, the reason is in the status bar.</returns>
    public bool OpenGameSettings() => Game is not null && Open(Game.Path);

    // Makes a change to the text, or gives the reason it can't be made.
    private string? CommitSetting(string attribute, string? value)
    {
        if (ShownGame is not { CanChange: true } game)
            return null;
        try
        {
            tab.Game = game.Set(attribute, value);
        }
        catch (DocumentException exception)
        {
            return exception.Message;
        }

        isInScript = false;
        ReplaceText(editor.Document, tab.Game.Text);
        RedrawNow();
        return null;
    }

    // Shows the settings in place of the canvas, or the canvas in place of them.
    private void ShowGameForm()
    {
        var game = ShownGame;
        gameForm.IsVisible = game is not null;
        canvasScroll.IsVisible = this.Get<StackPanel>("ZoomGroup").IsVisible = game is null;
        outlineHint.IsVisible = game is not null;
        if (game is null)
        {
            gameProblemShown = null;
            return;
        }

        gameForm.Show(game, Path.GetDirectoryName(Document!.Path)!, string.Equals(Document.Path, Game?.Path, FilePaths.Comparison) ? gameEntries : []);
        var problem = (game.Stopping ?? game.Problems.FirstOrDefault())?.Message;
        if (problem == gameProblemShown)
            return;
        gameProblemShown = problem;
        ShowStatus(problem ?? "", isProblem: problem is not null);
    }

    // What's been typed in the settings counts as done once something's asked of it, such as to save it.
    private void FinishSettings()
    {
        if (ShownGame is not null)
            gameForm.Finish();
    }
}
