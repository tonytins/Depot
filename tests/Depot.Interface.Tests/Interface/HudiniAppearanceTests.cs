using Depot.Interface;

namespace Depot.Interface.Tests.Interface;

/// <summary>
/// <see cref="HudiniAppearance"/>, the document a game's windows share in Hudini, and documents read with one: a
/// window may name its images and styles without declaring them.
/// </summary>
public sealed class HudiniAppearanceTests
{
    private const string Shared = """
        <Appearance version="1">
          <Image name="scrollThumb" path="scroll/thumb.png"/>
          <Image name="logo" path="logo.png"/>
          <ScrollBar thumb="scrollThumb" thumbCap="6"/>
          <Style name="chatText" textColor="#FFF99D"/>
        </Appearance>
        """;

    private const string LeaningWindow = """
        <UIScript version="1">
          <Window width="200" height="100"/>
          <Visual name="badge" image="logo" x="0" y="0" width="10" height="10"/>
          <List name="history" x="0" y="20" width="200" height="80" style="chatText"/>
        </UIScript>
        """;

    [Fact]
    public void ReadsTheNamesAWindowMayUse()
    {
        var appearance = HudiniAppearance.Parse(Shared);

        Assert.Equal(["logo", "scrollThumb"], appearance.ImageNames.Order());
        Assert.Equal(["chatText"], appearance.StyleNames);
        Assert.True(appearance.HasScrollBar);
        Assert.False(HudiniAppearance.Parse("<Appearance/>").HasScrollBar);
    }

    [Fact]
    public void ReadsAnAppearanceWithFonts()
    {
        // Hudini's demo appearance names Comic Neue and makes it the default font.
        var appearance = HudiniAppearance.Parse("""
            <Appearance version="1">
              <Font name="comicNeue" path="fonts/ComicNeue-Regular.ttf" size="32"/>
              <Fonts default="comicNeue"/>
              <Style name="tile" font="comicNeue"/>
            </Appearance>
            """);

        Assert.Equal(["tile"], appearance.StyleNames);
        Assert.Empty(appearance.ImageNames);
    }

    [Fact]
    public void ReadsAnAppearanceWithThemes()
    {
        // Depot's own two looks, as Hudini writes them: what both share, then each look's own.
        var appearance = HudiniAppearance.Parse("""
            <Appearance version="1">
              <Theme minimizeButton="#F5B232" cornerRadius="6"/>
              <Theme mode="dark" panel="#1A1E26" titleBar="#262B34"/>
              <Theme mode="light" panel="#FAFAFB" titleBar="#FFFFFF"/>
              <Style name="note" textColor="secondaryText"/>
            </Appearance>
            """);

        Assert.Equal(["note"], appearance.StyleNames);
    }

    private static readonly string Fixtures = Path.Combine(AppContext.BaseDirectory, "Interface", "Fixtures", "Hudini");

