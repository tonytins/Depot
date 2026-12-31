using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using AvaloniaEdit;
using Depot.Documents;

namespace Depot.Tests;

/// <summary>Several documents open in one window.</summary>
public sealed class TabTests : IDisposable
{
    private const string One = "<UIScript version=\"1\"><Window width=\"200\" height=\"100\"/><Text name=\"one\" x=\"0\" y=\"0\" width=\"50\" height=\"20\"/></UIScript>";
    private const string Two = "<UIScript version=\"1\"><Shell width=\"300\" height=\"200\"/></UIScript>";

    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    private static TextEditor Editor(MainWindow window) => window.Get<TextEditor>("Editor");

    private static StackPanel Strip(MainWindow window) => window.Get<StackPanel>("TabStrip");

    private (MainWindow Window, string One, string Two) OpenBoth(bool shown = false)
    {
        MainWindow window = new(rendererPath: null);
        var (one, two) = (folder.File("one.uix", One), folder.File("two.uix", Two));
        if (shown)
            window.Show();
        Assert.True(window.Open(one));
        Assert.True(window.Open(two));
        return (window, one, two);
    }

    private static void Answer(MainWindow window, UnsavedChoice choice)
    {
        TestApp.RunUntil(() => window.OwnedWindows.Count == 1, TimeSpan.FromSeconds(5));
        Assert.IsType<UnsavedDialog>(window.OwnedWindows[0]).Close(choice);
        TestApp.RunUntil(() => window.OwnedWindows.Count == 0, TimeSpan.FromSeconds(5));
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public void EachTabKeepsItsTextItsUndoAndItsSelection() => TestApp.Run(() =>
    {
        var (window, one, _) = OpenBoth();
        Assert.True(window.Open(one));
        Assert.Equal(2, window.Tabs.Count);
        window.Select(1);
        Editor(window).Document.Insert(0, "<!-- 1 -->");

        window.GoToNext(1);
        Assert.Equal(Two, window.Text);
        Assert.Null(window.Selection);
        Assert.False(window.Get<Button>("UndoButton").IsEnabled);
        Assert.Equal("two.uix", window.Title);

        window.GoToNext(1);
        Assert.Equal("<!-- 1 -->" + One, window.Text);
        Assert.Equal(1, window.Selection);
        window.Undo();
        Assert.Equal(One, window.Text);
    });

    [Fact]
    public void ALoneDocumentHasNoTabAndAnUntouchedUntitledOneGivesWay() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.New(BlankDocument.Window);
        window.Open(folder.File("one.uix", One));
        Assert.Single(window.Tabs);
        Assert.False(window.Get<Border>("TabPane").IsVisible);

        window.New(BlankDocument.Window);
        Editor(window).Document.Insert(0, " ");
        window.Undo();
        window.Open(folder.File("two.uix", Two));
        Assert.Equal(3, window.Tabs.Count);
        Assert.Equal(3, Strip(window).Children.Count);
        Assert.True(window.Get<Border>("TabPane").IsVisible);
    });

    [Theory]
    [InlineData(UnsavedChoice.Cancel, 2, false)]
    [InlineData(UnsavedChoice.DontSave, 1, false)]
    [InlineData(UnsavedChoice.Save, 1, true)]
    public void ClosingATabAsksOnlyAboutItsOwnChanges(UnsavedChoice choice, int left, bool saved) => TestApp.Run(() =>
    {
        var (window, one, _) = OpenBoth(shown: true);
        window.GoToNext(1);
        Editor(window).Document.Insert(0, "<!-- 1 -->");
        window.GoToNext(1);

        // The one that's closed is shown, so it's plain what's asked about.
        var closing = window.CloseTabAsync(window.Tabs[0]);
        Assert.Equal(one, window.Document!.Path);
        Answer(window, choice);

        Assert.Equal(left, window.Tabs.Count);
        Assert.Equal(left == 1, closing.Result);
        Assert.Equal(saved, File.ReadAllText(one) != One);
        window.Close();
    });

    [Fact]
    public void ClosingTheWindowAsksOnceAboutEveryTab() => TestApp.Run(() =>
    {
        var (window, one, two) = OpenBoth(shown: true);
        Editor(window).Document.Insert(0, "<!-- 2 -->");
        window.GoToNext(1);
        Editor(window).Document.Insert(0, "<!-- 1 -->");
        window.GoToNext(1);
        Assert.Equal(["one.uix", "two.uix"], window.UnsavedNames);

        window.Close();
        Answer(window, UnsavedChoice.Save);

        Assert.False(window.IsVisible);
        Assert.Equal(("<!-- 1 -->" + One, "<!-- 2 -->" + Two), (File.ReadAllText(one), File.ReadAllText(two)));
    });

    [Fact]
    public void SaveAllSavesTheRestWhenOneCantBe() => TestApp.Run(() =>
    {
        var (window, one, two) = OpenBoth();
        Editor(window).Document.Insert(0, "<!-- 2 -->");
        window.GoToNext(1);
        Editor(window).Document.Insert(0, "<!-- 1 -->");
        File.Delete(one);
        Directory.CreateDirectory(one);

        Assert.False(window.SaveAll());
        Assert.Matches(Said.Pattern(TextKeys.DocumentUnsaved), window.Get<TextBlock>("Status").Text!);
        Assert.Equal("<!-- 2 -->" + Two, File.ReadAllText(two));
        Assert.Equal(["one.uix"], window.UnsavedNames);
    });

    [Fact]
    public void SaveAsWontReplaceWhatsOpenInAnotherTab() => TestApp.Run(() =>
    {
        var (window, one, two) = OpenBoth();
        Assert.False(window.SaveAs(one));
        Assert.Equal(One, File.ReadAllText(one));
        Assert.Equal(two, window.Document!.Path);
    });

    [Fact]
    public void ATabSaysWhatIsntSavedAndClosesFromItsButton() => TestApp.Run(() =>
    {
        var (window, _, two) = OpenBoth();
        string? NameOf(int at) => Avalonia.Automation.AutomationProperties.GetName(((StackPanel)((Border)Strip(window).Children[at]).Child!).Children[0]);
        Assert.Equal("two.uix", NameOf(1));
        Editor(window).Document.Insert(0, " ");
        Assert.Equal(Words.Get(TextKeys.TitleDocumentEdited, "two.uix"), NameOf(1));

        var close = (Button)((StackPanel)((Border)Strip(window).Children[0]).Child!).Children[1];
        close.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(two, Assert.Single(window.Tabs).File!.Path);
    });
}
