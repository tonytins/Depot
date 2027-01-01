using Depot.Interface.Xml;

namespace Depot.Interface;

/// <summary>What kind of value an attribute takes, so an editor can offer the right field for it.</summary>
public enum UIAttributeKind
{
    /// <summary>A name other elements refer to.</summary>
    Name,

    /// <summary>A number, which may have a fraction.</summary>
    Number,

    /// <summary>A whole number.</summary>
    Integer,

    /// <summary><c>true</c> or <c>false</c>.</summary>
    Boolean,

    /// <summary>Text shown as written.</summary>
    Text,

    /// <summary>One of <see cref="UIAttributeInfo.Choices"/>.</summary>
    Choice,

    /// <summary><c>#RRGGBB</c>, <c>#RRGGBBAA</c>, or a color role such as <c>secondaryText</c>.</summary>
    Color,

    /// <summary>A font size in points, or a size role such as <c>title</c>.</summary>
    FontSize,

    /// <summary>The name of another element, of the kind <see cref="UIAttributeInfo.RefersTo"/> names.</summary>
    Reference,

    /// <summary>One letter or digit, the key that opens a menu or picks an item with Alt.</summary>
    Hotkey,

    /// <summary>A key with Ctrl, Alt, or both, and maybe Shift, such as <c>Ctrl+Shift+S</c>.</summary>
    Shortcut,

    /// <summary>Feature names separated by spaces, such as <c>menus sidebar</c>.</summary>
    Features,

    /// <summary>A file path.</summary>
    Path,
}

/// <summary>Where an attribute belongs in an inspector.</summary>
public enum UIAttributeGroup
{
    /// <summary>What the element is called and how it's found.</summary>
    Identity,

    /// <summary>Where it is and how big.</summary>
    Frame,

    /// <summary>What it says.</summary>
    Text,

    /// <summary>How it looks.</summary>
    Appearance,

    /// <summary>What it does.</summary>
    Behaviour,
}

/// <summary>One attribute an element takes, as <see cref="UIScript"/> reads it.</summary>
/// <param name="Name">The attribute's name, such as <c>width</c>.</param>
/// <param name="Group">Where it belongs in an inspector.</param>
/// <param name="Kind">What kind of value it takes.</param>
/// <param name="IsRequired">Whether every such element must have it.</param>
/// <param name="Choices">The values a <see cref="UIAttributeKind.Choice"/> takes.</param>
/// <param name="RefersTo">
/// For a <see cref="UIAttributeKind.Reference"/>, the element it names, such as <c>Style</c>, <c>String</c>,
/// <c>Image</c>, <c>Menu</c>, <c>Pane</c>, or <c>Tab</c>.
/// </param>
public sealed record UIAttributeInfo(
    string Name,
    UIAttributeGroup Group,
    UIAttributeKind Kind,
    bool IsRequired = false,
    IReadOnlyList<string>? Choices = null,
    string? RefersTo = null);

/// <summary>Who decides where something goes, and so what it can say about its place.</summary>
public enum UIPlacement
{
    /// <summary>It says for itself, against the window's edges.</summary>
    Free,

    /// <summary>It says for itself, on a scrolling page, which has no bottom to measure from.</summary>
    OnPage,

    /// <summary>Its stack places it, and it can ask for a size.</summary>
    InStack,

    /// <summary>Its grid places it, in a cell it fills.</summary>
    InGrid,

    /// <summary>It's a box, and the stack it's around gives it its place and size.</summary>
    AroundStack,
}

/// <summary>
/// Which attributes each UIScript element takes, as <see cref="UIScript"/> reads them, so an editor can offer every
/// attribute an element can have and nothing it can't. A control takes only what its kind allows, such as a placeholder
/// on a text field, and what's around something decides part of its place for it, as <see cref="UIPlacement"/> says.
/// </summary>
/// <remarks>
/// It's the spec as Hudini keeps it (<c>docs/uiscript/UIX.md</c>), as of Hudini <c>ddcab22</c>, which reads all of
/// it but submenus. Tests check it against the reader and every shipped document, so the two can't drift apart.
/// </remarks>
public static class UIScriptSchema
{
    /// <summary>
    /// The elements Depot doesn't design yet: menus and status items. Hudini reads them, but for submenus, and a
    /// document with one opens as text only, so the designer never writes around what it can't show.
    /// </summary>
    public static IReadOnlySet<string> NotDesigned { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "Menu", "MenuItem", "MenuSeparator", "StatusItem",
    };

