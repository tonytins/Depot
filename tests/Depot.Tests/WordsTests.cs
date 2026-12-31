using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Depot.Designer;
using Depot.Interface;

namespace Depot.Tests;

/// <summary>
/// Depot's words: that the code's keys are in the table, and that the window shows words rather than keys. These check
/// the code against the table, never what the table says, so the words can change without breaking a test.
/// </summary>
public sealed partial class WordsTests
{
    private static readonly string[] Keys =
    [
        .. typeof(TextKeys).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!),
    ];

    [Fact]
    public void EveryKeyIsInTheTable()
    {
        var entries = Words.Read()!.Entries.Select(entry => entry.Key).ToHashSet();

        Assert.Equal([], Keys.Where(key => !entries.Contains(key)));
    }

    // Only a warning: the table may get words ahead of the code that uses them, and an entry nothing asks for
    // harms nothing. It's still worth knowing about, since it may be a key that was renamed in one place only.
    [Fact]
    public void AnEntryNoKeyNamesIsOnlyAWarning()
    {
        var unused = Words.Read()!.Entries.Select(entry => entry.Key).Where(key => key is null || !Keys.Contains(key)).ToList();

        if (unused.Count > 0)
            TestContext.Current.AddWarning($"The table has entries no key in TextKeys names: {string.Join(", ", unused)}");
    }

    [Theory]
    [InlineData("MainWindow.axaml")]
    [InlineData("WelcomeWindow.axaml")]
    public void AWindowsXamlNamesOnlyKeysTheTableHas(string file)
    {
        var xaml = File.ReadAllText(Path.Combine(SourceFolder(), "src", "Depot", file));
        var named = WordsInXaml().Matches(xaml).Select(match => match.Groups[1].Value).ToList();

        Assert.NotEmpty(named);
        Assert.Equal([], named.Where(key => !Keys.Contains(key)));
    }

    [Fact]
    public void AKeyTheTableLacksShowsItself()
    {
        Assert.Equal("no such words", Words.Get("no such words"));
    }

    [Fact]
    public void EveryInspectorGroupHasAHeading()
    {
        foreach (var group in Enum.GetValues<UIAttributeGroup>())
            Assert.DoesNotContain(InspectorPanel.GroupTitle(group), Keys);
    }

    [Fact]
    public void TheWindowShowsWordsNotKeys() => TestApp.Run(() =>
    {
        MainWindow window = new(rendererPath: null);
        window.Show();

        var shown = window.GetVisualDescendants().SelectMany(Said).Where(text => !string.IsNullOrEmpty(text)).ToList();
        shown.Add(window.Title ?? "");

        Assert.Contains(Words.Get(TextKeys.BarUndo), shown);
        Assert.Equal([], shown.Where(Keys.Contains));
        window.Close();
    });

    private static IEnumerable<string?> Said(Visual visual)
    {
        if (visual is TextBlock block)
            yield return block.Text;
        if (visual is ContentControl { Content: string content })
            yield return content;
        if (visual is Control control && ToolTip.GetTip(control) is string tip)
            yield return tip;
    }

    // The repository's root, found from the test's output folder, so the test reads the XAML as written.
    private static string SourceFolder([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

    [GeneratedRegex(@"\{local:Words '([^']+)'\}")]
    private static partial Regex WordsInXaml();
}
