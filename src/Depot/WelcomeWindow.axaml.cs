using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Depot.Documents;
using Depot.Parts;

namespace Depot;

/// <summary>What someone chose to work on in the welcome window.</summary>
/// <param name="Document">The document, opened, or <see langword="null"/> for a game.</param>
/// <param name="Appearance">The appearance it was last read with, or <see langword="null"/> for none, or for a document that isn't on the list.</param>
/// <param name="Game">The game, or <see langword="null"/> for a document by itself.</param>
public sealed record WelcomeChoice(DocumentFile? Document, string? Appearance, GameFile? Game = null);

/// <summary>
/// The window Depot starts with when it isn't given a document: the ones opened lately at the left, and what a new one
/// can be at the right, a game first.
/// </summary>
public sealed partial class WelcomeWindow : Window
{
    /// <summary>The kinds a document can be, with what each starts from.</summary>
    public static IReadOnlyList<(string Kind, string Text)> NewKinds { get; } =
    [
        ("Window", BlankDocument.Window),
        ("Panel", BlankDocument.Panel),
        ("Drawer", BlankDocument.Drawer),
        ("Shell", BlankDocument.Shell),
    ];

    private readonly RecentDocuments recent;
    private readonly ObservableCollection<Row> rows = [];
    private readonly ListBox list;
    private readonly TextBlock noneYet;
    private readonly TextBlock status;
    private readonly Button openButton;
    private readonly Button removeButton;

    public WelcomeWindow() : this(RecentDocuments.ForThisUser()) { }

