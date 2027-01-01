using System.Text;
using Depot.Interface;
using Depot.Interface.Xml;

namespace Depot.Interface.Tests.Interface;

/// <summary>
/// <see cref="UIScriptSchema"/> against the reader: everything it lists is read, and everything shipped documents
/// use that the reader reads is listed.
/// </summary>
public sealed class UIScriptSchemaTests
{
    // Something for every kind of reference to name, a menu for menu items to join, and a sidebar for a pane.
    private const string DeclaredSidebar = """<Sidebar name="side" width="80"/>""";

    private const string Declarations = """
          <Image name="img" path="img.png"/>
          <String name="str" table="t" index="0"/>
          <Style name="s" fontSize="12"/>
          <Menu name="m" title="M"/>
          <MenuItem menu="m" name="mi" title="Item"/>
          <List name="l" x="0" y="0" width="10" height="10"/>
          <VStack name="st" x="0" y="0" width="10"/>
          <Sidebar name="side" width="80"/>
          <Pane name="pn" title="P"/>
        """;

    // Attributes that only read with another, or need a value the usual sample isn't.
    private static readonly Dictionary<string, string> Companions = new(StringComparer.Ordinal)
    {
        ["minWidth"] = """ minHeight="1" """,
        ["minHeight"] = """ minWidth="1" """,
        ["minValue"] = "",

        // Padding is for a box around a stack, which has no place of its own.
        ["padding"] = """ around="st" """,

        // A step fits within the slider's range, which is 0 to 1 without one.
        ["step"] = """ maxValue="10" """,
    };

    private static readonly Dictionary<string, string> Samples = new(StringComparer.Ordinal)
    {
        ["minValue"] = "0",
        ["maxValue"] = "5",
        ["minWidth"] = "1",
        ["minHeight"] = "1",
    };

    public static TheoryData<string, string> EveryAttribute()
    {
        TheoryData<string, string> rows = [];
        foreach (var element in UIScriptSchema.Elements.Order(StringComparer.Ordinal))
        {
            foreach (var attribute in UIScriptSchema.For(element))
                rows.Add(element, attribute.Name);
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(EveryAttribute))]
    public void TheReaderReadsEveryListedAttribute(string element, string attribute)
    {
        var info = UIScriptSchema.Find(element, attribute)!;
        var probe = $"""{attribute}="{Sample(info)}"{Companion(element, attribute)}""";

        var text = element switch
        {
            "UIScript" => $"""<UIScript {(attribute == "requires" ? "" : """requires="menus sidebar shelf panes" """)}{probe}><Window width="300" height="200"/>{Declarations}</UIScript>""",
            "Window" => $"""<UIScript requires="menus sidebar shelf panes"><Window width="300" height="200" {(attribute is "width" or "height" ? "" : probe)}/>{Declarations}</UIScript>""",
            "Panel" => $"""<UIScript requires="menus shelf"><Style name="s"/><Panel {(attribute is "width" ? "" : "width=\"300\" ")}{(attribute is "height" ? "" : "height=\"72\" ")}{(attribute is "edge" ? "" : "edge=\"top\" ")}{probe}/></UIScript>""",
            "Drawer" => $"""<UIScript><Style name="s"/><Drawer {(attribute is "width" ? "" : "width=\"300\" ")}{(attribute is "height" ? "" : "height=\"72\" ")}{(attribute is "edge" ? "" : "edge=\"left\" ")}{probe}/></UIScript>""",
            "Shell" => $"""<UIScript><Style name="s"/><Shell {(attribute is "width" ? "" : "width=\"300\" ")}{(attribute is "height" ? "" : "height=\"72\" ")}{probe}/></UIScript>""",
            "Scene" => $"""<UIScript><Scene {(attribute is "width" ? "" : "width=\"300\" ")}{(attribute is "height" ? "" : "height=\"72\" ")}{probe}/></UIScript>""",
            "Property" => $"""<UIScript><Scene width="300" height="72"/><Text name="t" x="0" y="0" width="1" height="1"/><Property {(attribute == "name" ? "" : """name="p" """)}{(attribute == "sets" ? "sets=\"t.text\"" : "sets=\"t.text\" " + probe)}/></UIScript>""",
            "Set" => $"""<UIScript><Window width="300" height="200"/>{Declarations}<Instance name="i" scene="i.uix" x="0" y="0"><Set {(attribute == "property" ? """value="v" """ : """property="p" """)}{probe}/></Instance></UIScript>""",
            // Only a stack or a grid gives each row a place.
            "Instance" when attribute == "repeats" => $"""<UIScript><Window width="300" height="200"/><VStack name="v" x="0" y="0" width="9"><Instance name="i" scene="i.uix" {probe}/></VStack></UIScript>""",
            // A form's buttons are the ones in it.
            "Form" => $"""<UIScript><Window width="300" height="200"/><Form {(attribute == "name" ? "" : """name="f" """)}{probe}><Button name="b" x="0" y="0" width="1" height="1"/></Form></UIScript>""",
            "StatusItem" => $"""<UIScript><Image name="img" path="img.png"/><StatusItem {(attribute == "name" ? "" : """name="s" """)}{(attribute is "title" or "image" ? "" : """title="t" """)}{probe}/></UIScript>""",
            // A probed sidebar stands in for the declared one, which panes still need. A tab needs exactly one item
            // naming it, so a probed tab gets one, and a probed item's tab is declared.
            _ => $"""<UIScript requires="menus sidebar shelf panes"><Window width="300" height="200"/>{(element == "Sidebar" ? Declarations.Replace(DeclaredSidebar, "", StringComparison.Ordinal) : Declarations)}<{element} {Required(element, attribute)}{probe}/>{TabPartner(element, attribute)}</UIScript>""",
        };

        var script = UIScript.Parse(text);

        Assert.DoesNotContain(script.IgnoredAttributes, ignored => ignored.Element == element && ignored.Attribute == attribute);
    }