    /// <summary>Refuses a document with an element Depot doesn't design yet, naming the first and its line.</summary>
    /// <exception cref="UIScriptException">The document has one of <see cref="NotDesigned"/>.</exception>
    public static void CheckDesignable(FlatXmlDocument xml)
    {
        ArgumentNullException.ThrowIfNull(xml);
        foreach (var element in xml.Children)
        {
            if (NotDesigned.Contains(element.Name))
                throw new UIScriptException(
                    $"<{element.Name}> is part of UIScript, but Depot doesn't design menus or status items yet, so this document is edited as text.",
                    element.Line);
        }
    }

    private static readonly string[] Alignments = ["left", "center", "right"];

    private static readonly UIAttributeInfo[] Frame =
    [
        new("x", UIAttributeGroup.Frame, UIAttributeKind.Number, IsRequired: true),
        new("y", UIAttributeGroup.Frame, UIAttributeKind.Number, IsRequired: true),
        new("width", UIAttributeGroup.Frame, UIAttributeKind.Number),
        new("height", UIAttributeGroup.Frame, UIAttributeKind.Number),
        new("edgeOffsetLeft", UIAttributeGroup.Frame, UIAttributeKind.Number),
        new("edgeOffsetRight", UIAttributeGroup.Frame, UIAttributeKind.Number),
        new("edgeOffsetTop", UIAttributeGroup.Frame, UIAttributeKind.Number),
        new("edgeOffsetBottom", UIAttributeGroup.Frame, UIAttributeKind.Number),
        new("centerOffsetX", UIAttributeGroup.Frame, UIAttributeKind.Number),
        new("centerOffsetY", UIAttributeGroup.Frame, UIAttributeKind.Number),
    ];

    // The size of what takes the place of a window, and its background.
    private static readonly UIAttributeInfo[] RootSize =
    [
        new("width", UIAttributeGroup.Frame, UIAttributeKind.Number, IsRequired: true),
        new("height", UIAttributeGroup.Frame, UIAttributeKind.Number, IsRequired: true),
        new("minWidth", UIAttributeGroup.Frame, UIAttributeKind.Number),
        new("minHeight", UIAttributeGroup.Frame, UIAttributeKind.Number),
    ];

    private static readonly UIAttributeInfo RootStyle =
        new("style", UIAttributeGroup.Appearance, UIAttributeKind.Reference, RefersTo: "Style");

    // A stack is as tall as what's in it, so it takes no height.
    private static readonly UIAttributeInfo[] Stack =
    [
        new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
        .. Frame.Where(info => info.Name != "height"),
        new("spacing", UIAttributeGroup.Appearance, UIAttributeKind.Number),
    ];

    private static readonly UIAttributeInfo[] Placeholder =
    [
        new("placeholder", UIAttributeGroup.Text, UIAttributeKind.Text),
        new("placeholderString", UIAttributeGroup.Text, UIAttributeKind.Reference, RefersTo: "String"),
    ];

    private static readonly UIAttributeInfo[] Control =
    [
        new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
        new("legacyID", UIAttributeGroup.Identity, UIAttributeKind.Integer),
        .. Frame,
        new("text", UIAttributeGroup.Text, UIAttributeKind.Text),
        new("string", UIAttributeGroup.Text, UIAttributeKind.Reference, RefersTo: "String"),
        new("alignment", UIAttributeGroup.Text, UIAttributeKind.Choice, Choices: Alignments),
        new("style", UIAttributeGroup.Appearance, UIAttributeKind.Reference, RefersTo: "Style"),
        new("tooltip", UIAttributeGroup.Behaviour, UIAttributeKind.Reference, RefersTo: "String"),
        new("pane", UIAttributeGroup.Behaviour, UIAttributeKind.Reference, RefersTo: "Pane"),
    ];

    private static readonly UIAttributeInfo Overflow =
        new("overflow", UIAttributeGroup.Text, UIAttributeKind.Choice, Choices: ["wrap", "shorten"]);

    private static readonly UIAttributeInfo[] TextEntry =
    [
        .. Placeholder,
        new("maximumLength", UIAttributeGroup.Behaviour, UIAttributeKind.Integer),
        new("readOnly", UIAttributeGroup.Behaviour, UIAttributeKind.Boolean),
    ];

    private static readonly UIAttributeInfo[] Range =
    [
        new("minValue", UIAttributeGroup.Behaviour, UIAttributeKind.Number),
        new("maxValue", UIAttributeGroup.Behaviour, UIAttributeKind.Number),
    ];

