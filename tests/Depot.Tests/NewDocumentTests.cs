using Avalonia.Controls;
using Avalonia.Input;
using AvaloniaEdit;
using Depot.Documents;
using Depot.Menus;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>File ▸ New Window, New Panel, and Save As, and saving an untitled document.</summary>
public sealed class NewDocumentTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    private static MenuCommand File(MainWindow window, string itemKey) =>
        AppMenu.Find(window.Menus, Words.Get(TextKeys.MenuFile), Words.Get(itemKey))
        ?? throw new InvalidOperationException($"There's no File ▸ {itemKey}.");

    private static bool IsOn(MenuCommand command) => command.IsEnabled?.Invoke() ?? true;

    [Fact]
    public void NewWindowAndNewPanelAreInTheFileMenu() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);

        Assert.Equal(new KeyGesture(Key.N, KeyModifiers.Control), File(window, TextKeys.ItemNewWindow).Gesture);
        Assert.Equal(new KeyGesture(Key.N, KeyModifiers.Control | KeyModifiers.Shift), File(window, TextKeys.ItemNewPanel).Gesture);
        Assert.Equal(new KeyGesture(Key.S, KeyModifiers.Control | KeyModifiers.Shift), File(window, TextKeys.ItemSaveAs).Gesture);
        // Nothing open is nothing to save.
        Assert.False(IsOn(File(window, TextKeys.ItemSaveAs)));
    });

    [Theory]
    [InlineData(TextKeys.ItemNewWindow, BlankDocument.Window)]
    [InlineData(TextKeys.ItemNewPanel, BlankDocument.Panel)]
    [InlineData(TextKeys.ItemNewDrawer, BlankDocument.Drawer)]
    [InlineData(TextKeys.ItemNewShell, BlankDocument.Shell)]
    [InlineData(TextKeys.ItemNewScene, BlankDocument.Scene)]
    public void NewStartsAnUntitledDocumentThatsDesigned(string itemKey, string text) => TestApp.Run(() =>
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);

        File(window, itemKey).Run();

        Assert.True(window.Document!.IsUntitled);
        Assert.Equal(text, window.Text);
        Assert.False(window.HasUnsavedChanges);
        Assert.Equal(Words.Get(TextKeys.TitleDocument, Words.Get(TextKeys.DocumentUntitled)), window.Title);
        Assert.True(window.Design!.IsEditable);
        // Drawn with no folder, since it has none yet.
        Assert.Null(Assert.Single(renderer.Requests).Directory);
        Assert.True(IsOn(File(window, TextKeys.ItemSaveAs)));
    });

    [Fact]
    public void SavingAnUntitledDocumentAsksWhereAndEditsItThere() => TestApp.Run(() =>
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        var path = Path.Combine(folder.Path, "chat.uix");
        window.AskWhereToSave = () => Task.FromResult<string?>(path);
        window.New(BlankDocument.Window);
        window.Get<TextEditor>("Editor").Document.Insert(0, "<!-- chat -->\n");
        Assert.True(window.HasUnsavedChanges);

        File(window, TextKeys.ItemSave).Run();
        TestApp.RunUntil(() => window.Document?.IsUntitled == false, TimeSpan.FromSeconds(5));

        Assert.Equal(path, window.Document!.Path);
        Assert.Equal(window.Text, System.IO.File.ReadAllText(path));
        Assert.False(window.HasUnsavedChanges);
        Assert.Equal("chat.uix", window.Title);
        // Undo's history comes along.
        Assert.True(IsOn(AppMenu.Find(window.Menus, Words.Get(TextKeys.MenuEdit), Words.Get(TextKeys.ItemUndo))!));
        // And it's drawn from its folder now, where its images are.
        Assert.Equal(folder.Path, renderer.Requests[^1].Directory);
    });

    [Fact]
    public void ANameWithoutAnExtensionIsSavedAsUix() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.AskWhereToSave = () => Task.FromResult<string?>(Path.Combine(folder.Path, "chat"));
        window.New(BlankDocument.Window);

        File(window, TextKeys.ItemSaveAs).Run();
        TestApp.RunUntil(() => window.Document?.IsUntitled == false, TimeSpan.FromSeconds(5));

        Assert.Equal(Path.Combine(folder.Path, "chat.uix"), window.Document!.Path);
        Assert.Equal(["chat.uix"], Directory.GetFiles(folder.Path).Select(Path.GetFileName));
    });

    [Fact]
    public void NotChoosingWhereLeavesItUntitled() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        var asked = false;
        window.AskWhereToSave = () => { asked = true; return Task.FromResult<string?>(null); };
        window.New(BlankDocument.Panel);

        File(window, TextKeys.ItemSaveAs).Run();
        TestApp.RunUntil(() => asked, TimeSpan.FromSeconds(5));

        Assert.True(window.Document!.IsUntitled);
        Assert.Empty(Directory.GetFileSystemEntries(folder.Path));
    });

    [Fact]
    public void SaveAsMovesAnOpenDocumentAndLeavesTheOldFile() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        var original = folder.File("a.uix", BlankDocument.Window);
        var copy = Path.Combine(folder.Path, "b.uix");
        window.Open(original);
        window.Get<TextEditor>("Editor").Document.Insert(0, "<!-- b -->\n");

        Assert.True(window.SaveAs(copy));

        Assert.Equal(copy, window.Document!.Path);
        Assert.StartsWith("<!-- b -->", System.IO.File.ReadAllText(copy), StringComparison.Ordinal);
        Assert.Equal(BlankDocument.Window, System.IO.File.ReadAllText(original));
        Assert.Matches(Said.Pattern(TextKeys.StatusSaved), window.Get<TextBlock>("Status").Text);
    });

    [Fact]
    public void AUisFileIsntSavedAs() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.Open(folder.File("stand.uis", "<Begin>"));

        Assert.False(IsOn(File(window, TextKeys.ItemSaveAs)));
        Assert.False(window.SaveAs(Path.Combine(folder.Path, "stand.uix")));
    });

    [Fact]
    public void AnUntitledDocumentsMissingImagesAreExplained() => TestApp.Run(() =>
    {
        FakeRenderer fake = new();
        MainWindow window = new(async request =>
        {
            var reply = await fake.RenderAsync(request);
            return reply with { Frames = reply.Frames! with { MissingImages = ["art"] } };
        });

        window.New(BlankDocument.Window);

        Assert.Contains(Words.Get(TextKeys.StatusUntitled), window.Get<TextBlock>("Status").Text);
    });
}
