using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Depot.Documents;

namespace Depot;

/// <summary>Asks what a new game is called, where it goes, what's in it, and how big its first screen is, and makes it.</summary>
public sealed class NewGameDialog : Window
{
    private readonly TextBlock makes = new() { Classes = { "secondary", "caption" }, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock problem = new() { Classes = { "problem", "caption" }, TextWrapping = TextWrapping.Wrap, IsVisible = false };

    /// <param name="parent">The folder to offer, which the game's own folder goes in.</param>
    public NewGameDialog(string parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        Title = Words.Get(TextKeys.NewGameTitle);
        Width = 440;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        // The starter's own name does for a first game, and typing replaces it.
        var name = Words.Get(TextKeys.NewGameName);
        var offered = Path.Exists(Path.Combine(parent, GameFile.IdFrom(name))) ? "" : name;
        NameBox = new TextBox { Text = offered, Classes = { "field" }, VerticalContentAlignment = VerticalAlignment.Center };
        FolderBox = new TextBox { Classes = { "field" }, Text = parent, VerticalContentAlignment = VerticalAlignment.Center };
        StartBox = new ComboBox
        {
            // In GameStart's order.
            ItemsSource = new[] { Words.Get(TextKeys.NewGameStarter), Words.Get(TextKeys.NewGameEmpty) },
            SelectedIndex = 0,
            Classes = { "field" },
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        SizeBox = new ComboBox
        {
            ItemsSource = NewGame.Sizes.Select(size => $"{size.Width} × {size.Height}").ToArray(),
            SelectedIndex = 0,
            Classes = { "field" },
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        NameBox.TextChanged += (_, _) => ShowWhatItMakes();
        FolderBox.TextChanged += (_, _) => ShowWhatItMakes();
        StartBox.SelectionChanged += (_, _) =>
        {
            // The starter's name is only for the starter, and what was typed stays.
            if (Start == GameStart.EmptyScreen && NameBox.Text == offered)
                NameBox.Text = "";
            else if (Start == GameStart.LemonadeStand && string.IsNullOrEmpty(NameBox.Text))
                NameBox.Text = offered;
            ShowWhatItMakes();
        };

        Button choose = new() { Content = Words.Get(TextKeys.NewGameChoose), Classes = { "raised" }, Margin = new(8, 0, 0, 0) };
        choose.Click += (_, _) => _ = ChooseFolderAsync();
        Grid.SetColumn(choose, 1);
        Button create = new() { Content = Words.Get(TextKeys.NewGameCreate), Classes = { "accent" }, IsDefault = true };
        Button cancel = new() { Content = Words.Get(TextKeys.GameSettingsCancel), Classes = { "raised" }, IsCancel = true };
        create.Click += (_, _) => Create();
        cancel.Click += (_, _) => Close(null);
        Content = new StackPanel
        {
            Margin = new(20),
            Spacing = 8,
            Children =
            {
                Row(TextKeys.GameLabelName, NameBox, NameBox),
                Row(TextKeys.NewGameIn, FolderBox, new Grid { ColumnDefinitions = new("*,Auto"), Children = { FolderBox, choose } }),
                Row(TextKeys.NewGameFrom, StartBox, StartBox),
                Row(TextKeys.NewGameSize, SizeBox, SizeBox),
                makes,
                problem,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Margin = new(0, 8, 0, 0),
                    Children = { cancel, create },
                },
            },
        };
        ShowWhatItMakes();
        Opened += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    /// <summary>The game's name.</summary>
    public TextBox NameBox { get; }

    /// <summary>The folder its own folder goes in.</summary>
    public TextBox FolderBox { get; }

    /// <summary>What's in it to start from.</summary>
    public ComboBox StartBox { get; }

    /// <summary>How big its first screen is.</summary>
    public ComboBox SizeBox { get; }

    /// <summary>The game that was made, or <see langword="null"/> until one is.</summary>
    public GameFile? Made { get; private set; }

    /// <summary>Why the last try was refused, or <see langword="null"/>.</summary>
    public string? Problem => problem.IsVisible ? problem.Text : null;

    /// <summary>
    /// The folder to offer for a new game: the one the last game opened is in, or someone's documents.
    /// </summary>
    public static string FolderToOffer(RecentDocuments? recent)
    {
        var last = recent?.Read()
            .Where(each => GameFile.IsGame(each.Path))
            .Select(each => Path.GetDirectoryName(Path.GetDirectoryName(each.Path)))
            .FirstOrDefault(Directory.Exists);
        return last ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify);
    }

    /// <summary>Makes the game and closes, or says why it can't.</summary>
    public void Create()
    {
        var (width, height) = NewGame.Sizes[SizeBox.SelectedIndex];
        try
        {
            Made = NewGame.Make(NameBox.Text ?? "", ParentFolder, width, height, Start);
            Close(Made);
        }
        catch (DocumentException exception)
        {
            problem.Text = exception.Message;
            problem.IsVisible = true;
        }
    }

    private GameStart Start => (GameStart)StartBox.SelectedIndex;

    // As it's typed, with ~ for someone's own folder, which is how Depot shows it elsewhere.
    private string ParentFolder
    {
        get
        {
            var typed = FolderBox.Text?.Trim() ?? "";
            return typed == "~" || typed.StartsWith("~/", StringComparison.Ordinal)
                ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + typed[1..]
                : typed;
        }
    }

    private void ShowWhatItMakes()
    {
        problem.IsVisible = false;
        var id = GameFile.IdFrom(NameBox.Text ?? "");
        var isEmpty = Start == GameStart.EmptyScreen;
        makes.Text = id.Length == 0 ? Words.Get(isEmpty ? TextKeys.NewGameMakesOneEmpty : TextKeys.NewGameMakesOne)
            : Words.Get(isEmpty ? TextKeys.NewGameMakesEmpty : TextKeys.NewGameMakes, id);
    }

    private async Task ChooseFolderAsync()
    {
        var chosen = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = Words.Get(TextKeys.NewGameChooseFolder),
            SuggestedStartLocation = Directory.Exists(ParentFolder) ? await StorageProvider.TryGetFolderFromPathAsync(ParentFolder) : null,
        });
        if (chosen is [var folder] && folder.TryGetLocalPath() is { } path)
            FolderBox.Text = path;
    }

    private static Grid Row(string key, Control editor, Control holder)
    {
        AutomationProperties.SetName(editor, Words.Get(key));
        Grid.SetColumn(holder, 1);
        return new Grid
        {
            ColumnDefinitions = new("70,*"),
            Children = { new TextBlock { Text = Words.Get(key), Classes = { "caption" }, VerticalAlignment = VerticalAlignment.Center }, holder },
        };
    }
}
