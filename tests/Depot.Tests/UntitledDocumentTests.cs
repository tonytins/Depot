using System.Text;
using Depot.Documents;
using Depot.Interface;

namespace Depot.Tests;

/// <summary>Untitled documents, which have no file until Save As gives them one, and the blank text they start from.</summary>
public sealed class UntitledDocumentTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    [Theory]
    [InlineData(BlankDocument.Window, "Window")]
    [InlineData(BlankDocument.Panel, "Panel")]
    public void EachBlankDocumentIsOneDepotDesigns(string text, string root)
    {
        var document = UIDocument.Read(text);

        Assert.True(document.IsEditable, document.Problem?.Message);
        Assert.Contains(document.Xml!.Children, element => element.Name == root);
    }

    [Fact]
    public void AnUntitledDocumentHasNoFileAndCantBeSavedInPlace()
    {
        var document = DocumentFile.Untitled(BlankDocument.Window);

        Assert.True(document.IsUntitled);
        Assert.Null(document.Path);
        Assert.False(document.IsUis);
        Assert.False(document.IsReadOnly);
        Assert.Equal(Words.Get(TextKeys.DocumentUntitled), document.Name);
        Assert.Equal(BlankDocument.Window, document.Text);
        Assert.Throws<InvalidOperationException>(() => document.Save("<UIScript/>"));
    }

    [Fact]
    public void SaveAsWritesTheTextAndGivesTheDocumentThere()
    {
        var untitled = DocumentFile.Untitled(BlankDocument.Window);
        var path = Path.Combine(folder.Path, "chat.uix");

        var saved = untitled.SaveAs(path, "<UIScript version=\"1\"/>\n");

        Assert.Equal("<UIScript version=\"1\"/>\n", File.ReadAllText(path, Encoding.UTF8));
        Assert.Equal(path, saved.Path);
        Assert.False(saved.IsUntitled);
        Assert.Equal("<UIScript version=\"1\"/>\n", saved.Text);
        // No byte-order mark for a document that never had one, and no temporary file left behind.
        Assert.Equal((byte)'<', File.ReadAllBytes(path)[0]);
        Assert.Single(Directory.GetFiles(folder.Path));
    }

    [Fact]
    public void SaveAsReplacesAFileAlreadyThereAndKeepsTheByteOrderMark()
    {
        var original = Path.Combine(folder.Path, "marked.uix");
        File.WriteAllBytes(original, [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("<UIScript/>")]);
        var target = folder.File("other.uix", "old");

        var saved = DocumentFile.Open(original).SaveAs(target, "<UIScript />");

        Assert.Equal([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("<UIScript />")], File.ReadAllBytes(target));
        Assert.True(saved.HasByteOrderMark);
        // The document saved from is left as it was.
        Assert.Equal([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("<UIScript/>")], File.ReadAllBytes(original));
    }

    [Theory]
    [InlineData("/docs/chat", "/docs/chat.uix")]
    [InlineData("/docs/chat.uix", "/docs/chat.uix")]
    [InlineData("/docs/chat.UIX", "/docs/chat.UIX")]
    [InlineData("/docs/notes.txt", "/docs/notes.txt")]
    public void ABareNameIsGivenUix(string named, string saved) => Assert.Equal(saved, DocumentFile.WithUixExtension(named));

    [Fact]
    public void SaveAsNeverWritesAUisFile()
    {
        var untitled = DocumentFile.Untitled(BlankDocument.Window);
        var path = Path.Combine(folder.Path, "stand.uis");

        var refused = Assert.Throws<DocumentException>(() => untitled.SaveAs(path, "<UIScript/>"));

        Assert.Matches(Said.Pattern(TextKeys.DocumentNotUis), refused.Message);
        Assert.False(File.Exists(path));
        Assert.Throws<InvalidOperationException>(() => DocumentFile.Open(folder.File("old.uis", "<Begin>")).SaveAs(Path.Combine(folder.Path, "new.uix"), "<Begin>"));
    }

    [Fact]
    public void ASaveAsThatFailsSaysSoAndLeavesNothing()
    {
        var untitled = DocumentFile.Untitled(BlankDocument.Window);
        var path = Path.Combine(folder.Path, "missing", "chat.uix");

        var failure = Assert.Throws<DocumentException>(() => untitled.SaveAs(path, "<UIScript/>"));

        Assert.Matches(Said.Pattern(TextKeys.DocumentUnsaved), failure.Message);
        Assert.False(File.Exists(path));
        Assert.Empty(Directory.GetFileSystemEntries(folder.Path));
    }
}
