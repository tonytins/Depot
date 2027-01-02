using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using AvaloniaEdit;
using Depot.Documents;
using Depot.Menus;
using Depot.Parts;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>A game's <c>game.xml</c> open in a tab, with its settings over its text.</summary>
public sealed class GameSettingsTests : IDisposable
{
    private const string Written = "<Game version=\"1\" name=\"Zack\" start=\"closet.uix\" appearance=\"look.xml\" mode=\"light\"/>";
    // One pixel.
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    private readonly TemporaryFolder folder = new();

    public GameSettingsTests()
    {
        folder.File(GameFile.FileName, Written);
        folder.File("look.xml", "<Appearance version=\"1\"/>");
        folder.File("closet.uix", "<UIScript version=\"1\"><Shell width=\"300\" height=\"200\"/></UIScript>");
        folder.File("closet.lua", "x = 1\n");
        folder.File("credits.uix", "<UIScript version=\"1\"><Shell width=\"200\" height=\"100\"/></UIScript>");
        Directory.CreateDirectory(At("art"));
        foreach (var name in new[] { "art/hat.png", "icon.png" })
            File.WriteAllBytes(At(name), Convert.FromBase64String(Png));
    }

    public void Dispose() => folder.Dispose();

    private string At(string name) => Path.Combine(folder.Path, name);

    private MainWindow OpenSettings(bool shown = false)
    {
        MainWindow window = new(new FakeRenderer().RenderAsync);
        if (shown)
            window.Show();
        Assert.True(window.OpenGameAsync(folder.Path).Result);
        Assert.True(window.OpenGameSettings());
        return window;
    }

    private static void Type(MainWindow window, string attribute, string text)
    {
        ((TextBox)window.GameForm.Fields[attribute].Editor).Text = text;
        window.GameForm.Finish();
    }

    private static string? TextOf(MainWindow window, string attribute) => ((TextBox)window.GameForm.Fields[attribute].Editor).Text;

    private static ComboBox Choices(MainWindow window, string attribute) => (ComboBox)window.GameForm.Fields[attribute].Editor;

    private static string? Status(MainWindow window) => window.Get<TextBlock>("Status").Text;

    [Fact]
    public void SettingsAreATabWithAFormWhereTheCanvasIs() => TestApp.Run(() =>
    {
        var window = OpenSettings();
        Assert.Equal((2, At("game.xml")), (window.Tabs.Count, window.Document!.Path));
        Assert.Equal((true, false, false), (window.GameForm.IsVisible, window.Get<ScrollViewer>("CanvasScroll").IsVisible, window.Get<StackPanel>("ZoomGroup").IsVisible));
        Assert.Equal(("Zack", "zack"), (TextOf(window, "name"), TextOf(window, "id")));
        Assert.Equal([Words.Get(TextKeys.GameNone), "icon.png", "art/hat.png"], (IEnumerable<string>)Choices(window, "icon").ItemsSource!);
        Assert.Equal([Words.Get(TextKeys.GameNone), "look.xml"], (IEnumerable<string>)Choices(window, "appearance").ItemsSource!);
        Assert.Equal(("closet.uix", Words.Get(TextKeys.GameLight)), (Choices(window, "start").SelectedItem, Choices(window, "mode").SelectedItem));
        Assert.Equal((PartPicture.Game, 0), (((FileRow)window.Get<ListBox>("Files").SelectedItem!).Kind, window.Get<ListBox>("Files").SelectedIndex));
        // Nothing of it is designed, and looking changes nothing.
        Assert.Equal((null, false, 0), (window.Design, window.Get<AddTray>("Tray").IsEnabled, window.Get<ListBox>("Outline").ItemCount));
        Assert.False(window.HasUnsavedChanges);

        Assert.True(window.OpenGameSettings());
        Assert.Equal(2, window.Tabs.Count);
        window.GoTo(window.Tabs[0]);
        Assert.Equal((false, true), (window.GameForm.IsVisible, window.Get<ScrollViewer>("CanvasScroll").IsVisible));
    });

    [Fact]
    public void AChangeIsToTheTextAndCountsOnceItsSaved() => TestApp.Run(() =>
    {
        var window = OpenSettings();
        Type(window, "name", " Zack Again ");
        Assert.Equal(Written.Replace("\"Zack\"", "\"Zack Again\"", StringComparison.Ordinal).Replace("/>", " id=\"zack\"/>", StringComparison.Ordinal), window.Text);
        Assert.Equal((true, "Zack"), (window.FileRows[0].IsUnsaved, window.Game!.Name));
        // One step, with the id it's given to keep.
        window.Undo();
        Assert.Equal((Written, "Zack"), (window.Text, TextOf(window, "name")));
        window.Redo();

        Choices(window, "mode").SelectedIndex = 0;
        Choices(window, "icon").SelectedItem = "icon.png";
        Assert.True(window.GameForm.HasIcon);
        Assert.True(window.Save());
        Assert.Equal(Words.Get(TextKeys.StatusSaved, "game.xml"), Status(window));
        Assert.Equal(("Zack Again", At("icon.png"), CanvasLook.Standard), (window.Game.Name, window.Game.Icon, window.Look));
        Assert.Equal(("Zack Again", At("icon.png"), false), (window.FileRows[0].Name, window.FileRows[0].Icon, window.FileRows[0].IsUnsaved));
        Assert.Equal(window.Text, File.ReadAllText(At("game.xml")));
    });

