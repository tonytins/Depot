using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Depot.Documents;
using Depot.Interface;

namespace Depot;

/// <summary>What a game's <c>game.xml</c> says, to change: its name, where it starts, and what it's drawn with.</summary>
public sealed class GameDialog : Window
{
    private readonly GameFile game;
    private readonly TextBlock problem = new() { Classes = { "problem", "caption" }, TextWrapping = TextWrapping.Wrap, IsVisible = false };

    /// <param name="game">The game as it is.</param>
    /// <param name="entries">What's in its folder, for what it can start with.</param>
    public GameDialog(GameFile game, IReadOnlyList<GameEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(entries);
        this.game = game;
        Title = Words.Get(TextKeys.GameSettingsTitle);
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        NameBox = new TextBox { Classes = { "field" }, Text = game.Name, VerticalContentAlignment = VerticalAlignment.Center };
        StartBox = Choices(
            [.. entries.Where(each => each.Kind == GameFileKind.Document).Select(each => Inside(each.Path)).Union([Inside(game.Start)])],
            Inside(game.Start));
        AppearanceBox = Choices(
            [Words.Get(TextKeys.GameNoAppearance), .. AppearancesIn(game)],
            game.Appearance is { } appearance ? Inside(appearance) : Words.Get(TextKeys.GameNoAppearance));
        ModeBox = Choices([Words.Get(TextKeys.GameDark), Words.Get(TextKeys.GameLight)], Words.Get(game.IsLight ? TextKeys.GameLight : TextKeys.GameDark));

        Button save = new() { Content = Words.Get(TextKeys.GameSettingsSave), Classes = { "accent" }, IsDefault = true };
        Button cancel = new() { Content = Words.Get(TextKeys.GameSettingsCancel), Classes = { "raised" }, IsCancel = true };
        save.Click += (_, _) => Save();
        cancel.Click += (_, _) => Close(null);
        Content = new StackPanel
        {
            Margin = new(20),
            Spacing = 8,
            Children =
            {
                Row(TextKeys.GameLabelName, NameBox),
                Row(TextKeys.GameLabelStart, StartBox),
                Row(TextKeys.GameLabelAppearance, AppearanceBox),
                Row(TextKeys.GameLabelMode, ModeBox),
                problem,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Margin = new(0, 8, 0, 0),
                    Children = { cancel, save },
                },
            },
        };
        Opened += (_, _) => NameBox.Focus();
    }

    /// <summary>The game's name.</summary>
    public TextBox NameBox { get; }

    /// <summary>The document it starts with.</summary>
    public ComboBox StartBox { get; }

    /// <summary>The appearance its documents share.</summary>
    public ComboBox AppearanceBox { get; }

    /// <summary>Dark or light.</summary>
    public ComboBox ModeBox { get; }

    /// <summary>Why the last save was refused, or <see langword="null"/>.</summary>
    public string? Problem => problem.IsVisible ? problem.Text : null;

    /// <summary>Writes the settings and closes, or says why it can't.</summary>
    public void Save()
    {
        var name = NameBox.Text?.Trim() ?? "";
        try
        {
            if (name.Length == 0)
                throw new DocumentException(Words.Get(TextKeys.GameNeedsName));
            Close(game.Change(name, (string)StartBox.SelectedItem!, AppearanceBox.SelectedIndex == 0 ? null : (string)AppearanceBox.SelectedItem!, ModeBox.SelectedIndex == 1));
        }
        catch (DocumentException exception)
        {
            problem.Text = exception.Message;
            problem.IsVisible = true;
        }
    }

    private string Inside(string path) => Path.GetRelativePath(game.Folder, path).Replace(Path.DirectorySeparatorChar, '/');

    // Only what Hudini would read as one, since a game with another wouldn't start. They're kept at the top, or a folder down.
    private List<string> AppearancesIn(GameFile game)
    {
        List<string> found = [];
        try
        {
            foreach (var path in Directory.EnumerateFiles(game.Folder, "*.xml", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 1 }).Take(GameFiles.Most))
            {
                try
                {
                    HudiniAppearance.Load(path);
                    found.Add(Inside(path));
                }
                catch (Exception exception) when (exception is UIScriptException or IOException or UnauthorizedAccessException)
                {
                    // It's something else, such as game.xml.
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The one in use is still offered.
        }

        // One that's broken is kept unless someone picks another.
        if (game.Appearance is { } used && !found.Contains(Inside(used)))
            found.Add(Inside(used));
        found.Sort(StringComparer.OrdinalIgnoreCase);
        return found;
    }

    private static ComboBox Choices(IReadOnlyList<string> choices, string chosen) =>
        new() { ItemsSource = choices, SelectedItem = chosen, Classes = { "field" }, HorizontalAlignment = HorizontalAlignment.Stretch };

    private static Grid Row(string key, Control editor)
    {
        AutomationProperties.SetName(editor, Words.Get(key));
        Grid.SetColumn(editor, 1);
        return new Grid
        {
            ColumnDefinitions = new("100,*"),
            Children = { new TextBlock { Text = Words.Get(key), Classes = { "caption" }, VerticalAlignment = VerticalAlignment.Center }, editor },
        };
    }
}
