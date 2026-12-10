using System.Text;
using Depot.Interface;

namespace Depot.Interface.Tests.Interface;

/// <summary>
/// <see cref="UIDocument"/>, the document an editor holds: the exact text, where everything sits in it, and what
/// VentureOS reads from it.
/// </summary>
public sealed class UIDocumentTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), $"uidocument-{Guid.NewGuid():N}");

    public UIDocumentTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    /// <summary>Hudini's examples, as copied beside the tests.</summary>
    public static TheoryData<string> Documents() => [.. DocumentFiles()];

    [Fact]
    public void FindsHudinisExamples() => Assert.Equal(14, DocumentFiles().Count);

    [Theory]
    [MemberData(nameof(Documents))]
    public void AnUneditedDocumentIsWrittenBackByteForByte(string file)
    {
        var original = Path.Combine(AppContext.BaseDirectory, file);
        var copy = Path.Combine(folder, Path.GetFileName(file));

        var document = UIDocument.Load(original);
        document.Save(copy);

        Assert.True(document.IsEditable, document.Problem?.Message);
        Assert.Equal(File.ReadAllBytes(original), File.ReadAllBytes(copy));
    }

    [Theory]
    [MemberData(nameof(Documents))]
    public void EveryElementAndAttributeIsFoundWhereItsWritten(string file)
    {
        var document = UIDocument.Load(Path.Combine(AppContext.BaseDirectory, file));
        var text = document.Text;
        var root = document.Xml!.Root.Source!;

        for (var at = 0; at < document.Xml.Children.Count; at++)
        {
            var element = document.Xml.Children[at];
            var source = element.Source!;

            // Elements follow one another inside their parent, the root or a menu, without overlapping.
            var container = element.Parent < 0 ? root : document.Xml.Children[element.Parent].Source!;
            var siblings = document.Xml.ChildrenOf(element.Parent);
            var place = Array.IndexOf(siblings, at);
            var floor = place > 0 ? document.Xml.Children[siblings[place - 1]].Source!.Span.End : container.NameEnd;
            Assert.True(source.Span.Start >= floor && source.Span.End <= container.CloseStart);
            Assert.Equal($"<{element.Name}", text[source.Span.Start..source.NameEnd]);
            Assert.Equal('>', text[source.Span.End - 1]);

            Assert.Equal(element.Attributes.Count, source.Attributes.Count);
            for (var index = 0; index < source.Attributes.Count; index++)
            {
                var attribute = source.Attributes[index];
                Assert.Equal(element.Attributes[index].Key, attribute.Name);
                Assert.StartsWith(attribute.Name, attribute.Span.Of(text), StringComparison.Ordinal);
                Assert.Equal(attribute.Quote, text[attribute.Value.Start - 1]);
                Assert.Equal(attribute.Quote, text[attribute.Value.End]);
                Assert.Equal(attribute.Value.End + 1, attribute.Span.End);
            }
        }
    }

    [Fact]
    public void AByteOrderMarkAndWindowsLineEndingsSurviveTheTrip()
    {
        var path = Path.Combine(folder, "bom.uix");
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("<UIScript>\r\n  <Window width=\"10\" height=\"10\"/>\r\n</UIScript>\r\n")];
        File.WriteAllBytes(path, bytes);

        var document = UIDocument.Load(path);
        document.Save(path);

        Assert.True(document.IsEditable, document.Problem?.Message);
        Assert.Equal('﻿', document.Text[0]);
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void AFileThatIsntUtf8IsRefusedRatherThanChanged()
    {
        var path = Path.Combine(folder, "latin1.uix");
        File.WriteAllBytes(path, [.. Encoding.ASCII.GetBytes("<UIScript><Window width=\"1\" height=\"1\" title=\""), 0xE9, .. Encoding.ASCII.GetBytes("\"/></UIScript>")]);

        var exception = Assert.Throws<InvalidDataException>(() => UIDocument.Load(path));

        Assert.Contains("isn't UTF-8", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownElementOpensForTextEditingOnlyAndSaysWhy()
    {
        const string text = """
            <UIScript>
              <Window width="100" height="100"/>
              <Hologram name="h"/>
            </UIScript>
            """;

        var document = UIDocument.Read(text);

        Assert.False(document.IsEditable);
        Assert.Null(document.Script);
        Assert.NotNull(document.Xml);
        Assert.Equal(3, document.Problem!.Line);
        Assert.Contains("Hologram", document.Problem.Message, StringComparison.Ordinal);
        Assert.Equal(text, document.Text);
    }

    [Fact]
    public void AMenuOpensForTextEditingAndSaysDepotDoesntDesignIt()
    {
        const string text = """
            <UIScript>
              <Window width="100" height="100"/>
              <Menu name="m" title="M">
                <MenuItem name="i" title="I"/>
              </Menu>
            </UIScript>
            """;

        var document = UIDocument.Read(text);

        Assert.False(document.IsEditable);
        Assert.NotNull(document.Xml);
        Assert.Equal(3, document.Problem!.Line);
        Assert.Contains("<Menu> is part of UIScript, but Depot doesn't design", document.Problem.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Menu", "name", "title", "doesn't design")]
    [InlineData("Sidebar", "name", "width", "at least one <Pane>")]
    [InlineData("StatusItem", "name", "title", "doesn't design")]
    public void AnEditCantAddWhatDepotWouldRefuse(string element, string first, string second, string reason)
    {
        var document = UIDocument.Read("""<UIScript version="1"><Window width="100" height="100"/></UIScript>""");

        var refusal = Assert.Throws<UIScriptException>(() =>
            document.InsertElement(document.Xml!.Children.Count, element, [new(first, "m"), new(second, "160")]));

        Assert.Contains(reason, refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TextThatIsntXmlOpensWithTheLineThatsWrong()
    {
        var document = UIDocument.Read("<UIScript>\n  <Window width=\"1\"\n");

        Assert.False(document.IsEditable);
        Assert.Null(document.Xml);
        Assert.NotNull(document.Problem!.Line);
    }

    [Fact]
    public void ReadsWhatUIScriptReads()
    {
        var document = UIDocument.Load(Path.Combine(AppContext.BaseDirectory, "Interface", "Fixtures", "Hudini", "city", "budget.uix"));

        Assert.NotNull(document.Script!.Control("done"));
        Assert.Equal(document.Text, document.ToString());
    }

    private static List<string> DocumentFiles()
    {
        var root = AppContext.BaseDirectory;
        List<string> files = [.. Directory.EnumerateFiles(Path.Combine(root, "Interface", "Fixtures", "Hudini"), "*.uix", SearchOption.AllDirectories)];

        return [.. files.Select(file => Path.GetRelativePath(root, file)).Order(StringComparer.Ordinal)];
    }
}