    [Fact]
    public void SavingTakesWhatsStillBeingTyped() => TestApp.Run(() =>
    {
        var window = OpenSettings();
        ((TextBox)window.GameForm.Fields["name"].Editor).Text = "Typed";
        Assert.True(window.SaveAll());
        Assert.Equal("Typed", GameFile.Open(folder.Path).Name);
    });

    [Fact]
    public void WhatCantBeRightIsRefusedBesideItsFieldAndKept() => TestApp.Run(() =>
    {
        var window = OpenSettings();
        Type(window, "id", "no spaces");
        Assert.Matches(Said.Pattern(TextKeys.GameId), window.GameForm.Fields["id"].Problem!);
        // The field is the place, so it doesn't name the line.
        Assert.DoesNotMatch(Said.Pattern(TextKeys.GameUnreadable), window.GameForm.Fields["id"].Problem!);
        Assert.Equal((Written, "no spaces"), (window.Text, TextOf(window, "id")));
        Type(window, "id", "zack-2");
        Assert.Null(window.GameForm.Fields["id"].Problem);
        Assert.Contains("id=\"zack-2\"", window.Text, StringComparison.Ordinal);
        window.Undo();
    });

    [Fact]
    public void AMistakeInTheTextTurnsTheFormOffUntilItsFixed() => TestApp.Run(() =>
    {
        var window = OpenSettings(shown: true);
        var text = window.Get<TextEditor>("Editor").Document;
        text.Insert(0, "<");
        TestApp.RunUntil(() => !window.GameForm.IsEnabled, TimeSpan.FromSeconds(5));
        Assert.Equal("Zack", TextOf(window, "name"));
        Assert.Matches(Said.Pattern(TextKeys.GameUnreadable), Status(window)!);
        // It can be saved all the same, and the game stays as it was.
        Assert.True(window.Save());
        Assert.Matches(Said.Pattern(TextKeys.StatusSavedGameUnplayable), Status(window)!);
        Assert.Equal("Zack", window.Game!.Name);

        window.Undo();
        Assert.True(window.GameForm.IsEnabled);
        Assert.Equal("", Status(window));
        Assert.True(window.Save());
        window.Close();
    });

    [Fact]
    public void AGameThatCantBeReadOpensAsItsTextAndIsOfferedOnceItCan() => TestApp.Run(() =>
    {
        folder.File(GameFile.FileName, Written.Replace("closet.uix", "gone.uix", StringComparison.Ordinal));
        MainWindow window = new(rendererPath: null);
        Assert.False(window.OpenGameAsync(folder.Path).Result);
        Assert.Equal((null, At("game.xml")), (window.Game, window.Document!.Path));
        Assert.Matches(Said.Pattern(TextKeys.GameMissing), Status(window)!);
        Assert.Equal("gone.uix", Choices(window, "start").SelectedItem);

        var text = window.Get<TextEditor>("Editor").Document;
        text.Replace(0, text.TextLength, Written);
        Assert.True(window.Save());
        Assert.True(window.Get<Border>("GameOffer").IsVisible);
        Assert.True(window.OpenItsGameAsync().Result);
        Assert.Equal(("Zack", true), (window.Game!.Name, window.GameForm.IsVisible));
    });

    [Fact]
    public void ThereIsNoScriptAndNoSavingItElsewhere() => TestApp.Run(() =>
    {
        folder.File("game.lua", "x = 1\n");
        MainWindow window = new(rendererPath: null);
        Assert.True(window.OpenGameAsync(folder.Path).Result);
        window.Toggle(BottomPane.Script);
        window.IsPaneExpanded = true;
        // The form isn't hidden by a pane that was given the room for something else.
        window.OpenGameSettings();
        Assert.Equal((BottomPane.Text, false), (window.ShownPane, window.IsPaneExpanded));
        window.Toggle(BottomPane.Script);
        Assert.Equal((BottomPane.Text, false), (window.ShownPane, window.Get<ToggleButton>("ScriptToggle").IsEnabled));
        Assert.Null(window.Tabs[1].Script);
        Assert.False(window.SaveAs(At("copy.xml")));
        Assert.False(window.Menus.SelectMany(menu => menu.Entries).OfType<MenuCommand>().Single(each => each.Title == Words.Get(TextKeys.ItemSaveAs)).IsEnabled!());

        window.GoTo(window.Tabs[0]);
        Assert.Equal((BottomPane.Script, true), (window.ShownPane, window.IsPaneExpanded));
    });
}