    private static readonly UIAttributeInfo[] Colors = [.. StyleColors("", UIAttributeGroup.Appearance), .. StyleColors("dark", UIAttributeGroup.Appearance)];

    private static readonly Dictionary<string, UIAttributeInfo[]> Attributes = new(StringComparer.Ordinal)
    {
        ["UIScript"] =
        [
            new("version", UIAttributeGroup.Identity, UIAttributeKind.Integer),
            new("requires", UIAttributeGroup.Identity, UIAttributeKind.Features),
        ],
        ["Window"] = [.. RootSize, new("resizable", UIAttributeGroup.Behaviour, UIAttributeKind.Boolean)],
        ["Panel"] =
        [
            .. RootSize,
            new("edge", UIAttributeGroup.Frame, UIAttributeKind.Choice, IsRequired: true, Choices: ["top", "bottom"]),
            RootStyle,
        ],
        ["Drawer"] =
        [
            .. RootSize,
            new("edge", UIAttributeGroup.Frame, UIAttributeKind.Choice, IsRequired: true, Choices: ["left", "right"]),
            RootStyle,
        ],
        ["Scene"] = RootSize,
        ["Shell"] = [.. RootSize, RootStyle, new("modal", UIAttributeGroup.Behaviour, UIAttributeKind.Boolean)],
        ["StatusItem"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("title", UIAttributeGroup.Text, UIAttributeKind.Text),
            new("image", UIAttributeGroup.Appearance, UIAttributeKind.Reference, RefersTo: "Image"),
        ],
        ["Image"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("path", UIAttributeGroup.Appearance, UIAttributeKind.Path),
            new("assetID", UIAttributeGroup.Identity, UIAttributeKind.Text),
            new("stateCount", UIAttributeGroup.Appearance, UIAttributeKind.Choice, Choices: ["1", "4", "6"]),
        ],
        ["String"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("table", UIAttributeGroup.Text, UIAttributeKind.Text, IsRequired: true),
            new("index", UIAttributeGroup.Text, UIAttributeKind.Integer, IsRequired: true),
        ],
        ["Style"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("fontSize", UIAttributeGroup.Text, UIAttributeKind.FontSize),
            new("font", UIAttributeGroup.Text, UIAttributeKind.Choice, Choices: ["interface", "monospace", "title"]),
            .. Colors,
        ],
        ["Visual"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("image", UIAttributeGroup.Appearance, UIAttributeKind.Reference, RefersTo: "Image"),
            .. Frame,
        ],
        ["Box"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            .. Frame,
            new("around", UIAttributeGroup.Frame, UIAttributeKind.Reference, RefersTo: "Stack"),
            new("padding", UIAttributeGroup.Frame, UIAttributeKind.Number),
            new("style", UIAttributeGroup.Appearance, UIAttributeKind.Reference, RefersTo: "Style"),
        ],
        ["VStack"] = Stack,
        ["HStack"] =
        [
            .. Stack,
            new("align", UIAttributeGroup.Appearance, UIAttributeKind.Choice, Choices: ["top", "center", "bottom"]),
        ],
        ["Scroll"] = [new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true), .. Frame],
        ["Form"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("submit", UIAttributeGroup.Behaviour, UIAttributeKind.Reference, RefersTo: "Button"),
            new("default", UIAttributeGroup.Behaviour, UIAttributeKind.Reference, RefersTo: "Button"),
            new("cancel", UIAttributeGroup.Behaviour, UIAttributeKind.Reference, RefersTo: "Button"),
            new("clears", UIAttributeGroup.Behaviour, UIAttributeKind.Boolean),
        ],
        ["Instance"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("scene", UIAttributeGroup.Identity, UIAttributeKind.Path, IsRequired: true),
            .. Frame,
            new("repeats", UIAttributeGroup.Behaviour, UIAttributeKind.Boolean),
        ],
        ["Set"] =
        [
            new("property", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("value", UIAttributeGroup.Text, UIAttributeKind.Text),
            new("string", UIAttributeGroup.Text, UIAttributeKind.Reference, RefersTo: "String"),
        ],
        ["Property"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("sets", UIAttributeGroup.Behaviour, UIAttributeKind.Text, IsRequired: true),
        ],
        ["Menu"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("title", UIAttributeGroup.Text, UIAttributeKind.Text),
            new("string", UIAttributeGroup.Text, UIAttributeKind.Reference, RefersTo: "String"),
            new("hotkey", UIAttributeGroup.Behaviour, UIAttributeKind.Hotkey),
            new("role", UIAttributeGroup.Behaviour, UIAttributeKind.Choice, Choices: ["file", "edit", "view", "help"]),
        ],
        ["MenuItem"] =
        [
            new("menu", UIAttributeGroup.Identity, UIAttributeKind.Reference, IsRequired: true, RefersTo: "Menu"),
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("title", UIAttributeGroup.Text, UIAttributeKind.Text),
            new("string", UIAttributeGroup.Text, UIAttributeKind.Reference, RefersTo: "String"),
            new("hotkey", UIAttributeGroup.Behaviour, UIAttributeKind.Hotkey),
            new("shortcut", UIAttributeGroup.Behaviour, UIAttributeKind.Shortcut),
        ],
        ["MenuSeparator"] =
        [
            new("menu", UIAttributeGroup.Identity, UIAttributeKind.Reference, IsRequired: true, RefersTo: "Menu"),
        ],
        ["ToolbarItem"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("title", UIAttributeGroup.Text, UIAttributeKind.Text, IsRequired: true),
            new("tab", UIAttributeGroup.Behaviour, UIAttributeKind.Reference, RefersTo: "Tab"),
        ],
        ["TitleField"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("placeholder", UIAttributeGroup.Text, UIAttributeKind.Text),
        ],
        ["Sidebar"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("width", UIAttributeGroup.Frame, UIAttributeKind.Number, IsRequired: true),
        ],
        ["Pane"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
            new("title", UIAttributeGroup.Text, UIAttributeKind.Text, IsRequired: true),
        ],
        ["Tab"] =
        [
            new("name", UIAttributeGroup.Identity, UIAttributeKind.Name, IsRequired: true),
        ],
        ["Text"] = [.. Control, Overflow],
        ["FormattedText"] = [.. Control, Overflow],
        ["Region"] = Control,
        ["Button"] =
        [
            .. Control,
            Overflow with { Choices = ["shorten"] },
            new("image", UIAttributeGroup.Appearance, UIAttributeKind.Reference, RefersTo: "Image"),
        ],
        ["Checkbox"] =
        [
            .. Control,
            new("image", UIAttributeGroup.Appearance, UIAttributeKind.Reference, RefersTo: "Image"),
            new("checkedImage", UIAttributeGroup.Appearance, UIAttributeKind.Reference, RefersTo: "Image"),
        ],
        ["Popup"] = [.. Control, .. Placeholder],
        ["TextField"] = [.. Control, .. TextEntry, new("secure", UIAttributeGroup.Behaviour, UIAttributeKind.Boolean)],
        ["TextArea"] = [.. Control, .. TextEntry, new("follows", UIAttributeGroup.Behaviour, UIAttributeKind.Boolean)],
        ["List"] = [.. Control, new("selectable", UIAttributeGroup.Behaviour, UIAttributeKind.Boolean)],
        ["ProgressBar"] = [.. Control, .. Range],
        ["Slider"] = [.. Control, .. Range, new("step", UIAttributeGroup.Behaviour, UIAttributeKind.Number)],
        ["Grid"] =
        [
            .. Control,
            new("cellWidth", UIAttributeGroup.Appearance, UIAttributeKind.Number, IsRequired: true),
            new("cellHeight", UIAttributeGroup.Appearance, UIAttributeKind.Number, IsRequired: true),
            new("spacing", UIAttributeGroup.Appearance, UIAttributeKind.Number),
        ],
    };