    /// <summary>Every appearance copied from Hudini's examples, so a refresh that adds one tests it too.</summary>
    public static TheoryData<string> HudiniAppearances()
    {
        TheoryData<string> files = [];
        foreach (var file in Directory.EnumerateFiles(Fixtures, "appearance.xml", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            files.Add(Path.GetRelativePath(Fixtures, file));
        return files;
    }

    [Theory]
    [MemberData(nameof(HudiniAppearances))]
    public void ReadsEveryHudiniAppearance(string file) => HudiniAppearance.Load(Path.Combine(Fixtures, file));

    [Theory]
    [InlineData("<Appearance><Theme/><Theme accent=\"#000000\"/></Appearance>", "at most one <Theme> without a mode")]
    [InlineData("<Appearance><Theme mode=\"dark\"/><Theme mode=\"light\"/><Theme mode=\"dark\"/></Appearance>", "at most one <Theme> for dark")]
    [InlineData("<Appearance><Theme mode=\"sepia\"/></Appearance>", "\"sepia\" for mode")]
    [InlineData("<Appearance><Theme mode=\"\"/></Appearance>", "\"\" for mode")]
    [InlineData("<Appearance><Style name=\"s\"><Theme/></Style></Appearance>", "<Theme> doesn't belong there")]
    [InlineData("<UIScript version=\"1\"/>", "root element must be <Appearance>")]
    [InlineData("<Appearance version=\"2\"/>", "appearance version 2")]
    [InlineData("<Appearance version=\"one\"/>", "\"one\" for version")]
    [InlineData("<Appearance><Button name=\"b\"/></Appearance>", "<Button> doesn't belong there")]
    [InlineData("<Appearance><Style name=\"s\"><Image name=\"i\" path=\"i.png\"/></Style></Appearance>", "<Image> doesn't belong there")]
    [InlineData("<Appearance><Image name=\"a\" path=\"a.png\"/><Image name=\"a\" path=\"b.png\"/></Appearance>", "more than one <Image>")]
    [InlineData("<Appearance><ScrollBar/><ScrollBar/></Appearance>", "at most one <ScrollBar>")]
    [InlineData("<Appearance><Style textColor=\"#000000\"/></Appearance>", "<Style> needs a name")]
    [InlineData("<Appearance><Font path=\"a.ttf\" size=\"9\"/></Appearance>", "<Font> needs a name")]
    [InlineData("<Appearance><Font name=\"a\" path=\"a.ttf\" size=\"9\"/><Font name=\"a\" path=\"b.ttf\" size=\"9\"/></Appearance>", "more than one <Font>")]
    [InlineData("<Appearance><Font name=\"monospace\" path=\"a.ttf\" size=\"9\"/></Appearance>", "can't be called \"monospace\"")]
    [InlineData("<Appearance><Fonts/><Fonts/></Appearance>", "at most one <Fonts>")]
    [InlineData("<Appearance><Style name=\"s\"><Font name=\"f\" path=\"f.ttf\" size=\"9\"/></Style></Appearance>", "<Font> doesn't belong there")]
    public void RefusesWhatHudiniRefuses(string text, string reason)
    {
        var exception = Assert.Throws<UIScriptException>(() => HudiniAppearance.Parse(text));
        Assert.Contains(reason, exception.Message);
    }

    [Fact]
    public void AWindowLeaningOnSharedNamesReadsOnlyWithTheAppearance()
    {
        var alone = UIDocument.Read(LeaningWindow);
        Assert.False(alone.IsEditable);
        Assert.Contains("logo", alone.Problem!.Message);

        var appearance = HudiniAppearance.Parse(Shared);
        var read = UIDocument.Read(LeaningWindow, appearance);
        Assert.True(read.IsEditable);
        Assert.Same(appearance, read.Appearance);
        Assert.Same(appearance, read.Script!.Appearance);

        // A name neither declares is still refused.
        var missing = UIDocument.Read(LeaningWindow.Replace("chatText", "missing", StringComparison.Ordinal), appearance);
        Assert.Contains("missing", missing.Problem!.Message);
    }

    [Fact]
    public void EditsReadTheResultWithTheSameAppearance()
    {
        var appearance = HudiniAppearance.Parse(Shared);
        var read = UIDocument.Read(LeaningWindow, appearance);
        var list = read.Xml!.Children.ToList().FindIndex(element => element.Name == "List");

        var edited = read.SetAttribute(list, "width", "180");

        Assert.True(edited.IsEditable);
        Assert.Same(appearance, edited.Appearance);
    }

    [Fact]
    public void AWindowsOwnDeclarationsStillRead()
    {
        // A window that declares a shared name itself overrides it, and reads with or without the appearance.
        const string overriding = """
            <UIScript version="1">
              <Window width="200" height="100"/>
              <Style name="chatText" fontSize="title"/>
              <List name="history" x="0" y="0" width="200" height="80" style="chatText"/>
            </UIScript>
            """;

        Assert.True(UIDocument.Read(overriding).IsEditable);
        Assert.True(UIDocument.Read(overriding, HudiniAppearance.Parse(Shared)).IsEditable);
        Assert.NotNull(UIScript.Parse(overriding, HudiniAppearance.Parse(Shared)));
    }
}