    [Theory]
    [MemberData(nameof(UIDocumentTests.Documents), MemberType = typeof(UIDocumentTests))]
    public void EveryAttributeAShippedDocumentUsesIsListedOrSkippedByTheReader(string file)
    {
        var document = Examples.Load(file);
        var ignored = document.Script!.IgnoredAttributes.Select(item => (item.Element, item.Attribute)).ToHashSet();

        foreach (var element in document.Xml!.Children.Prepend(document.Xml.Root))
        {
            foreach (var (attribute, _) in element.Attributes)
            {
                Assert.True(UIScriptSchema.Find(element.Name, attribute) is not null || ignored.Contains((element.Name, attribute)),
                    $"<{element.Name}> {attribute} is read but not listed.");
            }
        }
    }

    [Fact]
    public void EveryElementTheReaderKnowsIsListed()
    {
        Assert.Equal(
            ["Box", "Button", "Checkbox", "Drawer", "Form", "FormattedText", "Grid", "HStack", "Image", "Instance", "List", "Menu", "MenuItem", "MenuSeparator",
                "Pane", "Panel", "Popup", "ProgressBar", "Property", "Region", "Scene", "Scroll", "Set", "Shell", "Sidebar", "Slider", "StatusItem", "String", "Style", "Tab",
                "Text", "TextArea", "TextField", "TitleField", "ToolbarItem", "UIScript", "VStack", "Visual", "Window"],
            UIScriptSchema.Elements.Order(StringComparer.Ordinal));
        Assert.All(UIScriptSchema.Controls, control => Assert.NotNull(UIScriptSchema.Find(control, "x")));
        Assert.Empty(UIScriptSchema.For("Hologram"));
    }

    [Fact]
    public void AControlTakesOnlyWhatItsKindAllows()
    {
        Assert.NotNull(UIScriptSchema.Find("TextField", "placeholder"));
        Assert.Null(UIScriptSchema.Find("Text", "placeholder"));
        Assert.NotNull(UIScriptSchema.Find("Button", "image"));
        Assert.Null(UIScriptSchema.Find("List", "image"));
        Assert.NotNull(UIScriptSchema.Find("List", "selectable"));
        Assert.Null(UIScriptSchema.Find("TextArea", "secure"));
    }

    [Fact]
    public void AControlInAGridTakesNoFrameOrPane()
    {
        var document = FlatXml.Parse("""<UIScript><Grid name="g"><Button name="b"/></Grid></UIScript>""", allowNesting: true);
        var inGrid = UIScriptSchema.For(document, 1).Select(info => info.Name).ToArray();

        Assert.Contains("text", inGrid);
        Assert.Contains("image", inGrid);
        Assert.DoesNotContain("pane", inGrid);
        Assert.All(UIScript.GridPlacedAttributes, attribute => Assert.DoesNotContain(attribute, inGrid));
    }