    /// <summary>The elements UIScript reads, the root <c>UIScript</c> among them.</summary>
    public static IReadOnlyCollection<string> Elements => Attributes.Keys;

    /// <summary>The controls: the elements drawn in the window, which take a frame, text, and a style.</summary>
    public static IReadOnlyList<string> Controls { get; } =
        ["Text", "FormattedText", "Button", "Checkbox", "Popup", "TextField", "TextArea", "List", "ProgressBar", "Slider", "Region", "Grid"];

    /// <summary>
    /// The elements that hold others and lay them out, or stand behind them. None is a control, and only a box is drawn.
    /// </summary>
    public static IReadOnlyList<string> Layout { get; } = ["VStack", "HStack", "Box", "Scroll", "Form"];

    /// <summary>The elements that say what a document is, one to each.</summary>
    public static IReadOnlyList<string> Roots { get; } = ["Window", "Panel", "Drawer", "Shell", "Scene"];

    /// <summary>The attributes <paramref name="element"/> takes, in the order an inspector shows them; none for an element UIScript doesn't read.</summary>
    public static IReadOnlyList<UIAttributeInfo> For(string element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return Attributes.TryGetValue(element, out var attributes) ? attributes : [];
    }

    /// <summary>Who places the element at <paramref name="element"/>, from what's around it.</summary>
    public static UIPlacement PlacementOf(FlatXmlDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        var children = document.Children;
        if (children[element] is { Name: "Box" } box && box["around"] is not null)
            return UIPlacement.AroundStack;

        return PlacementInside(document, children[element].Parent);
    }

