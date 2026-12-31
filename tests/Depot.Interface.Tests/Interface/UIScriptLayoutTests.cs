using Depot.Interface;

namespace Depot.Interface.Tests.Interface;

/// <summary>Drawers and shells, and what lays an interface out: stacks, boxes, forms, and scrolling pages.</summary>
public sealed class UIScriptLayoutTests
{
    private const string At = """x="1" y="2" width="30" height="20" """;

    private static UIScript Read(string contents, string root = """<Window width="300" height="200"/>""") =>
        UIScript.Parse($"<UIScript>{root}{contents}</UIScript>");

    private static void Refuses(string expected, string contents, string root = """<Window width="300" height="200"/>""")
    {
        var refusal = Assert.Throws<UIScriptException>(() => Read(contents, root));
        Assert.Contains(expected, refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadsADrawer()
    {
        var script = Read(
            """<Style name="s"/><ToolbarItem name="i" title="I" tab="t"/><Tab name="t"/>""",
            """<Drawer width="200" height="300" edge="right" style="s" resizable="true"/>""");

        Assert.Equal(new UIWindow(new UISize(200, 300), null, Role: UIWindowRole.Drawer, Edge: UIEdge.Right, Style: "s"), script.Window);
        Assert.Equal(["resizable"], script.IgnoredAttributes.Select(ignored => ignored.Attribute));
    }

    [Fact]
    public void ReadsAShell()
    {
        var script = Read(
            """<Sidebar name="s" width="50"/><Pane name="p" title="P"/><Menu name="m" title="M"/>""",
            """<Shell width="800" height="600" modal="true" style="dim"/>""");

        Assert.Equal(new UIWindow(new UISize(800, 600), null, Role: UIWindowRole.Shell, Style: "dim", IsModal: true), script.Window);
        Assert.False(Read("", """<Shell width="800" height="600"/>""").Window.IsModal);
    }

    [Theory]
    [InlineData("""<Drawer width="1" height="1"/>""", "", "needs edge")]
    [InlineData("""<Drawer width="1" height="1" edge="top"/>""", "", "left or right")]
    [InlineData("""<Panel width="1" height="1" edge="left"/>""", "", "top or bottom")]
    [InlineData("""<Drawer width="1" height="1" edge="left"/>""", """<TitleField name="t"/>""", "no title field")]
    [InlineData("""<Drawer width="1" height="1" edge="left"/>""", """<Menu name="m" title="M"/>""", "can't have menus")]
    [InlineData("""<Drawer width="1" height="1" edge="left"/>""", """<Sidebar name="s" width="1"/><Pane name="p" title="P"/>""", "can't have a sidebar")]
    [InlineData("""<Shell width="1" height="1"/>""", """<TitleField name="t"/>""", "no title field")]
    [InlineData("""<Shell width="1" height="1" style="none"/>""", "", "isn't declared")]
    [InlineData("""<Shell width="1" height="1"/><Window width="1" height="1"/>""", "", "more than one")]
    public void RefusesWhatADrawerOrShellCantBe(string root, string contents, string expected) => Refuses(expected, contents, root);

    [Fact]
    public void AStackPlacesWhatsInIt()
    {
        var script = Read("""
            <VStack name="column" x="10" y="20" edgeOffsetLeft="10" edgeOffsetRight="10" spacing="4">
              <Text name="label"/>
              <HStack name="row" align="center" width="80"><Checkbox name="check" height="20"/><Popup name="pick" width="60" height="20" placeholder="Pick"/></HStack>
              <Grid name="grid" cellWidth="10" cellHeight="12"><Button name="cell"/></Grid>
              <VStack name="space"/>
            </VStack>
            """);

        Assert.Equal(["column", "row", "space"], script.Stacks.Select(stack => stack.Name));
        Assert.Equal((UIStackAxis.Vertical, 4f), (script.Stacks[0].Axis, script.Stacks[0].Spacing));
        Assert.Equal((UIStackAxis.Horizontal, UIStack.DefaultSpacing, UIStackAlignment.Center), (script.Stacks[1].Axis, script.Stacks[1].Spacing, script.Stacks[1].Alignment));
        Assert.Equal("column", script.Stacks[1].Place.Stack);
        Assert.Equal("row", script.Control("check")!.Place.Stack);
        Assert.True(script.Control("grid")!.Place.IsStacked);
        Assert.False(script.Control("cell")!.Place.IsStacked);
        Assert.Equal(new UIFrame(0, 0, 10, 12, null), script.Control("cell")!.Frame);
        Assert.Equal(UIText.Literal("Pick"), script.Control("pick")!.Placeholder);
    }

    [Fact]
    public void AStacksHeightAndAColumnsAlignAreListedAsIgnored()
    {
        var script = Read("""<VStack name="s" x="0" y="0" width="10" height="5" align="center"/>""");
        Assert.Equal(["align", "height"], script.IgnoredAttributes.Select(ignored => ignored.Attribute));
    }

    [Theory]
    [InlineData("""<VStack name="s" x="0" y="0"/>""", "needs a width")]
    [InlineData("""<VStack name="s" width="5"/>""", "needs x")]
    [InlineData("""<HStack name="s" x="0" y="0" width="5" spacing="-1"/>""", "spacing")]
    [InlineData("""<HStack name="s" x="0" y="0" width="5" align="left"/>""", "align")]
    [InlineData("""<VStack name="s" x="0" y="0" width="5"><Button name="b" x="1" height="5"/></VStack>""", "in a stack, which places it, so it can't have x")]
    [InlineData("""<VStack name="s" x="0" y="0" width="5"><HStack name="t" centerOffsetX="1"/></VStack>""", "can't have centerOffsetX")]
    [InlineData("""<VStack name="s" x="0" y="0" width="5"><Button name="b"/></VStack>""", "needs a height")]
    [InlineData("""<VStack name="s" x="0" y="0" width="5"><Box name="b"/></VStack>""", "<Box> can't be inside <VStack>")]
    [InlineData("""<VStack name="s" x="0" y="0" width="5"><Form name="f"/></VStack>""", "<Form> can't be inside <VStack>")]
    [InlineData("""<VStack name="s" x="0" y="0" width="5" pane="p"/>""", "has pane")]
    [InlineData("""<VStack name="s" x="0" y="0" width="5" tab="t"/>""", "has tab")]
    public void RefusesWhatAStackCantBe(string contents, string expected) => Refuses(expected, contents);

    [Fact]
    public void StacksGoSixteenDeep()
    {
        string Nested(int depth) => string.Concat(Enumerable.Range(0, depth).Select(at => at == 0 ? """<VStack name="s0" x="0" y="0" width="9">""" : $"""<VStack name="s{at}">"""))
            + string.Concat(Enumerable.Repeat("</VStack>", depth));

        Assert.Equal(16, Read(Nested(16)).Stacks.Count);
        Refuses("as deep as they go", Nested(17));
    }

    [Fact]
    public void ABoxHasAPlaceOfItsOwnOrGoesAroundAStack()
    {
        var script = Read($"""
            <Box name="own" {At} style="heading"/>
            <Box name="around" around="s" padding="6"/>
            <VStack name="s" x="0" y="0" width="10"/>
            """);

        Assert.Equal(new UIFrame(1, 2, 30, 20, null), script.Boxes[0].Frame);
        Assert.Equal((null, "s", 6f), (script.Boxes[1].Frame, script.Boxes[1].Around, script.Boxes[1].Padding));
    }

    [Theory]
    [InlineData("""<Box name="b" x="0" y="0" width="5"/>""", "needs a width and a height")]
    [InlineData("""<Box name="b" x="0" y="0" width="5" height="5" padding="1"/>""", "padding")]
    [InlineData("""<Box name="b" around="s"/>""", "isn't a stack")]
    [InlineData("""<Box name="b" around="s" x="1"/><VStack name="s" x="0" y="0" width="5"/>""", "can't have x")]
    [InlineData("""<Box name="b" around="s" padding="-1"/><VStack name="s" x="0" y="0" width="5"/>""", "padding")]
    [InlineData("""<Box name="b" around="s"/><Scroll name="p" x="0" y="0" width="5" height="5"><VStack name="s" x="0" y="0" width="5"/></Scroll>""", "same scrolling page")]
    [InlineData("""<Box name="b" x="0" y="0" width="5" height="5" style="none"/>""", "isn't declared")]
    public void RefusesWhatABoxCantBe(string contents, string expected) => Refuses(expected, contents);

    [Theory]
    [InlineData("""<Scroll name="p" x="0" y="0" width="5"/>""", "needs a width and a height")]
    [InlineData("""<Scroll name="p" x="0" y="0" width="5" height="5"><Scroll name="q" x="0" y="0" width="5" height="5"/></Scroll>""", "can't be on another one")]
    [InlineData("""<Scroll name="p" x="0" y="0" width="5" height="5"><Form name="f"><Scroll name="q" x="0" y="0" width="5" height="5"/></Form></Scroll>""", "can't be on another one")]
    [InlineData("""<Scroll name="p" x="0" y="0" width="5" height="5"><Form name="f"><Button name="b" x="0" y="0" width="5" height="5" edgeOffsetBottom="1"/></Form></Scroll>""", "can't have edgeOffsetBottom")]
    [InlineData("""<Scroll name="p" x="0" y="0" width="5" height="5"><VStack name="s" x="0" y="0" width="5" centerOffsetY="0"/></Scroll>""", "can't have centerOffsetY")]
    public void RefusesWhatAScrollingPageCantBe(string contents, string expected) => Refuses(expected, contents);

    [Fact]
    public void AFormsButtonsAreFoundHoweverDeep()
    {
        var script = Read($"""
            <Form name="f" submit="ok" default="ok" cancel="no" clears="true">
              <Scroll name="p" x="0" y="0" width="50" height="50"><VStack name="s" x="0" y="0" width="9"><Button name="ok" height="9"/></VStack></Scroll>
              <Grid name="g" {At} cellWidth="9" cellHeight="9"><Button name="no"/></Grid>
            </Form>
            """);

        Assert.Equal(("ok", "ok", "no", true), (script.Forms[0].Submit, script.Forms[0].Default, script.Forms[0].Cancel, script.Forms[0].Clears));
        Assert.Equal(new UIPlace(Form: "f", Scroll: "p", Stack: "s"), script.Control("ok")!.Place);
    }

    [Theory]
    [InlineData("""<Form name="f" submit="b"/><Button name="b" x="0" y="0" width="5" height="5"/>""", "isn't a button in it")]
    [InlineData("""<Form name="f" submit="b"><Text name="b" x="0" y="0" width="5" height="5"/></Form>""", "isn't a button in it")]
    [InlineData("""<Form name="f"><Form name="g"/></Form>""", "can't be in another form")]
    [InlineData("""<Form name="f"><Scroll name="p" x="0" y="0" width="5" height="5"><Form name="g"/></Scroll></Form>""", "can't be in another form")]
    public void RefusesWhatAFormCantBe(string contents, string expected) => Refuses(expected, contents);

    [Fact]
    public void OnlyWhatWaitsForAnAnswerHasEnterAndEscape()
    {
        const string Form = """<Form name="f" cancel="b"><Button name="b" x="0" y="0" width="5" height="5"/></Form>""";

        Refuses("Enter and Escape", Form, """<Panel width="1" height="1" edge="top"/>""");
        Refuses("Enter and Escape", Form, """<Drawer width="1" height="1" edge="left"/>""");
        Refuses("Enter and Escape", Form, """<Shell width="1" height="1"/>""");
        Assert.Single(Read(Form, """<Shell width="1" height="1" modal="true"/>""").Forms);
    }

    [Theory]
    [InlineData("""<Checkbox name="c" x="0" y="0" width="5" height="5" image="i"/>""", "both image and checkedImage")]
    [InlineData("""<Checkbox name="c" x="0" y="0" image="i" checkedImage="i"/>""", "needs a width and a height")]
    [InlineData("""<Button name="c" x="0" y="0" width="5" height="5" checkedImage="i"/>""", "only a Checkbox")]
    [InlineData("""<Button name="c" x="0" y="0" width="5" height="5" overflow="wrap"/>""", "overflow")]
    [InlineData("""<List name="c" x="0" y="0" width="5" height="5" overflow="shorten"/>""", "overflow")]
    [InlineData("""<Visual name="v" x="0" y="0" width="5"/>""", "needs a width and a height")]
    [InlineData("""<Text name="t" x="0" y="0" width="5" height="5" centerOffsetX="0" edgeOffsetRight="1"/>""", "both centerOffsetX and edgeOffsetRight")]
    public void RefusesWhatAControlCantSay(string contents, string expected) =>
        Refuses(expected, """<Image name="i" path="i.png"/>""" + contents);

    [Fact]
    public void ReadsWhatControlsGainedSince()
    {
        var script = Read($"""
            <Image name="i" path="i.png"/><Style name="s" font="title" selectedBackgroundColor="good"/>
            <Checkbox name="c" {At} image="i" checkedImage="i"/>
            <Button name="b" {At} overflow="shorten" centerOffsetX="-4"/><Text name="t" {At} overflow="wrap" style="warning"/>
            <Visual name="v" {At}/>
            """);

        Assert.Equal("i", script.Control("c")!.CheckedImage);
        Assert.Equal((UITextOverflow.Shorten, UITextAlignment.Center, -4f),
            (script.Control("b")!.Overflow!.Value, script.Control("b")!.Alignment, script.Control("b")!.Frame.CenterOffsetX!.Value));
        Assert.Equal(UIFont.Title, script.Styles["s"].Font);
        Assert.Null(script.Visuals[0].Image);
    }

    [Theory]
    [InlineData("VStack", "x='0' y='0' width='5'")]
    [InlineData("Box", "x='0' y='0' width='5' height='5'")]
    [InlineData("Scroll", "x='0' y='0' width='5' height='5'")]
    [InlineData("Form", "")]
    public void NamesAreSharedWithContainers(string element, string attributes) =>
        Refuses("used more than once", $"""<Button name="same" {At}/><{element} name="same" {attributes}/>""");

    [Fact]
    public void AMenusTitleCanBeAString()
    {
        var script = Read("""<String name="file" table="1" index="2"/><Menu name="m" string="file"><MenuItem name="i" string="file"/></Menu>""");
        Assert.Equal("file", script.Menus[0].TitleString);
        Assert.Equal("file", script.Menus[0].Entries[0].TitleString);
        Refuses("isn't declared", """<Menu name="m" string="none"/>""");
        Refuses("needs title", """<Menu name="m"/>""");
    }
}