    [Fact]
    public void WhatsAroundAnElementDecidesWhatItCanSayOfItsPlace()
    {
        const string Text = """
            <UIScript><Window width="300" height="200"/>
              <Button name="free"/>
              <VStack name="stack"><Button name="stacked"/><HStack name="inner"/><Grid name="grid"><Button name="celled"/></Grid></VStack>
              <Scroll name="page"><Form name="form"><Button name="paged"/></Form></Scroll>
              <Box name="own"/><Box name="around" around="stack"/>
            </UIScript>
            """;
        var document = FlatXml.Parse(Text, allowNesting: true);
        string[] Of(string name)
        {
            var at = document.Children.ToList().FindIndex(child => child["name"] == name);
            return [.. UIScriptSchema.For(document, at).Select(info => info.Name)];
        }

        Assert.All(["x", "width", "edgeOffsetBottom", "centerOffsetY", "pane"], attribute => Assert.Contains(attribute, Of("free")));
        Assert.Equal(["width", "height"], Of("stacked").Where(UIScript.GridPlacedAttributes.Contains));
        Assert.Equal(["width"], Of("inner").Where(UIScript.GridPlacedAttributes.Contains));
        Assert.DoesNotContain(Of("celled"), UIScript.GridPlacedAttributes.Contains);
        Assert.Contains("x", Of("paged"));
        Assert.DoesNotContain(Of("paged"), UIScript.PagePlacedAttributes.Contains);
        Assert.DoesNotContain("pane", Of("paged"));
        Assert.Contains("around", Of("own"));
        Assert.DoesNotContain("padding", Of("own"));
        Assert.Contains("padding", Of("around"));
        Assert.DoesNotContain(Of("around"), UIScript.GridPlacedAttributes.Contains);
    }

    [Theory]
    [InlineData("Text", "selectable")]
    [InlineData("Text", "placeholder")]
    [InlineData("List", "image")]
    [InlineData("TextField", "follows")]
    [InlineData("Button", "minValue")]
    public void WhatAKindDoesntTakeIsRefusedByTheReader(string element, string attribute)
    {
        var text = $"""<UIScript><Window width="300" height="200"/>{Declarations}<{element} {Required(element, attribute)}{attribute}="{(attribute == "minValue" ? "0" : attribute is "selectable" or "follows" ? "true" : attribute == "image" ? "img" : "x")}"/></UIScript>""";

        Assert.Throws<UIScriptException>(() => UIScript.Parse(text.Replace("<UIScript>", """<UIScript requires="menus sidebar shelf panes">""", StringComparison.Ordinal)));
    }

    private static string Required(string element, string except)
    {
        StringBuilder written = new();
        foreach (var info in UIScriptSchema.For(element))
        {
            // What goes around a stack takes its place from it.
            if (element == "Box" && except is "around" or "padding" && info.Group == UIAttributeGroup.Frame)
                continue;
            var needed = info.IsRequired || (element is "Box" or "VStack" or "HStack" or "Scroll" or "Visual" && info.Name is "width" or "height")
                || (UIScriptSchema.Controls.Contains(element) && info.Name is "width" or "height")
                || (element is "Menu" or "MenuItem" && except != "string" && info.Name == "title")
                || (element == "Image" && info.Name == "path");
            if (needed && info.Name != except)
                written.Append($"""{info.Name}="{Sample(info)}" """);
        }

        return written.ToString();
    }

    private static string Companion(string element, string attribute) => (element, attribute) switch
    {
        // A checkbox has a picture for each state, or neither.
        ("Checkbox", "image") => """ checkedImage="img" """,
        ("Checkbox", "checkedImage") => """ image="img" """,
        _ => Companions.GetValueOrDefault(attribute, ""),
    };

    // What a probed tab or a probed item's tab needs beside it: the one item that names the tab, or the tab named.
    private static string TabPartner(string element, string attribute) => (element, attribute) switch
    {
        ("Tab", _) => """<ToolbarItem name="ti" title="T" tab="probe"/>""",
        ("ToolbarItem", "tab") => """<Tab name="tb"/>""",
        _ => "",
    };

    private static string Sample(UIAttributeInfo info) => Samples.TryGetValue(info.Name, out var sample) ? sample : info.Kind switch
    {
        UIAttributeKind.Name => "probe",
        UIAttributeKind.Number => "5",
        UIAttributeKind.Integer => "1",
        UIAttributeKind.Boolean => "true",
        UIAttributeKind.Text => "x",
        UIAttributeKind.Choice => info.Choices![0],
        UIAttributeKind.Color => "#FFFFFF",
        UIAttributeKind.FontSize => "12",
        UIAttributeKind.Reference => info.RefersTo switch
        {
            "Style" => "s",
            "String" => "str",
            "Image" => "img",
            "Menu" => "m",
            "Pane" => "pn",
            "Tab" => "tb",
            "Stack" => "st",
            "Button" => "b",
            _ => "l",
        },
        UIAttributeKind.Hotkey => "q",
        UIAttributeKind.Shortcut => "Ctrl+K",
        UIAttributeKind.Features => "menus sidebar shelf panes",
        UIAttributeKind.Path => "p.png",
        _ => throw new ArgumentOutOfRangeException(nameof(info)),
    };
}