    /// <summary>Who places what's directly inside <paramref name="parent"/>, or inside the document for the root.</summary>
    public static UIPlacement PlacementInside(FlatXmlDocument document, int parent)
    {
        ArgumentNullException.ThrowIfNull(document);
        var children = document.Children;

        // A form has no place of its own, so what's in one is placed by what's around the form.
        for (var at = parent; at != FlatXmlDocument.RootIndex; at = children[at].Parent)
        {
            switch (children[at].Name)
            {
                case "Grid":
                    return UIPlacement.InGrid;
                case "VStack" or "HStack":
                    return UIPlacement.InStack;
                case "Scroll":
                    return UIPlacement.OnPage;
            }
        }

        return UIPlacement.Free;
    }

    /// <summary>The attributes something placed by <paramref name="placement"/> can't have, since they're decided for it.</summary>
    public static IReadOnlyList<string> DecidedBy(UIPlacement placement) => placement switch
    {
        UIPlacement.InGrid or UIPlacement.AroundStack => UIScript.GridPlacedAttributes,
        UIPlacement.InStack => UIScript.StackPlacedAttributes,
        UIPlacement.OnPage => UIScript.PagePlacedAttributes,
        _ => [],
    };

    /// <summary>
    /// Whether a <paramref name="child"/> can go in <paramref name="parent"/>, by what each is and what's around the
    /// parent. How many it already holds isn't looked at, so a full grid still says it can.
    /// </summary>
    public static bool CanHold(FlatXmlDocument document, int parent, string child)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(child);
        if (parent == FlatXmlDocument.RootIndex)
            return Attributes.ContainsKey(child) && child != "Set";

        string? form = null, page = null;
        for (var at = parent; at != FlatXmlDocument.RootIndex; at = document.Children[at].Parent)
        {
            if (document.Children[at].Name == "Form")
                form ??= document.Children[at]["name"] ?? "";
            else if (document.Children[at].Name == "Scroll")
                page ??= document.Children[at]["name"] ?? "";
        }

        return UIScript.WhyNotIn(document.Children[parent].Name, child, new UIPlace(Form: form, Scroll: page)) is null;
    }

    /// <summary>
    /// The attributes the element at <paramref name="element"/> takes where it is: its kind's, but for the parts of its
    /// place that are decided for it, <c>pane</c> only on a control directly in the document, and <c>repeats</c> only in a
    /// stack or a grid.
    /// </summary>
    public static IReadOnlyList<UIAttributeInfo> For(FlatXmlDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        var placement = PlacementOf(document, element);
        var decided = DecidedBy(placement);
        var child = document.Children[element];
        var isInside = child.Parent != FlatXmlDocument.RootIndex;
        return
        [
            .. For(child.Name).Where(info => !decided.Contains(info.Name)
                && !(info.Name == "pane" && isInside)
                && !(info.Name == "repeats" && placement is not (UIPlacement.InStack or UIPlacement.InGrid))
                && !(info.Name == "padding" && child["around"] is null)),
        ];
    }

    /// <summary>One attribute of <paramref name="element"/>, or <see langword="null"/> when it doesn't take it.</summary>
    public static UIAttributeInfo? Find(string element, string attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        foreach (var info in For(element))
        {
            if (info.Name == attribute)
                return info;
        }

        return null;
    }

    private static IEnumerable<UIAttributeInfo> StyleColors(string prefix, UIAttributeGroup group)
    {
        foreach (var color in (string[])["textColor", "selectedTextColor", "highlightedTextColor", "disabledTextColor", "backgroundColor", "selectedBackgroundColor", "borderColor", "fillColor"])
        {
            var name = prefix.Length == 0 ? color : prefix + char.ToUpperInvariant(color[0]) + color[1..];
            yield return new UIAttributeInfo(name, group, UIAttributeKind.Color);
        }
    }
}
