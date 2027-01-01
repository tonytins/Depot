using Depot.Interface;
using Depot.Interface.Xml;

namespace Depot.Interface.Tests.Interface;

/// <summary>Scenes, which other documents place, and what one lets them change, as Hudini reads them since 2027-01-01.</summary>
public sealed class UIScriptSceneTests
{
    private const string Box = """x="0" y="0" width="10" height="10" """;

    private static string Window(string body) => $"""<UIScript><Window width="300" height="200"/><String name="hello" table="t" index="0"/>{body}</UIScript>""";

    private static string Scene(string body) => $"""<UIScript><Scene width="92" height="60"/>{body}</UIScript>""";

    private static string Placed(string values = "", string attributes = "") => $"""<Instance name="mail" scene="parts/icon.uix" x="8" y="9" {attributes}>{values}</Instance>""";

    [Fact]
    public void ASceneIsASizeAndWhatItLetsOthersChange()
    {
        var script = UIScript.Parse($"""
            <UIScript>
              <Scene width="92" height="60" minWidth="40" minHeight="20" resizable="true"/>
              <Property name="title" sets="caption.text"/>
              <Text name="caption" {Box}/>
            </UIScript>
            """);

        Assert.Equal(new UIWindow(new UISize(92, 60), new UISize(40, 20), Role: UIWindowRole.Scene), script.Window);
        Assert.Equal([new UIProperty("title", "caption.text", 3)], script.Properties);
        Assert.Equal([new UIIgnoredAttribute("Scene", "resizable", 2)], script.IgnoredAttributes);
    }

    [Fact]
    public void AnInstanceSaysWhichSceneWhereItGoesAndWhatItsGiven()
    {
        var script = UIScript.Parse(Window(Placed("""<Set property="title" value="Mail"/><Set property="tip" string="hello"/><Set property="shown" value="false"/>""", "width=\"50\"")));

        var mail = Assert.Single(script.Instances);
        Assert.Equal(("mail", "parts/icon.uix", false), (mail.Name, mail.Scene, mail.Repeats));
        Assert.Equal(new UIFrame(8, 9, 50, null, null), mail.Frame);
        Assert.Equal([("title", UIText.Literal("Mail")), ("tip", UIText.Reference("hello")), ("shown", UIText.Literal("false"))],
            mail.Values.Select(each => (each.Property, each.Value)));
    }

    [Fact]
    public void AnInstanceGoesWhereverAControlDoes()
    {
        static string One(string name, string place = "") => $"""<Instance name="{name}" scene="s.uix" {place}/>""";
        var script = UIScript.Parse(Window($"""
            <ToolbarItem name="item" title="T" tab="tab"/><Tab name="tab">{One("inTab", "x=\"0\" y=\"0\"")}</Tab>
            <Form name="form">{One("inForm", "x=\"0\" y=\"0\"")}</Form>
            <Scroll name="page" {Box}>{One("onPage", "x=\"0\" y=\"0\"")}</Scroll>
            <VStack name="stack" x="0" y="0" width="10">{One("stacked", "height=\"5\" repeats=\"true\"")}</VStack>
            <Grid name="grid" x="0" y="0" width="20" height="10" cellWidth="10" cellHeight="10" spacing="0"><Button name="b"/>{One("celled", "repeats=\"true\"")}</Grid>
            """));

        Assert.Equal(
            [new UIPlace(Tab: "tab"), new UIPlace(Form: "form"), new UIPlace(Scroll: "page"), new UIPlace(Stack: "stack"), new UIPlace(Grid: "grid")],
            script.Instances.Select(each => each.Place));
        Assert.Equal(new UIFrame(0, 0, 10, 10, null), script.Instances[^1].Frame);
        Assert.Equal(["b", "celled"], script.Control("grid")!.Grid!.Contents);
    }

