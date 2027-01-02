using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Depot.Documents;
using Depot.Interface;
using Path = System.IO.Path;

namespace Depot.Designer;

/// <summary>
/// What a game is, as a form over its <c>game.xml</c>, where a document has its canvas. It changes nothing itself: it asks
/// for a change, and shows what the text says after it.
/// </summary>
public sealed class GameForm : UserControl
{
    private const int IconSize = 64;

    private readonly Panel icon = new() { Width = IconSize, Height = IconSize };
    private readonly TextBlock title = new() { Classes = { "title" }, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock id = new() { Classes = { "secondary", "caption" }, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Dictionary<string, Field> fields = [];
    private (string? Path, DateTime Changed, string Letter)? iconShown;

    public GameForm()
    {
        StackPanel rows = new() { Spacing = 8 };
        void Add(string attribute, string label, bool isChosen, string? tip = null)
        {
            Field field = new(Words.Get(label), isChosen, tip is null ? null : Words.Get(tip), value => Commit?.Invoke(attribute, value));
            fields.Add(attribute, field);
            rows.Children.Add(field.Row);
        }

        Add("name", TextKeys.GameLabelName, isChosen: false);
        Add("id", TextKeys.GameLabelId, isChosen: false, TextKeys.GameIdTip);
        Add("icon", TextKeys.GameLabelIcon, isChosen: true);
        rows.Children.Add(new Border { Classes = { "edge" }, Height = 1, Margin = new(0, 3) });
        Add("start", TextKeys.GameLabelStart, isChosen: true);
        Add("appearance", TextKeys.GameLabelAppearance, isChosen: true);
        Add("mode", TextKeys.GameLabelMode, isChosen: true);

        Content = new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = new StackPanel
            {
                Width = 420,
                Margin = new(20, 26),
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 20,
                Children =
                {
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 16,
                        Margin = new(52, 0, 0, 0),
                        Children = { icon, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4, MaxWidth = 280, Children = { title, id } } },
                    },
                    rows,
                },
            },
        };
    }

    /// <summary>Changes an attribute, or removes it for <see langword="null"/>, and gives the reason when it's refused.</summary>
    public Func<string, string?, string?>? Commit { get; set; }

    /// <summary>The fields, by the attribute each is for.</summary>
    public IReadOnlyDictionary<string, Field> Fields => fields;

    /// <summary>Whether the icon is the game's own, rather than the first letter of its name.</summary>
    public bool HasIcon => icon.Children is [Image];

    /// <summary>
    /// Shows what the text says. When it can't be read, what it said last stays, and can't be changed here until it's put
    /// right.
    /// </summary>
    /// <param name="files">What's in the game's folder, for what it can name.</param>
    public void Show(GameText game, string folder, IReadOnlyList<GameEntry> files)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(files);
        IsEnabled = game.CanChange;
        if (!game.CanChange)
            return;

        string Inside(string path) => Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/');
        IEnumerable<(string?, string)> Named(IEnumerable<string> paths, string attribute) =>
            // One that isn't there is still what's written.
            paths.Union(game[attribute] is { } written ? [written] : []).Select(path => ((string?)path, path));
        (string?, string) none = (null, Words.Get(TextKeys.GameNone));

        (title.Text, id.Text) = (game.Name, game.Id);
        ShowIcon(game.FileOf("icon"), game.Name);
        fields["name"].Show(game.Name);
        fields["id"].Show(game.Id);
        // An icon is most likely beside game.xml, and the rest of the game's pictures are in folders.
        fields["icon"].Show(game["icon"], [none, .. Named(files
            .Where(each => each.Kind == GameFileKind.Picture && each.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .OrderBy(each => each.Folder.Length > 0).Select(each => Inside(each.Path)), "icon")]);
        fields["start"].Show(game["start"], [.. Named(files.Where(each => each.Kind == GameFileKind.Document).Select(each => Inside(each.Path)), "start")]);
        fields["appearance"].Show(game["appearance"], [none, .. Named(AppearancesIn(folder).Select(Inside), "appearance")]);
        fields["mode"].Show(game["mode"] == "light" ? "light" : "dark", [("dark", Words.Get(TextKeys.GameDark)), ("light", Words.Get(TextKeys.GameLight))]);
    }

    /// <summary>Asks for what's been typed and not taken yet.</summary>
    public void Finish()
    {
        foreach (var field in fields.Values)
            field.Finish();
    }

    private void ShowIcon(string? path, string name)
    {
        var letter = name.Length > 0 ? char.ToUpperInvariant(name[0]).ToString() : "";
        var now = (path, path is null ? default : File.GetLastWriteTimeUtc(path), letter);
        if (iconShown == now)
            return;
        iconShown = now;
        icon.Children.Clear();
        if (path is not null && Read(path) is { } picture)
        {
            Image image = new() { Source = picture, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.HighQuality);
            icon.Children.Add(image);
            return;
        }

        icon.Children.Add(new Border
        {
            Classes = { "letter" },
            CornerRadius = new(10),
            Child = new TextBlock { Text = letter, Classes = { "secondary" }, FontSize = 32, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
    }

    private static Bitmap? Read(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            // Twice the size it's shown, for a display that has two pixels for each.
            return Bitmap.DecodeToWidth(stream, IconSize * 2);
        }
        catch (Exception)
        {
            // Skia throws whatever it likes for a file that isn't the picture its name says. The letter stands in.
            return null;
        }
    }

    // Only what Hudini would read as one, since a game with another wouldn't start. They're kept at the top, or a folder down.
    private static List<string> AppearancesIn(string folder)
    {
        List<string> found = [];
        try
        {
            foreach (var path in Directory.EnumerateFiles(folder, "*.xml", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 1 }).Take(GameFiles.Most))
            {
                try
                {
                    HudiniAppearance.Load(path);
                    found.Add(path);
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

        found.Sort(StringComparer.OrdinalIgnoreCase);
        return found;
    }

    /// <summary>One thing the form asks: its name, what it is, and why the last change was refused.</summary>
    public sealed class Field
    {
        private readonly Func<string?, string?> commit;
        private readonly TextBlock problem = new() { Classes = { "problem", "caption" }, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        private string? value;
        private string?[] choices = [];
        private bool showing;

        internal Field(string label, bool isChosen, string? tip, Func<string?, string?> commit)
        {
            this.commit = commit;
            Editor = isChosen ? MakeChoices() : MakeTextBox();
            AutomationProperties.SetName(Editor, label);
            TextBlock name = new() { Text = label, Classes = { "secondary", "caption" }, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            StackPanel under = new() { Spacing = 3, Children = { problem } };
            if (tip is not null)
            {
                AutomationProperties.SetHelpText(Editor, tip);
                under.Children.Add(new TextBlock { Text = tip, Classes = { "secondary", "caption" }, TextWrapping = TextWrapping.Wrap, Margin = new(0, 4, 0, 0) });
            }

            Grid.SetColumn(Editor, 2);
            Grid.SetColumn(under, 2);
            Grid.SetRow(under, 1);
            Row = new Grid { ColumnDefinitions = new("96,12,*"), RowDefinitions = new("Auto,Auto"), Children = { name, Editor, under } };
        }

        /// <summary>The control that edits it: a text box, or a list.</summary>
        public Control Editor { get; }

        /// <summary>Why the last change was refused, or <see langword="null"/>.</summary>
        public string? Problem => problem.IsVisible ? problem.Text : null;

        internal Grid Row { get; }

        internal void Show(string written)
        {
            // What was refused stays, for whoever typed it to put right.
            if (Editor is TextBox box && (value != written || Problem is null) && !(box.IsFocused && box.Text != value))
            {
                box.Text = written;
                ShowProblem(null);
            }

            value = written;
        }

        internal void Show(string? written, IReadOnlyList<(string? Value, string Name)> offered)
        {
            var box = (ComboBox)Editor;
            string[] names = [.. offered.Select(each => each.Name)];
            showing = true;
            try
            {
                // Setting the same ones again would close the list if it's open.
                if (!choices.SequenceEqual(offered.Select(each => each.Value)) || box.ItemsSource is null)
                    (choices, box.ItemsSource) = ([.. offered.Select(each => each.Value)], names);
                value = written;
                box.SelectedIndex = Array.IndexOf(choices, written);
            }
            finally
            {
                showing = false;
            }

            ShowProblem(null);
        }

        internal void Finish()
        {
            if (Editor is not TextBox box || (box.Text ?? "") == value || value is null)
                return;
            ShowProblem(commit(string.IsNullOrWhiteSpace(box.Text) ? null : box.Text.Trim()));
            // It may have been taken as what it was already, such as with spaces around it.
            if (Problem is null)
                box.Text = value;
        }

        private void ShowProblem(string? reason) => (problem.Text, problem.IsVisible) = (reason, reason is not null);

        private TextBox MakeTextBox()
        {
            TextBox box = new() { Classes = { "field" }, VerticalContentAlignment = VerticalAlignment.Center };
            box.LostFocus += (_, _) => Finish();
            box.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter)
                    Finish();
                else if (e.Key == Key.Escape)
                {
                    box.Text = value;
                    ShowProblem(null);
                }
                else
                    return;
                e.Handled = true;
            };
            return box;
        }

        private ComboBox MakeChoices()
        {
            ComboBox box = new() { Classes = { "field" }, HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) =>
            {
                if (!showing && box.SelectedIndex >= 0 && choices[box.SelectedIndex] != value)
                    ShowProblem(commit(choices[box.SelectedIndex]));
            };
            return box;
        }
    }
}
