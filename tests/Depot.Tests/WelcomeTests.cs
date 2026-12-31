using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Depot.Documents;

namespace Depot.Tests;

/// <summary>The welcome window, and the list of recent documents it shows.</summary>
public sealed class WelcomeTests : IDisposable
{
    private const string Shell = "<UIScript version=\"1\"><Shell width=\"300\" height=\"200\"/></UIScript>";

    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    private string ListFile => Path.Combine(folder.Path, "data", "recent.json");

    private RecentDocuments Recent => new(ListFile);

    private RecentDocument Document(string name) => new(Path.Combine(folder.Path, name), DateTimeOffset.Now);

    private string[] Names => [.. Recent.Read().Select(each => Path.GetFileName(each.Path))];

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [Fact]
    public void TheListIsNewestFirstOnceEachAndNoLongerThanItsMost()
    {
        Assert.Empty(Recent.Read());
        for (var each = 0; each <= RecentDocuments.Most; each++)
            Assert.Null(Recent.Add(Document($"{each}.uix")));
        Assert.Null(Recent.Add(Document("5.uix")));

        Assert.Equal(RecentDocuments.Most, Names.Length);
        Assert.Equal(["5.uix", $"{RecentDocuments.Most}.uix"], Names[..2]);
        Assert.Single(Names, "5.uix");
        Assert.DoesNotContain("0.uix", Names);

        Assert.Null(Recent.Remove(Document("5.uix").Path));
        Assert.DoesNotContain("5.uix", Names);
        Assert.Equal([ListFile], Directory.GetFiles(Path.GetDirectoryName(ListFile)!));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("[null, {}, {\"path\": \"relative.uix\"}]")]
    public void AListThatCantBeReadStartsANewOne(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ListFile)!);
        File.WriteAllText(ListFile, text);

        Assert.Empty(Recent.Read());
        Assert.Null(Recent.Add(Document("a.uix")));
        Assert.Equal(["a.uix"], Names);
    }

    [Fact]
    public void AListThatCantBeWrittenSaysWhyAndTheDocumentStillOpens() => TestApp.Run(() =>
    {
        // A file where the folder would be.
        RecentDocuments blocked = new(Path.Combine(folder.File("data", ""), "recent.json"));
        Assert.NotNull(blocked.Add(Document("a.uix")));

        MainWindow window = new(rendererPath: null) { Recent = blocked };
        Assert.True(window.Open(folder.File("a.uix", Shell)));
        Assert.Contains(window.LogLines, line => Said.Pattern(TextKeys.LogRecentFailed).IsMatch(line));
    });

    [Fact]
    public void WhatsOpenedAndSavedIsListedWithWhatReadsIt() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null) { Recent = Recent };
        window.New(BlankDocument.Window);
        Assert.Empty(Names);
        window.Open(Path.Combine(folder.Path, "missing.uix"));
        Assert.Empty(Names);

        Assert.True(window.SaveAs(Path.Combine(folder.Path, "started.uix")));
        window.Open(folder.File("menu.uix", Shell));
        Assert.Equal(["menu.uix", "started.uix"], Names);
        Assert.Equal(["Shell", "Window"], Recent.Read().Select(each => each.Kind));
        Assert.Null(Recent.Read()[0].Appearance);

        // Changing how it's read changes what it's listed with.
        var look = folder.File("look.xml", "<Appearance version=\"1\"/>");
        Assert.True(window.UseAppearance(look));
        Assert.Equal(look, Recent.Read()[0].Appearance);
    });

    [Fact]
    public void ChoosingARecentDocumentOpensItWithItsAppearance() => TestApp.Run(() =>
    {
        var path = folder.File("menu.uix", Shell);
        Recent.Add(new RecentDocument(path, DateTimeOffset.Now, "Shell", "/look.xml"));
        WelcomeWindow welcome = new(Recent);
        List<WelcomeChoice> chosen = [];
        welcome.Chosen += chosen.Add;

        Click(welcome.Get<Button>("OpenButton"));

        var choice = Assert.Single(chosen);
        Assert.Equal((path, Shell, "/look.xml"), (choice.Document!.Path, choice.Document.Text, choice.Appearance));
    });

    [Fact]
    public void ADocumentThatsGoneIsSaidAndCanBeTakenOffTheList() => TestApp.Run(() =>
    {
        Recent.Add(Document("here.uix"));
        folder.File("here.uix", Shell);
        Recent.Add(Document("gone.uix"));
        WelcomeWindow welcome = new(Recent);
        welcome.Chosen += _ => Assert.Fail("There's nothing to open.");
        var open = welcome.Get<Button>("OpenButton");
        var list = welcome.Get<ListBox>("Recent");

        // Before it's been looked for, opening it says why it can't be.
        Click(open);
        Assert.Matches(Said.Pattern(TextKeys.DocumentMissing), welcome.Get<TextBlock>("Status").Text);

        welcome.Show();
        TestApp.RunUntil(() => !open.IsEnabled, TimeSpan.FromSeconds(5));
        Assert.Contains(Words.Get(TextKeys.WelcomeMissing), $"{list.SelectedItem}");

        Click(welcome.Get<Button>("RemoveButton"));
        Assert.Equal(["here.uix"], Names);
        Assert.True(open.IsEnabled);

        Click(welcome.Get<Button>("RemoveButton"));
        Assert.False(open.IsEnabled);
        Assert.True(welcome.Get<TextBlock>("NoneYet").IsVisible);
        Assert.True(File.Exists(Path.Combine(folder.Path, "here.uix")));
        welcome.Close();
    });

    [Fact]
    public void TheKeyboardOpensAndRemoves() => TestApp.Run(() =>
    {
        foreach (var name in new[] { "c.uix", "b.uix", "a.uix" })
        {
            folder.File(name, Shell);
            Recent.Add(Document(name));
        }

        WelcomeWindow welcome = new(Recent);
        List<string?> chosen = [];
        welcome.Chosen += choice => chosen.Add(choice.Document!.Name);
        welcome.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        welcome.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        welcome.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Assert.Equal(["b.uix"], chosen);

        welcome.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Equal(["a.uix", "c.uix"], Names);
        welcome.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Assert.Equal(["b.uix", "c.uix"], chosen);
        welcome.Close();
    });

    [Fact]
    public void EachKindStartsADocumentOfThatKind() => TestApp.Run(() =>
    {
        WelcomeWindow welcome = new(Recent);
        List<DocumentFile> started = [];
        welcome.Chosen += choice => started.Add(choice.Document!);

        foreach (var tile in welcome.Get<StackPanel>("Kinds").Children.OfType<Button>().Skip(1))
            Click(tile);

        Assert.Equal(WelcomeWindow.NewKinds.Select(each => each.Text), started.Select(each => each.Text));
        Assert.All(started, each => Assert.Null(each.Path));
        Assert.All(WelcomeWindow.NewKinds, each => Assert.Contains($"<{each.Kind} ", each.Text));
    });

    [Fact]
    public void ATilesNoteReadsOnItsHover() => TestApp.Run(() =>
    {
        WelcomeWindow welcome = new(Recent);
        welcome.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var tile = welcome.Get<StackPanel>("Kinds").Children[1];
        var note = tile.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Classes.Contains("secondary"));
        Assert.True(Application.Current!.TryGetResource("text", welcome.ActualThemeVariant, out var text));
        Assert.NotEqual(text, note.Foreground);

        welcome.MouseMove(tile.TranslatePoint(new Point(30, 30), welcome)!.Value);

        Assert.Equal(text, note.Foreground);
        welcome.Close();
    });

    [Fact]
    public void ADayAndAFolderAreWrittenShort()
    {
        var now = new DateTimeOffset(new DateTime(2026, 3, 1, 0, 30, 0, DateTimeKind.Local));
        Assert.Equal(Words.Get(TextKeys.WelcomeToday), WelcomeWindow.When(now.AddMinutes(-20), now));
        Assert.Equal(Words.Get(TextKeys.WelcomeYesterday), WelcomeWindow.When(now.AddHours(-1), now));
        Assert.Contains("2025", WelcomeWindow.When(now.AddDays(-200), now));

        var home = Path.Combine(folder.Path, "me");
        Assert.Equal(Path.Combine("~", "games"), WelcomeWindow.FolderOf(Path.Combine(home, "games", "a.uix"), home));
        Assert.Equal("~", WelcomeWindow.FolderOf(Path.Combine(home, "a.uix"), home));
        Assert.Equal(home + "2", WelcomeWindow.FolderOf(Path.Combine(home + "2", "a.uix"), home));
    }
}
