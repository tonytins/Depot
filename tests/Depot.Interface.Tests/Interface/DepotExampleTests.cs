using Depot.Interface;
using Depot.Interface.Xml;

namespace Depot.Interface.Tests.Interface;

/// <summary>Depot's own examples, in <c>examples/</c>, which someone opens first and should find whole.</summary>
public sealed class DepotExampleTests
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Interface", "Examples");

    /// <summary>Every document under <c>examples/</c>, so a new one is tested without a code change.</summary>
    public static TheoryData<string> Documents() => Files("*.uix");

    /// <summary>Every appearance under <c>examples/</c>.</summary>
    public static TheoryData<string> Appearances() => Files("appearance.xml");

    private static TheoryData<string> Files(string pattern) =>
        [.. Directory.EnumerateFiles(Folder, pattern, SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(Folder, file)).Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Documents))]
    public void ReadsWholeAndHasItsFiles(string file)
    {
        var path = Path.Combine(Folder, file);
        // A scene in a folder of the game has the game's.
        var game = Path.Combine(Folder, file.Split(Path.DirectorySeparatorChar)[0]);
        var appearance = HudiniAppearance.Load(Path.Combine(game, "appearance.xml"));
        var document = UIDocument.Load(path, appearance);
        var script = UIScript.Parse(document.Text, appearance);

        Assert.Empty(script.IgnoredAttributes);
        Assert.True(document.IsEditable);
        AssertFilesExist(path, document.Xml!);
    }

    [Theory]
    [MemberData(nameof(Appearances))]
    public void AnAppearanceHasItsFilesToo(string file)
    {
        var path = Path.Combine(Folder, file);
        HudiniAppearance.Load(path);
        AssertFilesExist(path, FlatXml.Parse(File.ReadAllText(path), allowNesting: true));
    }

    private static void AssertFilesExist(string path, FlatXmlDocument xml) =>
        Assert.All(xml.Children.SelectMany(child => new[] { child["path"], child["scene"] }).OfType<string>(),
            named => Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(path)!, named)), $"{named} is missing"));
}