    public static TheoryData<string, string> Refused() => new()
    {
        { Scene("""<Window width="1" height="1"/>"""), "more than one" },
        { Scene("""<ToolbarItem name="i" title="I"/>"""), "no toolbar items" },
        { Scene("""<TitleField name="t"/>"""), "no title field" },
        { Scene("""<Sidebar name="s" width="9"/><Pane name="p" title="P"/>"""), "sidebar" },
        { Scene("""<Pane name="p" title="P"/>"""), "no panes" },
        { Scene("""<Menu name="m" title="M"/>"""), "menus" },
        { Scene($"""<Form name="f" default="b"><Button name="b" {Box}/></Form>"""), "can't have default" },
        { """<UIScript><Scene width="0" height="60"/></UIScript>""", "positive" },
        { """<UIScript><Scene width="9"/></UIScript>""", "needs height" },

        { Window($"""<Text name="t" {Box}/><Property name="p" sets="t.text"/>"""), "only a <Scene>" },
        { Scene($"""<Text name="t" {Box}/><Property name="p" sets="t.text"/><Property name="p" sets="t.shown"/>"""), "more than once" },
        { Scene($"""<Text name="t" {Box}/><Property name="shown" sets="t.shown"/>"""), "can't be named" },
        { Scene($"""<Text name="t" {Box}/><Property name="a.b" sets="t.shown"/>"""), "can't be named" },
        { Scene($"""<Text name="t" {Box}/><Property name="p" sets="t"/>"""), "isn't something here" },
        { Scene($"""<Text name="t" {Box}/><Property name="p" sets="u.text"/>"""), "isn't something here" },
        { Scene($"""<Text name="t" {Box}/><Property name="p" sets="t.enabled"/>"""), "isn't something here" },
        { Scene($"""<Region name="t" {Box}/><Property name="p" sets="t.style"/>"""), "isn't something here" },
        { Scene($"""<Button name="t" {Box}/><Property name="p" sets="t.value"/>"""), "isn't something here" },
        { Scene($"""<Checkbox name="t" {Box}/><Property name="p" sets="t.image"/>"""), "isn't something here" },

        { Window("""<Instance scene="s.uix" x="0" y="0"/>"""), "needs name" },
        { Window("""<Instance name="i" x="0" y="0"/>"""), "needs scene" },
        { Window("""<Instance name="i" scene="s.uix" y="0"/>"""), "needs x" },
        { Window("""<Instance name="i" scene="" x="0" y="0"/>"""), "named by its path" },
        { Window("""<Instance name="i" scene="/s.uix" x="0" y="0"/>"""), "named by its path" },
        { Window("""<Instance name="i" scene="C:s.uix" x="0" y="0"/>"""), "named by its path" },
        { Window("""<Instance name="i" scene="a\s.uix" x="0" y="0"/>"""), "named by its path" },
        { Window(Placed(attributes: "width=\"-1\"")), "negative" },
        { Window(Placed(attributes: "repeats=\"true\"")), "can't repeat here" },
        { Window(Placed(attributes: "repeats=\"yes\"")), "isn't a valid value" },
        { Window(Placed(attributes: "pane=\"p\"")), "only a control names its pane" },
        { Window(Placed(attributes: "tab=\"p\"")), "inside the <Tab>" },
        { Window(Placed() + Placed()), "more than once" },
        { Window(Placed("""<Text name="t"/>""")), "holds only what it sets" },
        { Window("""<VStack name="v" x="0" y="0" width="9"><Instance name="i" scene="s.uix" x="0"/></VStack>"""), "can't have x" },
        { Window("""<Grid name="g" x="0" y="0" width="9" height="9" cellWidth="9" cellHeight="9"><Instance name="i" scene="s.uix" width="5"/></Grid>"""), "can't have width" },
        { Window("""<Grid name="g" x="0" y="0" width="9" height="9" cellWidth="9" cellHeight="9"><Button name="b"/><Instance name="i" scene="s.uix" repeats="true"/></Grid>"""), "cells fit 1" },

        { Window("""<Set property="p" value="v"/>"""), "inside an <Instance>" },
        { Window(Placed("""<Set value="v"/>""")), "needs property" },
        { Window(Placed("""<Set property="p"/>""")), "needs value" },
        { Window(Placed("""<Set property="p" value="v" string="hello"/>""")), "can't have both" },
        { Window(Placed("""<Set property="p" value="v"/><Set property="p" value="w"/>""")), "more than once" },
        { Window(Placed("""<Set property="title" string="bye"/>""")), "isn't declared" },
        { Window(Placed("""<Set property="shown" value="no"/>""")), "true or false" },
        { Window("""<VStack name="v" x="0" y="0" width="9"><Instance name="i" scene="s.uix" repeats="true"><Set property="rows" value="3"/></Instance></VStack>"""), "only a game" },

        { Window($"""<Text name="a/b" {Box}/>"""), "has a /" },
        { Window("""<Style name="a/b"/>"""), "has a /" },
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public void WhatBreaksARuleIsRefused(string document, string reason) =>
        Assert.Contains(reason, Assert.Throws<UIScriptException>(() => UIScript.Parse(document)).Message);

    [Theory]
    [InlineData("caption.text", "caption")]
    [InlineData("button.selected", "button")]
    [InlineData("pic.image", "pic")]
    [InlineData("box.style", "box")]
    [InlineData("bar.value", "bar")]
    [InlineData("column.shown", "column")]
    [InlineData("form.shown", "form")]
    [InlineData("badge.title", "badge")]                 // only its scene says what it has
    [InlineData("badge.PriceSlider.value", "badge")]     // as a placed .uis file's are
    [InlineData("list.rows", "list")]
    [InlineData("list.enabled", "list")]
    [InlineData("a.b.text", "a.b")]
    [InlineData("list.title", null)]                     // each row has its own
    [InlineData("pic.text", null)]
    [InlineData("badge.", null)]
    [InlineData("badge.a/b", null)]
    [InlineData("caption", null)]
    public void APropertyChangesAPartOfSomethingInTheScene(string sets, string? owner)
    {
        var script = UIScript.Parse(Scene($"""
            <Box name="box" {Box}/><Visual name="pic" {Box}/><Text name="caption" {Box}/><Text name="a" {Box}/><Text name="a.b" {Box}/>
            <ProgressBar name="bar" {Box}/><Form name="form"><Button name="button" {Box}/></Form>
            <VStack name="column" x="0" y="0" width="9"><Instance name="list" scene="s.uix" repeats="true"/></VStack>
            <Instance name="badge" scene="badge.uix" x="0" y="0"/>
            """));

        Assert.Equal(owner, script.OwnerOf(sets));
    }

    [Theory]
    [InlineData("UIScript", "Instance", true)]
    [InlineData("VStack", "Instance", true)]
    [InlineData("Grid", "Instance", true)]
    [InlineData("Instance", "Set", true)]
    [InlineData("Instance", "Button", false)]
    [InlineData("UIScript", "Set", false)]
    [InlineData("VStack", "Set", false)]
    [InlineData("VStack", "Property", false)]
    public void WhatCanGoWhere(string parent, string child, bool can)
    {
        var xml = FlatXml.Parse("""<UIScript><VStack name="v"/><Grid name="g"/><Instance name="i"/></UIScript>""", allowNesting: true);
        var at = parent == "UIScript" ? FlatXmlDocument.RootIndex : xml.Children.ToList().FindIndex(each => each.Name == parent);

        Assert.Equal(can, UIScriptSchema.CanHold(xml, at, child));
    }

    [Fact]
    public void OnlyInAStackOrAGridIsRepeatingOffered()
    {
        var xml = FlatXml.Parse("""<UIScript><Instance name="a"/><VStack name="v"><Instance name="b"/></VStack><Grid name="g"><Instance name="c"/></Grid></UIScript>""", allowNesting: true);
        bool Offers(int element) => UIScriptSchema.For(xml, element).Any(info => info.Name == "repeats");

        Assert.Equal([false, true, true], new[] { 0, 2, 4 }.Select(Offers));
    }

    private static int Named(UIDocument document, string element, string name) =>
        document.Xml!.Children.ToList().FindIndex(each => each.Name == element && each["name"] == name);

    [Fact]
    public void WhatAPropertySetsFollowsItsNewName()
    {
        var text = Scene($"""
            <Property name="title" sets="caption.text"/><Property name="tip" sets="caption.b.text"/><Property name="caption" sets="caption.b.shown"/>
            <Text name="caption" {Box}/><Text name="caption.b" {Box}/><Image name="caption" path="c.png"/>
            """);
        var document = UIDocument.Read(text);

        Assert.Equal(text.Replace("\"caption.text", "\"label.text").Replace("Text name=\"caption\"", "Text name=\"label\""),
            document.Rename(Named(document, "Text", "caption"), "label").Text);
        // A picture's name, and a property's own, are apart from what's in the scene.
        Assert.Equal(text.Replace("Image name=\"caption\"", "Image name=\"art\""), document.Rename(Named(document, "Image", "caption"), "art").Text);
        Assert.Equal(text.Replace("name=\"tip\"", "name=\"hint\""), document.Rename(Named(document, "Property", "tip"), "hint").Text);
        Assert.Equal(text.Replace("Property name=\"caption\"", "Property name=\"words\""), document.Rename(Named(document, "Property", "caption"), "words").Text);
    }

    [Fact]
    public void AnImageAPlacedSceneMayBeGivenKeepsItsName()
    {
        var document = UIDocument.Read(Window("""
            <Image name="mail" path="m.png"/><Image name="true" path="t.png"/><Style name="mail"/>
            <Instance name="i" scene="s.uix" x="0" y="0"><Set property="picture" value="mail"/><Set property="shown" value="true"/></Instance>
            """));

        Assert.Contains("\"picture\"", Assert.Throws<UIScriptException>(() => document.Rename(Named(document, "Image", "mail"), "post")).Message);
        Assert.Throws<UIScriptException>(() => document.Rename(Named(document, "Style", "mail"), "post"));
        Assert.Contains("name=\"yes\"", document.Rename(Named(document, "Image", "true"), "yes").Text);
    }

    [Fact]
    public void RenamingAnImageChangesOnlyTheValuesThatNameIt()
    {
        var document = UIDocument.Read("""
            <UIScript version="1">
              <Window width="300" height="200"/>
              <Image name="mail" path="mail.png"/>
              <Instance name="a" scene="icon.uix" x="0" y="0">
                <Set property="title" value="mail"/>
                <Set property="picture" value="mail"/>
              </Instance>
            </UIScript>
            """);
        var image = document.Xml!.Children.ToList().FindIndex(each => each.Name == "Image");

        var renamed = document.Rename(image, "post", (placed, property) => (placed.Name, property) == ("a", "picture") ? UIPropertyKind.Image : UIPropertyKind.Words);

        Assert.Equal(
            document.Text.Replace("name=\"mail\"", "name=\"post\"", StringComparison.Ordinal)
                .Replace("property=\"picture\" value=\"mail\"", "property=\"picture\" value=\"post\"", StringComparison.Ordinal),
            renamed.Text);
        // A scene that can't say is a reason not to guess.
        Assert.Throws<UIScriptException>(() => document.Rename(image, "post", (_, property) => property == "picture" ? UIPropertyKind.Image : null));
    }

    [Theory]
    [InlineData("""<Text name="a" x="0" y="0" width="9" height="9"/>""", "text style shown")]
    [InlineData("""<Checkbox name="a" x="0" y="0" width="9" height="9"/>""", "text style selected enabled shown")]
    [InlineData("""<Slider name="a" x="0" y="0" width="9" height="9"/>""", "style value enabled shown")]
    [InlineData("""<Instance name="a" scene="b.uix" x="0" y="0"/>""", "shown enabled")]
    [InlineData("""<VStack name="s" x="0" y="0" width="9"><Instance name="a" scene="b.uix" repeats="true"/></VStack>""", "rows shown enabled")]
    public void EveryPartASceneCanOfferIsOneItsPropertiesCanSet(string element, string parts)
    {
        var script = UIDocument.Read($"""<UIScript version="1"><Scene width="99" height="99"/>{element}</UIScript>""").Script!;

        Assert.Equal(parts.Split(' '), script.PartsOf("a"));
        Assert.All(script.PartsOf("a"), part => Assert.Equal(("a", true), (script.OwnerOf($"a.{part}"), UIScript.KindOf(part) is not null)));
    }
}