    public WelcomeWindow(RecentDocuments recent)
    {
        ArgumentNullException.ThrowIfNull(recent);
        this.recent = recent;
        AvaloniaXamlLoader.Load(this);
        list = this.Get<ListBox>("Recent");
        noneYet = this.Get<TextBlock>("NoneYet");
        status = this.Get<TextBlock>("Status");
        openButton = this.Get<Button>("OpenButton");
        removeButton = this.Get<Button>("RemoveButton");
        Title = $"{Words.Get(TextKeys.AppName)} {typeof(WelcomeWindow).Assembly.GetName().Version?.ToString(3)}";
        this.Get<WindowTitleBar>("TitleBar").Attach(this, TitleBars.Merges());

        var kinds = this.Get<StackPanel>("Kinds");
        // A game first, and larger, since the rest are parts of one.
        kinds.Children.Add(Tile(PartPicture.Game, Words.Get(TextKeys.WelcomeGameName), Words.Get(TextKeys.WelcomeGame), 92, () => _ = MakeGameAsync()));
        foreach (var (kind, text) in NewKinds)
            kinds.Children.Add(Tile(kind, kind, Words.Get(NoteKey(kind)), 68, () => Start(text)));

        list.ItemTemplate = new FuncDataTemplate<Row>((row, _) => row?.View());
        list.ItemsSource = rows;
        list.SelectionChanged += (_, _) => ShowButtons();
        list.DoubleTapped += (_, e) =>
        {
            // Not the empty part of the list, which would open whatever was selected.
            if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null)
                OpenSelected();
        };
        // The list itself takes Enter, so it's asked first.
        list.AddHandler(KeyDownEvent, OnListKeyDown, RoutingStrategies.Tunnel);
        openButton.Click += (_, _) => OpenSelected();
        removeButton.Click += (_, _) => RemoveSelected();
        this.Get<Button>("OtherButton").Click += (_, _) => _ = OpenOtherAsync();
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.O, KeyModifiers.Control), Command = Menus.AppMenu.Command(() => _ = OpenOtherAsync()) });
        KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.N, KeyModifiers.Control), Command = Menus.AppMenu.Command(() => Start(BlankDocument.Window)) });
        AskWhatToOpen = () => OpenDialog.AskAsync(this);
        AskForGame = () => new NewGameDialog(NewGameDialog.FolderToOffer(recent)).ShowDialog<GameFile?>(this);

        foreach (var each in recent.Read())
            rows.Add(new Row(each));
        ShowList(0);
        Opened += (_, _) =>
        {
            FocusList();
            FindMissing();
        };
    }

    /// <summary>Someone chose a document, which is open and ready to work on.</summary>
    public event Action<WelcomeChoice>? Chosen;

    /// <summary>Asks for a document that isn't on the list, giving its file, or <see langword="null"/>; tests answer it themselves.</summary>
    public Func<Task<string?>> AskWhatToOpen { get; set; }

    /// <summary>Asks what a new game is and makes it, giving it, or <see langword="null"/>; tests answer it themselves.</summary>
    public Func<Task<GameFile?>> AskForGame { get; set; }

    // Looks for each document's file away from the window's thread, since one can be on a drive that's slow to answer.
    private void FindMissing()
    {
        var looked = rows.ToArray();
        Task.Run(() =>
        {
            foreach (var row in looked)
            {
                if (File.Exists(row.Document.Path))
                    continue;
                Dispatcher.UIThread.Post(() =>
                {
                    row.SetMissing();
                    ShowButtons();
                });
            }
        });
    }

    private Row? Selected => list.SelectedItem as Row;

    private void OpenSelected()
    {
        if (Selected is { IsMissing: false } row)
            Open(row.Document.Path, row.Document.Appearance);
    }

    private async Task OpenOtherAsync()
    {
        if (await AskWhatToOpen() is { } path)
            Open(path, rows.FirstOrDefault(row => row.Document.Path == path)?.Document.Appearance);
    }

    // One that won't open is said here, where another can be chosen.
    private void Open(string path, string? appearance)
    {
        try
        {
            Chosen?.Invoke(GameFile.IsGame(path) ? GameAt(path) : new WelcomeChoice(DocumentFile.Open(path), appearance));
        }
        catch (DocumentException exception)
        {
            status.Text = exception.Message;
        }
    }

    // A game, or the text of one that can't be read, which can be put right once it's open.
    private static WelcomeChoice GameAt(string path)
    {
        try
        {
            return new WelcomeChoice(null, null, GameFile.Open(path));
        }
        catch (DocumentException) when (File.Exists(Path.Combine(path, GameFile.FileName)) || File.Exists(path))
        {
            return new WelcomeChoice(DocumentFile.Open(Directory.Exists(path) ? Path.Combine(path, GameFile.FileName) : path), null);
        }
    }

    private async Task MakeGameAsync()
    {
        if (await AskForGame() is { } made)
            Chosen?.Invoke(new WelcomeChoice(null, null, made));
    }

    private void Start(string text) => Chosen?.Invoke(new WelcomeChoice(DocumentFile.Untitled(text), null));

    private void RemoveSelected()
    {
        if (Selected is not { } row)
            return;
        if (recent.Remove(row.Document.Path) is { } problem)
        {
            status.Text = Words.Get(TextKeys.WelcomeRemoveFailed, problem);
            return;
        }

        status.Text = null;
        var at = rows.IndexOf(row);
        rows.Remove(row);
        ShowList(Math.Min(at, rows.Count - 1));
        FocusList();
    }

    private void ShowList(int selected)
    {
        noneYet.IsVisible = rows.Count == 0;
        list.IsVisible = rows.Count > 0;
        list.SelectedIndex = rows.Count > 0 ? selected : -1;
        ShowButtons();
    }

    private void ShowButtons()
    {
        openButton.IsEnabled = Selected is { IsMissing: false };
        removeButton.IsEnabled = Selected is not null;
    }

    private void FocusList() => Dispatcher.UIThread.Post(() =>
    {
        if (list.SelectedIndex >= 0 && list.ContainerFromIndex(list.SelectedIndex) is { } row)
            row.Focus();
        else
            this.Get<StackPanel>("Kinds").Children[0].Focus();
    }, DispatcherPriority.Loaded);

    private void OnListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            OpenSelected();
        else if (e.Key is Key.Delete or Key.Back)
            RemoveSelected();
        else
            return;
        e.Handled = true;
    }

    private static Button Tile(string picture, string title, string says, double height, Action chosen)
    {
        TextBlock note = new() { Text = says, Classes = { "secondary", "caption" }, TextWrapping = TextWrapping.Wrap };
        PartPicture drawn = new() { Kind = picture, Width = 40, Height = 40, Margin = new(16, 0, 14, 0) };
        StackPanel said = new()
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new(0, 0, 12, 0),
            Children = { new TextBlock { Text = title, FontWeight = FontWeight.SemiBold }, note },
        };
        Grid.SetColumn(said, 1);
        Button tile = new()
        {
            Classes = { "tile" },
            Height = height,
            Content = new Panel
            {
                Children =
                {
                    new Border { CornerRadius = new CornerRadius(7), ClipToBounds = true, Child = new Grain() },
                    new Grid { ColumnDefinitions = new("Auto,*"), Children = { drawn, said } },
                },
            },
        };
        AutomationProperties.SetName(tile, $"{title}, {says}");
        tile.Click += (_, _) => chosen();
        return tile;
    }

    private static string NoteKey(string kind) => kind switch
    {
        "Window" => TextKeys.WelcomeWindow,
        "Panel" => TextKeys.WelcomePanel,
        "Drawer" => TextKeys.WelcomeDrawer,
        "Shell" => TextKeys.WelcomeShell,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "There's no such kind."),
    };

    /// <summary>When a document was last opened: today, yesterday, or the day, as this computer writes it.</summary>
    public static string When(DateTimeOffset opened, DateTimeOffset now)
    {
        var (day, today) = (opened.LocalDateTime.Date, now.LocalDateTime.Date);
        if (day == today)
            return Words.Get(TextKeys.WelcomeToday);
        if (day == today.AddDays(-1))
            return Words.Get(TextKeys.WelcomeYesterday);
        return day.ToString(day.Year == today.Year ? "M" : "d", CultureInfo.CurrentCulture);
    }

    /// <summary>A folder as it's usually written, with <c>~</c> for someone's own.</summary>
    public static string FolderOf(string path, string home)
    {
        ArgumentNullException.ThrowIfNull(home);
        var folder = Path.GetDirectoryName(path) ?? "";
        return home.Length > 0 && (folder == home || folder.StartsWith(home + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            ? "~" + folder[home.Length..]
            : folder;
    }

    /// <summary>A recent document's row: its picture, its name and folder, and when it was opened or that it's gone.</summary>
    private sealed class Row(RecentDocument document)
    {
        private readonly TextBlock when = new()
        {
            Text = When(document.Opened, DateTimeOffset.Now),
            Classes = { "secondary", "caption", "note" },
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new(10, 0, 0, 0),
        };

        private readonly PartPicture picture = new() { Kind = document.Kind ?? "", Width = 28, Height = 28, Margin = new(0, 0, 11, 0) };

        public RecentDocument Document { get; } = document;

        private string Name => Document.Name ?? Path.GetFileName(Document.Path);

        public bool IsMissing { get; private set; }

        public void SetMissing()
        {
            IsMissing = true;
            when.Text = Words.Get(TextKeys.WelcomeMissing);
            picture.Opacity = 0.4;
        }

        public Control View()
        {
            // A row that's scrolled away and back is made again from the same parts.
            (when.Parent as Panel)?.Children.Clear();
            StackPanel said = new()
            {
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new TextBlock { Text = Name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock
                    {
                        Text = FolderOf(Document.Path, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
                        Classes = { "secondary", "caption", "note" },
                        TextTrimming = TextTrimming.PathSegmentEllipsis,
                    },
                },
            };
            Grid.SetColumn(said, 1);
            Grid.SetColumn(when, 2);
            Grid view = new() { Height = 46, ColumnDefinitions = new("Auto,*,Auto"), Children = { picture, said, when } };
            ToolTip.SetTip(view, Document.Path);
            return view;
        }

        /// <summary>What a screen reader says for it.</summary>
        public override string ToString() => $"{Name}, {when.Text}";
    }
}
