using System.Globalization;
using Depot.Interface.Xml;

namespace Depot.Interface;

/// <summary>The kinds of control a UIScript document can hold.</summary>
public enum UIControlType
{
    Text,
    FormattedText,
    Button,

    /// <summary>A box that's checked or not, with a label beside it.</summary>
    Checkbox,

    /// <summary>A button that opens a list to choose one thing from, which the host fills.</summary>
    Popup,
    TextField,

    /// <summary>A multi-line text entry: Enter adds a line, and its text wraps and scrolls.</summary>
    TextArea,
    List,
    ProgressBar,

    /// <summary>
    /// A track and a thumb for choosing a number from its range, snapping to its <see cref="UIControl.Step"/> when it
    /// has one. It runs along its longer side. It chooses a value only; nothing scrolls by a slider.
    /// </summary>
    Slider,
    Region,

    /// <summary>
    /// Controls in cells of one size, in rows that wrap to its width, such as a palette of tools. It draws nothing of
    /// its own and doesn't scroll; its controls draw and report events as they do anywhere else.
    /// </summary>
    Grid,
}

/// <summary>A grid's cells and the controls in them.</summary>
/// <param name="CellWidth">Each cell's width, which its control fills.</param>
/// <param name="CellHeight">Each cell's height.</param>
/// <param name="Spacing">The room between cells, across and down.</param>
/// <param name="Contents">The names of the controls it holds, in document order, which is the order of their cells.</param>
public sealed record UIGridLayout(float CellWidth, float CellHeight, float Spacing, IReadOnlyList<string> Contents)
{
    /// <summary>The room between cells when a document leaves out <c>spacing</c>.</summary>
    public const float DefaultSpacing = 8;

    /// <summary>
    /// How many cells fit in a grid of this size: as many columns as fit across, in as many rows as fit down, as
    /// Hudini counts them.
    /// </summary>
    public int Capacity(float width, float height)
    {
        var columns = width >= CellWidth ? (int)((width + Spacing) / (CellWidth + Spacing)) : 0;
        var rows = height >= CellHeight ? (int)((height + Spacing) / (CellHeight + Spacing)) : 0;
        return columns * rows;
    }
}

/// <summary>What a window is to the desktop.</summary>
public enum UIWindowRole
{
    /// <summary>An ordinary window, with a title bar, that can be moved and focused.</summary>
    Window,

    /// <summary>
    /// A panel pinned to an edge of the screen, such as the dock or the menu bar: no title bar, not moved or focused,
    /// kept above ordinary windows, which the desktop keeps clear of it.
    /// </summary>
    Panel,

    /// <summary>A panel that slides in from the left or right of the screen, over the game.</summary>
    Drawer,

    /// <summary>An interface that takes the whole screen, under every window, such as a main menu.</summary>
    Shell,

    /// <summary>
    /// A part of an interface, which other documents place: a size and what's in it, with no place on the screen.
    /// </summary>
    Scene,

    /// <summary>
    /// An item in the menu bar, as a menu extra is: its title or image in the bar, pressed as a button. See
    /// <see cref="UIStatusItem"/>.
    /// </summary>
    StatusItem,
}

/// <summary>
/// A status item: an app's item in the menu bar, a button. Its document holds no menus, controls, or visuals.
/// </summary>
/// <param name="Title">The text the bar shows, or <see langword="null"/> for its image alone.</param>
/// <param name="Image">An <c>&lt;Image&gt;</c> by name, a symbol the bar draws in its text color, or <see langword="null"/>.</param>
public sealed record UIStatusItem(string Name, string? Title, string? Image, int Line);

/// <summary>The edge of the screen a panel, at the top or bottom, or a drawer, at the left or right, is against.</summary>
public enum UIEdge
{
    Top,
    Bottom,
    Left,
    Right,
}

/// <summary>What happens to text too long for its control.</summary>
public enum UITextOverflow
{
    /// <summary>It goes on to another line.</summary>
    Wrap,

    /// <summary>It stays on one line and ends in an ellipsis.</summary>
    Shorten,
}

/// <summary>How text sits in its control.</summary>
public enum UITextAlignment
{
    Left,
    Center,
    Right,
}

/// <summary>
/// The kind of typeface a style asks for. The host picks the font itself; VentureOS uses Open Sans and Fira Code.
/// </summary>
public enum UIFont
{
    /// <summary>The host's interface font, which text uses without a style saying otherwise.</summary>
    Interface,

    /// <summary>A fixed-width font, for code and a terminal.</summary>
    Monospace,

    /// <summary>The host's font for headings.</summary>
    Title,
}

/// <summary>A size in pixels.</summary>
public readonly record struct UISize(float Width, float Height);

/// <summary>A color, as red, green, blue, and alpha from 0 to 255.</summary>
public readonly record struct UIColor(byte Red, byte Green, byte Blue, byte Alpha = 255);

/// <summary>Distances from the window's edges, which replace a position on their axis.</summary>
public sealed record UIEdgeOffsets(float? Left, float? Right, float? Top, float? Bottom);

/// <summary>
/// Where something sits in the window. A size can be left out where an image or a stack provides it. A center offset
/// replaces the position on its axis, as an edge offset does, and measures from the window's middle.
/// </summary>
public sealed record UIFrame(
    float X, float Y, float? Width, float? Height, UIEdgeOffsets? EdgeOffsets,
    float? CenterOffsetX = null, float? CenterOffsetY = null);

/// <summary>
/// The interface's size, the smallest size it lays out at, and whether the desktop lets people resize it. A reader
/// that skips <c>resizable</c> shows a fixed window that still lays out correctly, so it isn't a required feature.
/// <para>A document written with <c>&lt;Panel&gt;</c> in place of <c>&lt;Window&gt;</c> reads as one of these with
/// <see cref="Role"/> <see cref="UIWindowRole.Panel"/> and an <see cref="Edge"/>, so the desktop treats both alike.
/// A reader without panels refuses the unknown element rather than showing a dock as an ordinary window. Drawers and
/// shells read as one the same way.</para>
/// </summary>
/// <param name="Style">The <c>&lt;Style&gt;</c> of a panel's, drawer's, or shell's background, or <see langword="null"/>.</param>
/// <param name="IsModal">Whether the game waits for a shell.</param>
public sealed record UIWindow(
    UISize Size,
    UISize? MinimumSize,
    bool IsResizable = false,
    UIWindowRole Role = UIWindowRole.Window,
    UIEdge? Edge = null,
    string? Style = null,
    bool IsModal = false);

/// <summary>An image the host loads, by path, asset ID, or both, with 1, 4, or 6 equal-width states.</summary>
public sealed record UIImageResource(string Name, string? Path, string? AssetId, int StateCount);

/// <summary>Localized text the host supplies, by table and index.</summary>
public sealed record UIStringResource(string Name, string Table, int Index);

/// <summary>
/// What a color in a style is for, which the host resolves against its palette, so the style follows light, dark,
/// and accent changes: the way an app says "quieter text" rather than which grey.
/// </summary>
public enum UIColorRole
{
    /// <summary><c>text</c>: ordinary text.</summary>
    Text,

    /// <summary><c>secondaryText</c>: quieter text, such as a status line or a placeholder.</summary>
    SecondaryText,

    /// <summary><c>disabledText</c>: text on something turned off.</summary>
    DisabledText,

    /// <summary><c>highlightedText</c>: text on the accent color.</summary>
    HighlightedText,

    /// <summary><c>accent</c>: the accent color, for focus, selection marks, and fills.</summary>
    Accent,

    /// <summary><c>panel</c>: a window's background.</summary>
    Panel,

    /// <summary><c>inputBackground</c>: the inside of text fields and lists.</summary>
    InputBackground,

    /// <summary><c>border</c>: lines around controls.</summary>
    Border,

    /// <summary><c>selection</c>: a selected item's background.</summary>
    Selection,

    /// <summary><c>good</c>: something going well.</summary>
    Good,

    /// <summary><c>warning</c>: something to look at.</summary>
    Warning,
}

/// <summary>A color in a style: one written as <c>#RRGGBB</c> or <c>#RRGGBBAA</c>, or a role.</summary>
public readonly record struct UIStyleColor(UIColor Color, UIColorRole? Role)
{
    /// <summary>A color written in the document, the same in every palette unless a <c>dark</c> twin replaces it.</summary>
    public static UIStyleColor Literal(UIColor color) => new(color, null);

    /// <summary>A color the host resolves against its palette.</summary>
    public static UIStyleColor FromRole(UIColorRole role) => new(default, role);
}

/// <summary>
/// A style's colors, each left out when it doesn't set one: text, text on a held button, text on a button under the
/// pointer, text on a disabled control, background, background when held or selected, border, and fill.
/// </summary>
public sealed record UIStyleColors(
    UIStyleColor? Text,
    UIStyleColor? SelectedText,
    UIStyleColor? HighlightedText,
    UIStyleColor? DisabledText,
    UIStyleColor? Background,
    UIStyleColor? SelectedBackground,
    UIStyleColor? Border,
    UIStyleColor? Fill)
{
    /// <summary>No colors set.</summary>
    public static UIStyleColors None { get; } = new(null, null, null, null, null, null, null, null);
}

/// <summary>What a text size is for, which the host turns into points: the way an app says "a title".</summary>
public enum UIFontSizeRole
{
    /// <summary><c>caption</c>: small print.</summary>
    Caption,

    /// <summary><c>body</c>: ordinary text, the size controls use without a style.</summary>
    Body,

    /// <summary><c>title</c>: a heading.</summary>
    Title,

    /// <summary><c>largeTitle</c>: a large heading, such as a dialog's.</summary>
    LargeTitle,
}

/// <summary>A text size in a style: points written in the document, or a role.</summary>
public readonly record struct UIStyleSize(int Size, UIFontSizeRole? Role)
{
    /// <summary>A size in points.</summary>
    public static UIStyleSize Points(int points) => new(points, null);

    /// <summary>A size the host turns into points.</summary>
    public static UIStyleSize FromRole(UIFontSizeRole role) => new(0, role);
}

/// <summary>
/// A named set of visual properties that controls refer to. <see cref="Colors"/> are its colors; <see cref="Dark"/>
/// holds the <c>dark</c> twins, which replace them on a dark palette where they're set.
/// </summary>
public sealed record UIStyle(
    string Name,
    UIStyleColors Colors,
    UIStyleColors Dark,
    UIStyleSize? FontSize,
    UIFont? Font = null);

/// <summary>Text that's either written in the document or names a <c>&lt;String&gt;</c>.</summary>
public sealed record UIText(string Value, bool IsReference)
{
    /// <summary>Text written in the document.</summary>
    public static UIText Literal(string value) => new(value, false);

    /// <summary>The name of a <c>&lt;String&gt;</c> resource.</summary>
    public static UIText Reference(string name) => new(name, true);
}

/// <summary>A decorative image, or room for one the host gives it.</summary>
/// <param name="Image">The image, by name, or <see langword="null"/> for one the host draws.</param>
public sealed record UIVisual(string Name, string? Image, UIFrame Frame, int Line, UIPlace Place)
{
    /// <summary>The pane it shows with, or <see langword="null"/>.</summary>
    public string? Pane => Place.Pane;

    /// <summary>The tab it shows with, or <see langword="null"/>.</summary>
    public string? Tab => Place.Tab;
}

/// <summary>
/// A control, with every attribute any control can take; those that don't apply are unset. One in a grid fills its
/// cell: its <see cref="Frame"/> is the cell's size at 0, 0. One in a stack is at 0, 0 too, with the size it asks for.
/// </summary>
public sealed record UIControl(
    string Name,
    UIControlType Type,
    UIFrame Frame,
    int Line,
    UIPlace Place,
    int? LegacyId = null,
    string? Style = null,
    UIText? Text = null,
    UIText? Placeholder = null,
    string? Image = null,
    string? CheckedImage = null,
    string? Tooltip = null,
    int? MaximumLength = null,
    bool IsReadOnly = false,
    bool IsSecure = false,
    bool IsSelectable = false,
    UITextAlignment Alignment = UITextAlignment.Left,
    UITextOverflow? Overflow = null,
    (float Minimum, float Maximum)? ValueRange = null,
    float? Step = null,
    bool Follows = false,
    UIGridLayout? Grid = null)
{
    /// <summary>The pane it shows with, or <see langword="null"/>.</summary>
    public string? Pane => Place.Pane;

    /// <summary>The tab it shows with, or <see langword="null"/>.</summary>
    public string? Tab => Place.Tab;

    /// <summary>The grid it's in, or <see langword="null"/>.</summary>
    public string? InGrid => Place.Grid;
}

/// <summary>
/// Which of the desktop's standard menus a document's menu adds to, so a host can merge it rather than show two
/// File menus.
/// </summary>
public enum UIMenuRole
{
    /// <summary><c>file</c>: the File menu.</summary>
    File,

    /// <summary><c>edit</c>: the Edit menu.</summary>
    Edit,

    /// <summary><c>view</c>: the View menu.</summary>
    View,

    /// <summary><c>help</c>: the Help menu.</summary>
    Help,
}

/// <summary>
/// A drop-down menu in the global menu bar, or a submenu inside one. A title from a <c>&lt;String&gt;</c> is its
/// <see cref="TitleString"/>, and <see cref="Title"/> is empty. <see cref="Role"/> is the standard menu it
/// adds to, when it says; a role this reader doesn't know is skipped, so the menu shows as the document's own. A
/// submenu has no role.
/// </summary>
public sealed record UIMenu(
    string Name, string Title, char? Hotkey, IReadOnlyList<UIMenuEntry> Entries, int Line, UIMenuRole? Role = null,
    string? TitleString = null)
{
    /// <summary>
    /// Every entry in the menu and, after each submenu's entry, everything in that submenu, however deep: what's
    /// disabled, checked, or named, and every shortcut, is found among these.
    /// </summary>
    public IReadOnlyList<UIMenuEntry> AllEntries()
    {
        List<UIMenuEntry> all = [];
        Collect(this, all);
        return all;

        static void Collect(UIMenu menu, List<UIMenuEntry> into)
        {
            foreach (var entry in menu.Entries)
            {
                into.Add(entry);
                if (entry.Submenu is { } submenu)
                    Collect(submenu, into);
            }
        }
    }
}

/// <summary>
/// An item, a separator, or a submenu's entry in a <see cref="UIMenu"/>. A separator has no name; a submenu's entry
/// has the submenu's name, title, and hotkey, and no shortcut. A title is as a <see cref="UIMenu"/>'s.
/// </summary>
public sealed record UIMenuEntry(string? Name, string? Title, char? Hotkey, UIShortcut? Shortcut, int Line, UIMenu? Submenu = null,
    string? TitleString = null)
{
    /// <summary>Whether it's a separator line rather than an item.</summary>
    public bool IsSeparator => Name is null;

    /// <summary>Whether it opens <see cref="Submenu"/> rather than being chosen.</summary>
    public bool IsSubmenu => Submenu is not null;
}

/// <summary>A key combination that chooses a menu item from anywhere, such as Ctrl+N.</summary>
public sealed record UIShortcut(bool Control, bool Shift, bool Alt, char Key)
{
    public override string ToString() =>
        $"{(Control ? "Ctrl+" : "")}{(Alt ? "Alt+" : "")}{(Shift ? "Shift+" : "")}{Key}";
}

/// <summary>
/// A button in the window's unified title bar, such as Add, or a tab when one is shown as selected. The host draws
/// the bar; items run in document order along its end.
/// </summary>
/// <param name="Tab">The <c>&lt;Tab&gt;</c> it shows, by name, or <see langword="null"/> for an ordinary item.</param>
public sealed record UIToolbarItem(string Name, string Title, int Line, string? Tab = null);

/// <summary>
/// A set of controls and visuals that a toolbar item shows in place of the other tabs', as a sidebar's row shows a
/// pane. A tab has no title: the item that names it gives its text. Its controls and visuals sit inside it, and name
/// it in their <c>Tab</c>; tabs only nest.
/// </summary>
public sealed record UITab(string Name, int Line);

/// <summary>
/// Makes the window's title editable in place, as an address bar is: the host draws it as a field in the title bar,
/// and Enter submits it under this name.
/// </summary>
public sealed record UITitleField(string Name, string? Placeholder, int Line);

/// <summary>
/// A list of the document's panes down the window's left, as Nautilus and Finder have. The host draws it the window's
/// full height, beside the content rather than in it, so it has a width and no position, and the window's own size is
/// the content's. It holds nothing, and needs at least one pane.
/// </summary>
public sealed record UISidebar(string Name, float Width, int Line);

/// <summary>
/// One of a sidebar's panes: a row in the sidebar, by <see cref="Title"/>, and the
/// controls whose <c>pane</c> names it, which show only while its row is selected. The document says what each pane
/// holds, so a host, or a designer that runs no code, shows one pane at a time without the app's help.
/// </summary>
public sealed record UIPane(string Name, string Title, int Line);

/// <summary>An attribute the reader didn't know and skipped, which may be a typo.</summary>
public sealed record UIIgnoredAttribute(string Element, string Attribute, int Line);

/// <summary>Why a UIScript document couldn't be read, with its line when it concerns one element.</summary>
public sealed class UIScriptException(string message, int? line = null)
    : FormatException(line is { } number ? $"Line {number}: {message}" : message)
{
    /// <summary>The line of the problem, or <see langword="null"/> when it isn't about one element.</summary>
    public int? Line { get; } = line;
}

/// <summary>
/// A UIScript document (<c>.uix</c>): one interface's window size, resources, styles, decorative images, and
/// controls, and what lays them out, plus its title bar, menus, sidebar, and panes.
/// </summary>
/// <remarks>
/// <para>This reads the UIScript spec Hudini keeps (docs/uiscript/UIX.md, Draft, version 1), as of Hudini ddcab22,
/// which reads all of it but submenus. A document that Hudini reads, reads the same here, except a slider or a button that scrolls a list by hand
/// (<c>scrolls</c> or <c>direction</c>), which the spec dropped on 2026-11-24 and this reader refuses, saying why. A
/// plain slider, choosing a value, came back on 2026-11-25. A document reads completely and validly, or throws
/// <see cref="UIScriptException"/>.</para>
/// <list type="bullet">
/// <item><description>A newer <c>version</c> or an unknown <c>requires</c> name refuses the document, before
/// anything else is checked, so the message says a newer reader is needed.</description></item>
/// <item><description>An unknown element refuses it; an unknown attribute is skipped and listed in
/// <see cref="IgnoredAttributes"/>.</description></item>
/// </list>
/// </remarks>
public sealed partial class UIScript
{
    /// <summary>The newest format version this reader understands.</summary>
    public const int SupportedVersion = 1;

    /// <summary>
    /// The <c>requires</c> names this reader accepts. Menus, sidebars, shelves, and panes were modules with these
    /// names until 2026-11-20, when they joined the format; documents written before still name them, so they're
    /// accepted and mean nothing. Any other name refuses the document.
    /// </summary>
    public static readonly IReadOnlyList<string> RetiredFeatures = ["menus", "sidebar", "shelf", "panes"];

    /// <summary>
    /// Elements the spec removed on <see cref="RetiredOn"/>: <c>&lt;Shelf&gt;</c>, which only VentureOS read, and
    /// <c>&lt;Item&gt;</c>, which a grid held before it held controls. A document with one is refused, saying so,
    /// rather than as an unknown element.
    /// </summary>
    public static readonly IReadOnlySet<string> RetiredElements = new HashSet<string>(StringComparer.Ordinal) { "Shelf", "Item" };

    /// <summary>The styles any document can use without declaring them. Its own, or its appearance's, come first.</summary>
    public static readonly IReadOnlyList<string> ReadyMadeStyles = ["heading", "value", "dim", "primary", "good", "warning"];

    /// <summary>When the spec removed <see cref="RetiredElements"/>.</summary>
    public const string RetiredOn = "2026-12-10";

    private UIScript()
    {
    }

    public int Version { get; private init; }

    public IReadOnlyList<string> RequiredFeatures { get; private init; } = [];

    public required UIWindow Window { get; init; }

    public IReadOnlyDictionary<string, UIImageResource> Images { get; private init; } =
        new Dictionary<string, UIImageResource>();

    public IReadOnlyDictionary<string, UIStringResource> Strings { get; private init; } =
        new Dictionary<string, UIStringResource>();

    public IReadOnlyDictionary<string, UIStyle> Styles { get; private init; } = new Dictionary<string, UIStyle>();

    /// <summary>Decorative images, drawn before every control, in document order.</summary>
    public IReadOnlyList<UIVisual> Visuals { get; private init; } = [];

    /// <summary>Controls in document order, which is drawing order: later ones on top.</summary>
    public IReadOnlyList<UIControl> Controls { get; private init; } = [];

    /// <summary>Boxes in document order, drawn before every visual and control.</summary>
    public IReadOnlyList<UIBox> Boxes { get; private init; } = [];

    /// <summary>Stacks in document order, each before the stacks in it.</summary>
    public IReadOnlyList<UIStack> Stacks { get; private init; } = [];

    /// <summary>Scrolling pages in document order.</summary>
    public IReadOnlyList<UIScroll> Scrolls { get; private init; } = [];

    /// <summary>Forms in document order.</summary>
    public IReadOnlyList<UIForm> Forms { get; private init; } = [];

    /// <summary>Menus in document order.</summary>
    public IReadOnlyList<UIMenu> Menus { get; private init; } = [];

    /// <summary>The title bar's buttons, in document order, which is left to right.</summary>
    public IReadOnlyList<UIToolbarItem> ToolbarItems { get; private init; } = [];

    /// <summary>The editable title, or <see langword="null"/> for a plain one.</summary>
    public UITitleField? TitleField { get; private init; }

    /// <summary>The sidebar, or <see langword="null"/>.</summary>
    public UISidebar? Sidebar { get; private init; }

    /// <summary>The sidebar's panes, in document order, which is the sidebar's.</summary>
    public IReadOnlyList<UIPane> Panes { get; private init; } = [];

    /// <summary>The tabs the toolbar switches, in document order; the first starts selected.</summary>
    public IReadOnlyList<UITab> Tabs { get; private init; } = [];

    /// <summary>The status item, for a document whose root is <c>&lt;StatusItem&gt;</c>, or <see langword="null"/>.</summary>
    public UIStatusItem? StatusItem { get; private init; }

    /// <summary>Attributes the reader didn't know and skipped. Log them while developing, to catch typos.</summary>
    public IReadOnlyList<UIIgnoredAttribute> IgnoredAttributes { get; private init; } = [];

    /// <summary>
    /// The Hudini appearance the document was read with, whose images and styles it may name without declaring, or
    /// <see langword="null"/> for none.
    /// </summary>
    public HudiniAppearance? Appearance { get; private init; }

    // Whether an image or style name is declared, by the document or by the appearance it's read with.
    private bool HasImage(string name) => Images.ContainsKey(name) || Appearance?.ImageNames.Contains(name) == true;

    private bool HasStyle(string name) => Styles.ContainsKey(name) || Appearance?.StyleNames.Contains(name) == true
        || ReadyMadeStyles.Contains(name);

    /// <summary>The control with this name, or <see langword="null"/>.</summary>
    public UIControl? Control(string name)
    {
        foreach (var control in Controls)
        {
            if (control.Name == name)
                return control;
        }

        return null;
    }

    /// <summary>
    /// Reads a document from its text, with a Hudini appearance whose images and styles it may name, as a game reads
    /// its windows.
    /// </summary>
    /// <exception cref="UIScriptException">The document isn't valid UIScript; the message says why.</exception>
    public static UIScript Parse(string text, HudiniAppearance? appearance = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        FlatXmlDocument document;
        try
        {
            document = FlatXml.Parse(text, allowNesting: true);
        }
        catch (FlatXmlException exception)
        {
            throw new UIScriptException(exception.Reason, exception.Line);
        }

        return Build(document, appearance);
    }

    /// <summary>Reads a UTF-8 file.</summary>
    /// <exception cref="UIScriptException">The document isn't valid UIScript.</exception>
    /// <exception cref="IOException">The file couldn't be read.</exception>
    public static UIScript Load(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        return Parse(File.ReadAllText(path, System.Text.Encoding.UTF8));
    }

    internal static UIScript Build(FlatXmlDocument document, HudiniAppearance? appearance = null)
    {
        var root = document.Root;
        if (root.Name != "UIScript")
            throw new UIScriptException($"The root element must be <UIScript>, not <{root.Name}>.", root.Line);

        // Version and requires come first: a newer document may hold elements this reader would otherwise refuse.
        Attributes rootReader = new(root);
        var version = rootReader.Integer("version") ?? 1;
        if (version < 1)
            throw rootReader.Invalid("version", root["version"]!);
        if (version > SupportedVersion)
            throw new UIScriptException(
                $"This is UIScript version {version}, and this reader reads up to {SupportedVersion}.");

        var features = (rootReader.String("requires") ?? "").Split([' ', '\t', '\n', '\r'],
            StringSplitOptions.RemoveEmptyEntries);
        foreach (var feature in features)
        {
            if (!RetiredFeatures.Contains(feature))
                throw new UIScriptException(
                    $"This document requires \"{feature}\", which this reader doesn't support.");
        }

        List<UIIgnoredAttribute> ignored = [.. rootReader.Unused()];

        UIWindow? window = null;
        UIStatusItem? statusItem = null;
        Dictionary<string, UIImageResource> images = [];
        Dictionary<string, UIStringResource> strings = [];
        Dictionary<string, UIStyle> styles = [];
        List<UIVisual> visuals = [];
        List<UIControl> controls = [];
        Dictionary<int, MenuDraft> menus = [];
        List<UIBox> boxes = [];
        List<UIStack> stacks = [];
        List<UIScroll> scrolls = [];
        List<UIForm> forms = [];
        List<UIInstance> instances = [];
        List<UIProperty> properties = [];

        // What each instance gives its scene's properties, by the instance's own place in the document.
        Dictionary<int, List<UIPropertyValue>> values = [];

        // What each container's contents sit in, by the container's own place in the document.
        Dictionary<int, UIPlace> places = [];
        List<(string Owner, string Name, int Line)> menuStrings = [];
        HashSet<string> holdingPanes = [];
        List<(string Pane, UIControl Control)> flatPaned = [];
        List<MenuDraft> bar = [];
        List<(string Menu, UIMenuEntry Entry)> entries = [];
        List<UIToolbarItem> toolbar = [];
        UITitleField? titleField = null;
        UISidebar? sidebar = null;
        List<UIPane> panes = [];
        List<UITab> tabs = [];

        // Each grid's element, and where it is among the controls, so its controls, which follow it, join it.
        Dictionary<int, int> grids = [];

        for (var at = 0; at < document.Children.Count; at++)
        {
            var element = document.Children[at];

            // Wherever it is, so a grid's old <Item>s say why they're refused rather than that a grid can't hold them.
            if (RetiredElements.Contains(element.Name))
                throw new UIScriptException(
                    $"<{element.Name}> was removed from UIScript on {RetiredOn}; see the spec's change log.", element.Line);

            if (element["name"]?.Contains('/', StringComparison.Ordinal) == true)
                throw new UIScriptException(
                    $"The name \"{element["name"]}\" has a /, which is kept for what's inside a placed scene.", element.Line);

            MenuDraft? holder = null;
            FlatXmlElement? parent = null;
            var place = UIPlace.Root;
            if (element.Parent != FlatXmlDocument.RootIndex)
            {
                parent = document.Children[element.Parent];
                place = places.GetValueOrDefault(element.Parent, UIPlace.Root);
                if (WhyNotIn(parent.Name, element.Name, place) is { } reason)
                    throw new UIScriptException($"<{element.Name}> can't be inside <{parent.Name}>; {reason}", element.Line);
                holder = menus.GetValueOrDefault(element.Parent);
            }

            if (IsContent(element.Name))
                CheckPlacement(element, parent, place);

            Attributes reader = new(element);
            switch (element.Name)
            {
                case "Window":
                case "Panel":
                case "Drawer":
                case "Shell":
                case "Scene":
                case "StatusItem":
                    if (window is not null)
                        throw new UIScriptException(
                            "There's more than one <Window>, <Panel>, <Drawer>, <Shell>, <Scene>, or <StatusItem>.", element.Line);
                    switch (element.Name)
                    {
                        case "StatusItem":
                            (window, statusItem) = ReadStatusItem(reader, element.Line);
                            break;
                        case "Shell":
                            window = ReadShell(reader);
                            break;
                        case "Scene":
                            window = ReadScene(reader);
                            break;
                        case "Window":
                            window = ReadWindow(reader);
                            break;
                        default:
                            window = ReadPanel(reader, element.Name == "Drawer" ? UIWindowRole.Drawer : UIWindowRole.Panel, element.Line);
                            break;
                    }

                    break;

                case "Image":
                {
                    var name = reader.RequiredString("name");
                    if (images.ContainsKey(name))
                        throw Duplicate(name, element.Line);
                    images[name] = new UIImageResource(
                        name, reader.String("path"), reader.String("assetID"), reader.Integer("stateCount") ?? 1);
                    break;
                }

                case "String":
                {
                    var name = reader.RequiredString("name");
                    if (strings.ContainsKey(name))
                        throw Duplicate(name, element.Line);
                    strings[name] = new UIStringResource(
                        name, reader.RequiredString("table"), reader.RequiredInteger("index"));
                    break;
                }

                case "Style":
                {
                    var name = reader.RequiredString("name");
                    if (styles.ContainsKey(name))
                        throw Duplicate(name, element.Line);
                    styles[name] = new UIStyle(
                        name,
                        ReadColors(reader, ""),
                        ReadColors(reader, "dark"),
                        reader.Size("fontSize"),
                        reader.Enum("font", ParseFont));
                    break;
                }

                case "Visual":
                    visuals.Add(new UIVisual(
                        reader.RequiredString("name"), reader.String("image"), ReadFrame(reader, place), element.Line, place));
                    break;

                case "Box":
                    boxes.Add(ReadBox(reader, element.Line, place));
                    break;

                case "VStack":
                case "HStack":
                {
                    if (StacksAround(document, at) >= UIStack.MaximumDepth)
                        throw new UIScriptException(
                            $"\"{reader.RequiredString("name")}\" is inside {UIStack.MaximumDepth} other stacks, which is as deep as they go.", element.Line);
                    var stack = ReadStack(reader, element.Name == "HStack" ? UIStackAxis.Horizontal : UIStackAxis.Vertical, element.Line, place);
                    stacks.Add(stack);
                    places[at] = place with { Stack = stack.Name };
                    break;
                }

                case "Scroll":
                {
                    var scroll = new UIScroll(reader.RequiredString("name"), element.Line, place, ReadFrame(reader, place));
                    scrolls.Add(scroll);
                    places[at] = place with { Scroll = scroll.Name };
                    break;
                }

                case "Form":
                {
                    var form = new UIForm(
                        reader.RequiredString("name"), element.Line, place, reader.String("submit"), reader.String("default"),
                        reader.String("cancel"), reader.Boolean("clears") ?? false);
                    forms.Add(form);
                    places[at] = place with { Form = form.Name };
                    break;
                }

                case "Instance":
                {
                    var around = parent?.Name == "Grid" ? controls[grids[element.Parent]] : null;
                    values[at] = [];
                    var instance = ReadInstance(reader, element.Line, place, around?.Grid, values[at]);
                    instances.Add(instance);
                    if (around is not null)
                        controls[grids[element.Parent]] = Holding(around, instance.Name);
                    break;
                }

                case "Set":
                    if (parent is null)
                        throw new UIScriptException("A <Set> is for a property of a placed scene, so it goes inside an <Instance>.", element.Line);
                    values[element.Parent].Add(ReadSet(reader, element.Line));
                    break;

                case "Property":
                    properties.Add(new UIProperty(reader.RequiredString("name"), reader.RequiredString("sets"), element.Line));
                    break;

                case "Menu":
                {
                    // A submenu sits in its parent menu and goes nowhere else, so it has no standard menu to join.
                    if (holder is not null && element["role"] is not null)
                        throw new UIScriptException("A submenu can't have a role; only a menu in the bar joins a standard menu.", element.Line);

                    // An unknown role is a newer document's; its menu still works as the document's own.
                    var role = reader.String("role") is { } written ? ParseMenuRole(written) : null;
                    if (role is null && element["role"] is not null)
                        ignored.Add(new UIIgnoredAttribute("Menu", "role", element.Line));
                    var (title, titleString) = reader.Title();
                    MenuDraft draft = new(reader.RequiredString("name"), title, reader.Hotkey("hotkey"),
                        element.Line, role, IsSubmenu: holder is not null, titleString);
                    if (titleString is not null)
                        menuStrings.Add((draft.Name, titleString, element.Line));
                    menus[at] = draft;
                    if (holder is null)
                        bar.Add(draft);
                    else
                        holder.Contents.Add(draft);
                    break;
                }

                case "MenuItem":
                {
                    var (title, titleString) = reader.Title();
                    UIMenuEntry item = new(
                        reader.RequiredString("name"),
                        title,
                        reader.Hotkey("hotkey"),
                        reader.Shortcut("shortcut"),
                        element.Line,
                        TitleString: titleString);
                    if (titleString is not null)
                        menuStrings.Add((item.Name!, titleString, element.Line));
                    Place(holder, item, reader, entries);
                    break;
                }

                case "ToolbarItem":
                    toolbar.Add(new UIToolbarItem(
                        reader.RequiredString("name"), reader.RequiredString("title"), element.Line, reader.String("tab")));
                    break;

                case "Tab":
                {
                    var tab = new UITab(reader.RequiredString("name"), element.Line);
                    tabs.Add(tab);
                    places[at] = new UIPlace(Tab: tab.Name);
                    break;
                }

                case "TitleField":
                    if (titleField is not null)
                        throw new UIScriptException("There's more than one <TitleField>; a window has one title.", element.Line);
                    titleField = new UITitleField(reader.RequiredString("name"), reader.String("placeholder"), element.Line);
                    break;

                case "Sidebar":
                    if (sidebar is not null)
                        throw new UIScriptException("There's more than one <Sidebar>; a window has one.", element.Line);
                    sidebar = new UISidebar(reader.RequiredString("name"), reader.RequiredNumber("width"), element.Line);
                    break;

                case "Pane":
                {
                    var pane = new UIPane(reader.RequiredString("name"), reader.RequiredString("title"), element.Line);
                    panes.Add(pane);
                    places[at] = new UIPlace(Pane: pane.Name);
                    if (document.ChildrenOf(at).Length > 0)
                        holdingPanes.Add(pane.Name);
                    break;
                }

                case "MenuSeparator":
                    Place(holder, new UIMenuEntry(null, null, null, null, element.Line), reader, entries);
                    break;

                default:
                    if (ControlType(element.Name) is not { } type)
                        throw new UIScriptException($"<{element.Name}> isn't a UIScript element.", element.Line);

                    // One in a grid is where its grid is, in a cell. One written flat can name its pane, which mustn't also
                    // hold controls.
                    var grid = parent?.Name == "Grid" ? controls[grids[element.Parent]] : null;
                    var control = ReadControl(type, reader, element.Line, place, grid?.Grid);
                    if (grid is not null)
                    {
                        controls[grids[element.Parent]] = Holding(grid, control.Name);
                    }
                    else if (parent is null && reader.String("pane") is { } named)
                    {
                        control = control with { Place = place with { Pane = named } };
                        flatPaned.Add((named, control));
                    }

                    if (type == UIControlType.Grid)
                    {
                        grids[at] = controls.Count;
                        places[at] = control.Place with { Grid = control.Name };
                    }

                    controls.Add(control);
                    break;
            }

            ignored.AddRange(reader.Unused());
        }

        // A pane uses one form: one that holds its controls can't also be named by a control written flat.
        foreach (var (pane, control) in flatPaned)
        {
            if (holdingPanes.Contains(pane))
                throw new UIScriptException(
                    $"\"{control.Name}\" names the pane \"{pane}\", which holds its controls inside it; a pane uses one form or the other.",
                    control.Line);
        }

        if (window is null)
            throw new UIScriptException("A UIScript document needs a <Window>, a <Panel>, a <Drawer>, a <Shell>, a <Scene>, or a <StatusItem>.");

        foreach (var (owner, name, line) in menuStrings)
        {
            if (!strings.ContainsKey(name))
                throw Unknown(owner, "string", name, line);
        }

        UIScript script = new()
        {
            Version = version,
            RequiredFeatures = features,
            Window = window,
            Images = images,
            Strings = strings,
            Styles = styles,
            Visuals = visuals,
            Controls = controls,
            Boxes = boxes,
            Stacks = stacks,
            Scrolls = scrolls,
            Forms = forms,
            Instances = instances,
            Properties = properties,
            Menus = BuildMenus(bar, menus.Values, entries),
            ToolbarItems = toolbar,
            TitleField = titleField,
            Sidebar = sidebar,
            Panes = panes,
            Tabs = tabs,
            StatusItem = statusItem,
            IgnoredAttributes = ignored,
            Appearance = appearance,
        };
        script.Validate();
        return script;
    }

    // A grid with one more thing in it.
    private static UIControl Holding(UIControl grid, string name) =>
        grid with { Grid = grid.Grid! with { Contents = [.. grid.Grid.Contents, name] } };

    /// <summary>Whether an element is something shown in the interface, or a container that lays such things out.</summary>
    internal static bool IsContent(string element) =>
        element is "Visual" or "Box" or "VStack" or "HStack" or "Scroll" or "Form" or "Instance" || ControlType(element) is not null;

    /// <summary>
    /// Why <paramref name="child"/> can't sit in <paramref name="parent"/>, whose contents are at
    /// <paramref name="place"/>, or <see langword="null"/> when it can.
    /// </summary>
    internal static string? WhyNotIn(string parent, string child, UIPlace place)
    {
        switch (parent)
        {
            case "Menu":
                return child is "Menu" or "MenuItem" or "MenuSeparator"
                    ? null
                    : "a menu holds menu items, separators, and submenus.";
            case "Sidebar":
                return "a sidebar lists the document's panes and holds nothing.";
            case "Grid":
                return child == "Instance" || (child != "Grid" && ControlType(child) is not null) ? null : "a grid holds controls other than grids, and placed scenes.";
            case "Instance":
                return child == "Set" ? null : "a placed scene holds only what it sets.";
            case "VStack" or "HStack":
                return IsContent(child) && child is not ("Box" or "Form" or "Scroll")
                    ? null
                    : "a stack holds controls, visuals, placed scenes, and other stacks.";
            case "Tab" or "Pane" or "Form" or "Scroll":
                if (child == "Form" && place.Form is not null)
                    return "a form can't be in another form.";
                if (child == "Scroll" && place.Scroll is not null)
                    return "a scrolling page can't be on another one.";
                return IsContent(child)
                    ? null
                    : $"a {(parent == "Scroll" ? "scrolling page" : parent.ToLowerInvariant())} holds controls, visuals, boxes, stacks, forms, scrolling pages, and placed scenes.";
            default:
                return "it holds nothing.";
        }
    }

    /// <summary>
    /// Refuses what the thing around <paramref name="element"/> decides for it: its tab or pane, and in a grid, in a
    /// stack, or on a scrolling page, some or all of its position and size.
    /// </summary>
    private static void CheckPlacement(FlatXmlElement element, FlatXmlElement? parent, UIPlace place)
    {
        var name = element["name"] is { } written ? $"\"{written}\"" : $"<{element.Name}>";

        // Tabs only nest, so something that names one would read as on every tab in a reader that skipped the attribute.
        // On a visual, which never named either, both are only attributes nobody reads.
        var isVisual = element.Name == "Visual";
        if (element["tab"] is not null && !isVisual)
            throw new UIScriptException($"{name} has tab, but a tab holds what's on it; put it inside the <Tab>.", element.Line);
        if (element["pane"] is not null && !isVisual)
        {
            if (parent is not null)
                throw new UIScriptException(
                    $"{name} is inside <{parent.Name}>, so it can't name a pane; put it, or what it's in, inside the <Pane>.", element.Line);
            if (ControlType(element.Name) is null)
                throw new UIScriptException($"{name} has pane, but only a control names its pane; put it inside the <Pane>.", element.Line);
        }

        var (refused, why) =
            place.Grid is not null ? (GridPlacedAttributes, "is in a grid, which places it in a cell")
            : place.IsStacked ? (StackPlacedAttributes, "is in a stack, which places it")
            : place.Scroll is not null ? (PagePlacedAttributes, "is on a scrolling page, which is as long as what's on it")
            : ([], "");
        foreach (var attribute in refused)
        {
            if (element[attribute] is not null)
                throw new UIScriptException($"{name} {why}, so it can't have {attribute}.", element.Line);
        }
    }

    // How many stacks an element is in.
    private static int StacksAround(FlatXmlDocument document, int element)
    {
        var count = 0;
        for (var at = document.Children[element].Parent; at != FlatXmlDocument.RootIndex; at = document.Children[at].Parent)
        {
            if (document.Children[at].Name is "VStack" or "HStack")
                count++;
        }

        return count;
    }

    /// <summary>
    /// A status item is a button in the menu bar: no title bar or sidebar, and no menus, controls, or visuals.
    /// </summary>
    private void ValidateStatusItem(UIStatusItem status)
    {
        if (ToolbarItems.Count > 0)
            throw new UIScriptException("A status item has no title bar, so no toolbar items.", ToolbarItems[0].Line);
        if (TitleField is { } field)
            throw new UIScriptException("A status item has no title bar, so no title field.", field.Line);
        if (Sidebar is { } side)
            throw new UIScriptException("A status item can't have a sidebar.", side.Line);
        if (Tabs.Count > 0)
            throw new UIScriptException("A status item has no title bar, so no tabs.", Tabs[0].Line);
        if (status.Image is { } image && !HasImage(image))
            throw new UIScriptException($"The status item \"{status.Name}\" shows the image \"{image}\", which isn't an <Image>.", status.Line);

        if (Menus.Count > 0 || Controls.Count > 0 || Visuals.Count > 0 || Boxes.Count > 0 || Stacks.Count > 0 || Scrolls.Count > 0 || Forms.Count > 0)
            throw new UIScriptException(
                $"The status item \"{status.Name}\" is a button, so its document has no menus, controls, or visuals.", status.Line);
    }

    /// <summary>
    /// A panel has no title bar, so nothing that lives in one. Its own element can't say <c>resizable</c>, but the
    /// parts of a title bar are separate elements, so they're checked here.
    /// </summary>
    private void ValidatePanel()
    {
        if (ToolbarItems.Count > 0)
            throw new UIScriptException("A panel has no title bar, so no toolbar items.", ToolbarItems[0].Line);
        if (TitleField is { } field)
            throw new UIScriptException("A panel has no title bar, so no title field.", field.Line);
        if (Sidebar is { } side)
            throw new UIScriptException("A panel can't have a sidebar.", side.Line);
        if (Tabs.Count > 0)
            throw new UIScriptException("A panel has no title bar, so no tabs.", Tabs[0].Line);
    }

    /// <summary>A drawer has a bar for toolbar items and tabs, and nowhere for a title, a sidebar, or menus.</summary>
    private void ValidateDrawer()
    {
        if (TitleField is { } field)
            throw new UIScriptException("A drawer has no title, so no title field.", field.Line);
        if (Sidebar is { } side)
            throw new UIScriptException("A drawer can't have a sidebar.", side.Line);
        if (Panes.Count > 0)
            throw new UIScriptException("A drawer can't have a sidebar, so no panes.", Panes[0].Line);
        if (Menus.Count > 0)
            throw new UIScriptException("A drawer can't have menus.", Menus[0].Line);
    }

    private static UIControlType? ControlType(string element) => element switch
    {
        "Text" => UIControlType.Text,
        "FormattedText" => UIControlType.FormattedText,
        "Button" => UIControlType.Button,
        "Checkbox" => UIControlType.Checkbox,
        "Popup" => UIControlType.Popup,
        "TextField" => UIControlType.TextField,
        "TextArea" => UIControlType.TextArea,
        "List" => UIControlType.List,
        "ProgressBar" => UIControlType.ProgressBar,
        "Slider" => UIControlType.Slider,
        "Region" => UIControlType.Region,
        "Grid" => UIControlType.Grid,
        _ => null,
    };

    /// <summary>A status item: its name, and its title or image or both.</summary>
    private static (UIWindow Window, UIStatusItem Item) ReadStatusItem(Attributes reader, int line)
    {
        var name = reader.RequiredString("name");
        var title = reader.String("title");
        var image = reader.String("image");
        if (string.IsNullOrEmpty(title) && image is null)
            throw new UIScriptException($"The status item \"{name}\" needs a title, an image, or both, to show in the bar.", line);

        return (new UIWindow(new UISize(0, 0), null, Role: UIWindowRole.StatusItem), new UIStatusItem(name, title, image, line));
    }

    private static UIWindow ReadWindow(Attributes reader)
    {
        UISize size = new(reader.RequiredNumber("width"), reader.RequiredNumber("height"));
        var minimum = ReadMinimum(reader);
        var resizable = reader.Boolean("resizable") ?? false;
        return new UIWindow(size, minimum, resizable);
    }

    // minWidth and minHeight, which a window and a panel take alike: both or neither.
    private static UISize? ReadMinimum(Attributes reader) => (reader.Number("minWidth"), reader.Number("minHeight")) switch
    {
        (null, null) => null,
        ({ } width, { } height) => new UISize(width, height),
        (null, _) => throw reader.Missing("minWidth"),
        _ => throw reader.Missing("minHeight"),
    };

    /// <summary>
    /// A panel or a drawer: a size, the smallest it lays out at, the edge it's against, and a style for its background.
    /// Neither can say <c>resizable</c>. An edge this reader doesn't know is refused rather than guessed, so one never
    /// lands where it wasn't meant to.
    /// </summary>
    private static UIWindow ReadPanel(Attributes reader, UIWindowRole role, int line)
    {
        UISize size = new(reader.RequiredNumber("width"), reader.RequiredNumber("height"));
        var minimum = ReadMinimum(reader);
        var edge = (role, reader.RequiredString("edge")) switch
        {
            (UIWindowRole.Panel, "top") => UIEdge.Top,
            (UIWindowRole.Panel, "bottom") => UIEdge.Bottom,
            (UIWindowRole.Drawer, "left") => UIEdge.Left,
            (UIWindowRole.Drawer, "right") => UIEdge.Right,
            (UIWindowRole.Drawer, var other) => throw new UIScriptException($"A drawer's edge is left or right, not \"{other}\".", line),
            (_, var other) => throw new UIScriptException($"A panel's edge is top or bottom, not \"{other}\".", line),
        };
        return new UIWindow(size, minimum, Role: role, Edge: edge, Style: reader.String("style"));
    }

    private static UIWindow ReadShell(Attributes reader)
    {
        UISize size = new(reader.RequiredNumber("width"), reader.RequiredNumber("height"));
        return new UIWindow(
            size, ReadMinimum(reader), Role: UIWindowRole.Shell, Style: reader.String("style"), IsModal: reader.Boolean("modal") ?? false);
    }

    /// <summary>
    /// Reads a position and size. In a stack there's only a size, since the stack places it. A stack's own
    /// <paramref name="height"/> is left unread and listed, since it's as tall as what's in it.
    /// </summary>
    private static UIFrame ReadFrame(Attributes reader, UIPlace place, bool height = true)
    {
        if (place.IsStacked)
            return new UIFrame(0, 0, reader.Number("width"), height ? reader.Number("height") : null, null);

        var left = reader.Number("edgeOffsetLeft");
        var right = reader.Number("edgeOffsetRight");
        var top = reader.Number("edgeOffsetTop");
        var bottom = reader.Number("edgeOffsetBottom");
        var centerX = reader.Number("centerOffsetX");
        var centerY = reader.Number("centerOffsetY");

        // Something is either centered on an axis or held to its edges.
        if (centerX is not null && (left ?? right) is not null)
            throw reader.Conflicting("centerOffsetX", left is not null ? "edgeOffsetLeft" : "edgeOffsetRight");
        if (centerY is not null && (top ?? bottom) is not null)
            throw reader.Conflicting("centerOffsetY", top is not null ? "edgeOffsetTop" : "edgeOffsetBottom");

        var offsets = left is not null || right is not null || top is not null || bottom is not null
            ? new UIEdgeOffsets(left, right, top, bottom)
            : null;
        return new UIFrame(
            reader.RequiredNumber("x"), reader.RequiredNumber("y"), reader.Number("width"), height ? reader.Number("height") : null,
            offsets, centerX, centerY);
    }

    /// <summary>Reads a box, which has a frame of its own or a stack to go around, and never both.</summary>
    private static UIBox ReadBox(Attributes reader, int line, UIPlace place)
    {
        var name = reader.RequiredString("name");
        var style = reader.String("style");
        if (reader.String("around") is not { } around)
        {
            if (reader.String("padding") is not null)
                throw new UIScriptException($"\"{name}\" has padding, which is only for a box around a stack.", line);
            return new UIBox(name, line, place, style, ReadFrame(reader, place), null, 0);
        }

        foreach (var attribute in GridPlacedAttributes)
        {
            if (reader.String(attribute) is not null)
                throw new UIScriptException($"\"{name}\" is around a stack, which gives it its place and size, so it can't have {attribute}.", line);
        }

        var padding = reader.Number("padding") ?? 0;
        return padding >= 0
            ? new UIBox(name, line, place, style, null, around, padding)
            : throw reader.Invalid("padding", reader.String("padding")!);
    }

    private static UIStack ReadStack(Attributes reader, UIStackAxis axis, int line, UIPlace place)
    {
        var name = reader.RequiredString("name");
        var spacing = reader.Number("spacing") ?? UIStack.DefaultSpacing;
        if (spacing < 0)
            throw reader.Invalid("spacing", reader.String("spacing")!);

        // Only a row has shorter contents to line up, so a column's align is listed as ignored.
        var alignment = axis == UIStackAxis.Horizontal
            ? reader.Enum("align", ParseStackAlignment) ?? UIStackAlignment.Top
            : UIStackAlignment.Top;
        return new UIStack(name, line, place, axis, spacing, alignment, ReadFrame(reader, place, height: false));
    }

    /// <summary>
    /// Reads a control. One in <paramref name="grid"/> has no frame of its own: it takes the cell's size at 0, 0.
    /// </summary>
    private static UIControl ReadControl(UIControlType type, Attributes reader, int line, UIPlace place, UIGridLayout? grid = null)
    {
        var name = reader.RequiredString("name");

        // Read, so they aren't listed as ignored, and refused: ignoring them would leave a button that does nothing.
        if (reader.String("scrolls") is not null || reader.String("direction") is not null)
            throw new UIScriptException($"\"{name}\" has scrolls or direction. {ScrollingRemoved}", line);

        var minimum = reader.Number("minValue");
        var maximum = reader.Number("maxValue");
        (float, float)? range = null;
        if (minimum is not null || maximum is not null)
        {
            var (lower, upper) = (minimum ?? 0, maximum ?? 1);
            if (lower >= upper)
                throw RangeProblem(name, line);
            range = (lower, upper);
        }

        return new UIControl(
            name,
            type,
            grid is null ? ReadFrame(reader, place) : new UIFrame(0, 0, grid.CellWidth, grid.CellHeight, null),
            line,
            place,
            LegacyId: reader.Integer("legacyID"),
            Style: reader.String("style"),
            Text: reader.Text("text", "string"),
            Placeholder: reader.Text("placeholder", "placeholderString"),
            Image: reader.String("image"),
            CheckedImage: reader.String("checkedImage"),
            Tooltip: reader.String("tooltip"),
            MaximumLength: reader.Integer("maximumLength"),
            IsReadOnly: reader.Boolean("readOnly") ?? false,
            IsSecure: reader.Boolean("secure") ?? false,
            IsSelectable: reader.Boolean("selectable") ?? false,
            Alignment: reader.Enum("alignment", ParseAlignment)
                ?? (type == UIControlType.Button ? UITextAlignment.Center : UITextAlignment.Left),
            Overflow: reader.Enum("overflow", ParseOverflow),
            ValueRange: range,
            Step: reader.Number("step"),
            Follows: reader.Boolean("follows") ?? false,
            Grid: type == UIControlType.Grid ? ReadGrid(reader, name, line) : null);
    }

    /// <summary>
    /// A menu as it's read, before it's built: what it holds in document order, each an entry or a submenu, whether
    /// it holds them nested, and whether it's itself a submenu.
    /// </summary>
    private sealed record MenuDraft(string Name, string Title, char? Hotkey, int Line, UIMenuRole? Role, bool IsSubmenu, string? TitleString)
    {
        public List<object> Contents { get; } = [];

        // Flat items join a menu by name after everything is read; nested ones are in it as they're read.
        public bool HoldsNested { get; set; }
    }

    /// <summary>
    /// Puts an item or separator where it belongs: inside the menu that holds it, which it must not also name, or,
    /// written flat, in the menu its <c>menu</c> names, once every menu is known.
    /// </summary>
    private static void Place(MenuDraft? holder, UIMenuEntry entry, Attributes reader, List<(string Menu, UIMenuEntry Entry)> flat)
    {
        if (holder is null)
        {
            flat.Add((reader.RequiredString("menu"), entry));
            return;
        }

        if (reader.String("menu") is not null)
            throw new UIScriptException(
                $"{(entry.IsSeparator ? "A separator" : $"\"{entry.Name}\"")} is inside the menu \"{holder.Name}\", so it doesn't name one with menu.",
                entry.Line);
        holder.Contents.Add(entry);
        holder.HoldsNested = true;
    }

    private static IReadOnlyList<UIMenu> BuildMenus(
        List<MenuDraft> bar, IEnumerable<MenuDraft> all, List<(string Menu, UIMenuEntry Entry)> flat)
    {
        // Submenus are entries in their parents, so a parent holding one holds all it has, nested.
        foreach (var draft in all)
        {
            if (draft.IsSubmenu)
                continue;
            foreach (var content in draft.Contents)
            {
                if (content is MenuDraft)
                    draft.HoldsNested = true;
            }
        }

        foreach (var (menuName, entry) in flat)
        {
            var draft = all.FirstOrDefault(menu => menu.Name == menuName);
            var what = entry.IsSeparator ? "A separator" : $"\"{entry.Name}\"";
            if (draft is null)
                throw new UIScriptException($"{what} is in the menu \"{menuName}\", which isn't declared.", entry.Line);
            if (draft.IsSubmenu)
                throw new UIScriptException(
                    $"{what} names the submenu \"{menuName}\"; a submenu holds its items inside it.", entry.Line);
            if (draft.HoldsNested)
                throw new UIScriptException(
                    $"{what} names the menu \"{menuName}\", which holds its items inside it; a menu uses one form or the other.",
                    entry.Line);
            draft.Contents.Add(entry);
        }

        List<UIMenu> built = [];
        HashSet<char> barHotkeys = [];
        foreach (var draft in bar)
        {
            if (draft.Hotkey is { } key && !barHotkeys.Add(char.ToUpperInvariant(key)))
                throw new UIScriptException($"Two menus use the hotkey {key}.", draft.Line);
            built.Add(Build(draft));
        }

        return built;

        static UIMenu Build(MenuDraft draft)
        {
            List<UIMenuEntry> entries = [];
            HashSet<char> hotkeys = [];
            foreach (var content in draft.Contents)
            {
                UIMenuEntry entry;
                if (content is MenuDraft inner)
                {
                    var submenu = Build(inner);
                    entry = new UIMenuEntry(submenu.Name, submenu.Title, submenu.Hotkey, null, submenu.Line, submenu, submenu.TitleString);
                }
                else
                {
                    entry = (UIMenuEntry)content;
                }

                if (entry.Hotkey is { } key && !hotkeys.Add(char.ToUpperInvariant(key)))
                    throw new UIScriptException($"Two entries in the {draft.Title} menu use the hotkey {key}.", entry.Line);
                entries.Add(entry);
            }

            return new UIMenu(draft.Name, draft.Title, draft.Hotkey, entries, draft.Line, draft.Role, draft.TitleString);
        }
    }

    private void Validate()
    {
        // A status item has no size, since it's a button in the bar.
        if (Window.Role != UIWindowRole.StatusItem && (Window.Size.Width <= 0 || Window.Size.Height <= 0))
            throw new UIScriptException("The window's width and height must be positive.");
        if (Window.MinimumSize is { } minimum
            && (minimum.Width <= 0 || minimum.Height <= 0
                || minimum.Width > Window.Size.Width || minimum.Height > Window.Size.Height))
            throw new UIScriptException(
                "The window's minWidth and minHeight must be positive and no larger than its width and height.");

        foreach (var style in Styles.Values)
        {
            if (style.FontSize is { Role: null, Size: <= 0 })
                throw new UIScriptException($"The style \"{style.Name}\" needs a positive fontSize.");
        }

        foreach (var image in Images.Values)
        {
            if (image.Path is null && image.AssetId is null)
                throw new UIScriptException($"The image \"{image.Name}\" needs a path, an assetID, or both.");
            if (image.StateCount is not (1 or 4 or 6))
                throw new UIScriptException($"The image \"{image.Name}\" has stateCount {image.StateCount}; use 1, 4, or 6.");
        }

        if (Window.Role == UIWindowRole.Panel)
            ValidatePanel();
        if (Window.Role == UIWindowRole.Drawer)
            ValidateDrawer();
        if (Window.Role == UIWindowRole.Scene)
            ValidateScene();
        ValidateProperties();
        if (Window.Role == UIWindowRole.Shell && TitleField is { } shellTitle)
            throw new UIScriptException("A shell has no title, so no title field.", shellTitle.Line);
        if (Window.Style is { } background && !HasStyle(background))
            throw new UIScriptException($"<{Window.Role}> has style=\"{background}\", which isn't declared.");
        if (StatusItem is { } status)
            ValidateStatusItem(status);

        if (Sidebar is { Width: <= 0 } narrow)
            throw new UIScriptException($"The sidebar \"{narrow.Name}\" needs a positive width.", narrow.Line);

        // Everything on the interface, containers and all, menu items, toolbar items, the title field, and the sidebar share names, since events
        // and the host refer to them by name.
        HashSet<string> names = [];
        if (StatusItem is { } statusItem)
            Unique(names, statusItem.Name, statusItem.Line);
        if (Sidebar is { } side)
            Unique(names, side.Name, side.Line);
        foreach (var item in ToolbarItems)
            Unique(names, item.Name, item.Line);
        if (TitleField is { } title)
            Unique(names, title.Name, title.Line);
        foreach (var visual in Visuals)
            Unique(names, visual.Name, visual.Line);
        foreach (var control in Controls)
        {
            Unique(names, control.Name, control.Line);
        }
        foreach (var box in Boxes)
            Unique(names, box.Name, box.Line);
        foreach (var stack in Stacks)
            Unique(names, stack.Name, stack.Line);
        foreach (var scroll in Scrolls)
            Unique(names, scroll.Name, scroll.Line);
        foreach (var form in Forms)
            Unique(names, form.Name, form.Line);
        foreach (var instance in Instances)
            Unique(names, instance.Name, instance.Line);
        foreach (var pane in Panes)
            Unique(names, pane.Name, pane.Line);
        foreach (var tab in Tabs)
            Unique(names, tab.Name, tab.Line);
        // A submenu's name is its entry's, so it's counted once, however deep.
        foreach (var menu in Menus)
        {
            Unique(names, menu.Name, menu.Line);
            foreach (var entry in menu.AllEntries())
            {
                if (entry.Name is { } entryName)
                    Unique(names, entryName, entry.Line);
            }
        }

        HashSet<string> shortcuts = [];
        foreach (var menu in Menus)
        {
            foreach (var entry in menu.AllEntries())
            {
                if (entry.Shortcut is { } shortcut && !shortcuts.Add(shortcut.ToString()))
                    throw new UIScriptException($"Two menu items use the shortcut {shortcut}.", entry.Line);
            }
        }

        foreach (var item in ToolbarItems)
        {
            if (item.Tab is { } itemTab && !Tabs.Any(tab => tab.Name == itemTab))
                throw Unknown(item.Name, "tab", itemTab, item.Line);
        }

        // Exactly one item switches each tab: with none it could never show, and with two the toolbar would show it twice.
        foreach (var tab in Tabs)
        {
            var switching = ToolbarItems.Count(item => item.Tab == tab.Name);
            if (switching == 0)
                throw new UIScriptException(
                    $"No toolbar item names the tab \"{tab.Name}\" with tab, so it could never be shown.", tab.Line);
            if (switching > 1)
                throw new UIScriptException(
                    $"More than one toolbar item names the tab \"{tab.Name}\"; each tab has exactly one.", tab.Line);
        }

        foreach (var visual in Visuals)
        {
            if (visual.Image is { } image)
            {
                if (!HasImage(image))
                    throw Unknown(visual.Name, "image", image, visual.Line);
            }
            else if (visual.Frame.Height is null || (visual.Frame.Width is null && !visual.Place.IsStacked))
            {
                throw new UIScriptException($"\"{visual.Name}\" has no image to take its size from, so it needs a width and a height.", visual.Line);
            }

            ValidateFrame(visual.Frame, visual.Name, visual.Line);
        }

        if (Panes.Count > 0 && Sidebar is null)
            throw new UIScriptException("Panes are a sidebar's rows, so a document with panes needs a <Sidebar>.", Panes[0].Line);
        if (Sidebar is { } lonely && Panes.Count == 0)
            throw new UIScriptException(
                $"The sidebar \"{lonely.Name}\" lists the document's panes, so it needs at least one <Pane>.", lonely.Line);

        foreach (var box in Boxes)
            ValidateBox(box);
        foreach (var stack in Stacks)
        {
            // The outermost stack's width is what the rest divide up.
            if (!stack.Place.IsStacked && !HasWidth(stack.Frame))
                throw new UIScriptException(
                    $"\"{stack.Name}\" needs a width, or both edgeOffsetLeft and edgeOffsetRight. Only a stack in another stack can go without.", stack.Line);
            ValidateFrame(stack.Frame, stack.Name, stack.Line);
        }

        foreach (var scroll in Scrolls)
        {
            if (!HasWidth(scroll.Frame) || !HasHeight(scroll.Frame))
                throw new UIScriptException(
                    $"\"{scroll.Name}\" needs a width and a height, or both edge offsets in place of one.", scroll.Line);
            ValidateFrame(scroll.Frame, scroll.Name, scroll.Line);
        }

        foreach (var form in Forms)
            ValidateForm(form);
        foreach (var instance in Instances)
            ValidateInstance(instance);
        foreach (var control in Controls)
            ValidateControl(control);
    }

    private static bool HasWidth(UIFrame frame) =>
        frame.Width is not null || frame.EdgeOffsets is { Left: not null, Right: not null };

    private static bool HasHeight(UIFrame frame) =>
        frame.Height is not null || frame.EdgeOffsets is { Top: not null, Bottom: not null };

    private void ValidateBox(UIBox box)
    {
        if (box.Style is { } style && !HasStyle(style))
            throw Unknown(box.Name, "style", style, box.Line);
        if (box.Frame is { } frame)
        {
            if (frame.Width is null || frame.Height is null)
                throw new UIScriptException($"\"{box.Name}\" needs a width and a height, or a stack to go around.", box.Line);
            ValidateFrame(frame, box.Name, box.Line);
            return;
        }

        var stack = Stacks.FirstOrDefault(each => each.Name == box.Around)
            ?? throw new UIScriptException($"\"{box.Name}\" is around \"{box.Around}\", which isn't a stack.", box.Line);

        // It would move with the stack and still draw outside the page's room, or the reverse.
        if (stack.Place.Scroll != box.Place.Scroll)
            throw new UIScriptException(
                $"\"{box.Name}\" is around \"{stack.Name}\", so both have to be on the same scrolling page, or neither on one.", box.Line);
    }

    /// <summary>
    /// A form's buttons are its own, whatever they're in. Enter and Escape are only a form's in what the player is
    /// asked to answer, so one that's always there, or that opens over the game, can't have them.
    /// </summary>
    private void ValidateForm(UIForm form)
    {
        bool IsOwnButton(string name) => Controls.Any(control =>
            control.Name == name && control.Type == UIControlType.Button && control.Place.Form == form.Name);

        foreach (var (attribute, button) in new[] { ("submit", form.Submit), ("default", form.Default), ("cancel", form.Cancel) })
        {
            if (button is null)
                continue;
            if (attribute != "submit" && (Window.Role is UIWindowRole.Panel or UIWindowRole.Drawer or UIWindowRole.Scene || Window is { Role: UIWindowRole.Shell, IsModal: false }))
                throw new UIScriptException(
                    $"The form \"{form.Name}\" can't have {attribute}: Enter and Escape are the game's in a scene, a panel, a drawer, or a shell that isn't modal.", form.Line);
            if (!IsOwnButton(button))
                throw new UIScriptException($"The form \"{form.Name}\" has {attribute}=\"{button}\", which isn't a button in it.", form.Line);
        }
    }

    private void ValidateControl(UIControl control)
    {
        var (name, type, line) = (control.Name, control.Type, control.Line);

        // Without the feature, pane is an unknown attribute and was skipped, so only a known one is checked.
        if (control.Pane is { } pane && !Panes.Any(each => each.Name == pane))
            throw Unknown(name, "pane", pane, line);

        var takesText = type is UIControlType.TextField or UIControlType.TextArea;
        if (control.Placeholder is not null && !takesText && type != UIControlType.Popup)
            throw OnlyFor(name, "placeholder", "a TextField, TextArea, or Popup", line);
        if (control.MaximumLength is { } maximumLength && (maximumLength <= 0 || !takesText))
            throw new UIScriptException($"\"{name}\" can't have maximumLength {maximumLength}; only a TextField or TextArea takes one, and it must be positive.", line);
        if (control.IsReadOnly && !takesText)
            throw OnlyFor(name, "readOnly", "a TextField or TextArea", line);
        if (control.IsSecure && type != UIControlType.TextField)
            throw OnlyFor(name, "secure", "a TextField", line);
        if (control.IsSelectable && type != UIControlType.List)
            throw OnlyFor(name, "selectable", "a List", line);
        if (control.Follows && type != UIControlType.TextArea)
            throw OnlyFor(name, "follows", "a TextArea", line);

        if (control.ValueRange is not null && type is not (UIControlType.ProgressBar or UIControlType.Slider))
            throw RangeProblem(name, line);
        if (control.Step is { } step)
        {
            if (type != UIControlType.Slider)
                throw OnlyFor(name, "step", "a Slider", line);
            var (lowest, highest) = control.ValueRange ?? (0, 1);
            if (!(step > 0) || step > highest - lowest)
                throw new UIScriptException($"\"{name}\" has a step of {step}: a step is above 0, and no more than the slider's range, {highest - lowest}.", line);
        }
        if (control.Style is { } style && !HasStyle(style))
            throw Unknown(name, "style", style, line);

        ValidateImages(control);
        if (control.Overflow is { } overflow
            && !(type is UIControlType.Text or UIControlType.FormattedText || (type == UIControlType.Button && overflow == UITextOverflow.Shorten)))
            throw new UIScriptException(
                $"\"{name}\" can't have that overflow; a Text or FormattedText takes wrap or shorten, and a Button shorten.", line);

        if (control.Text is { IsReference: true } text && !Strings.ContainsKey(text.Value))
            throw Unknown(name, "text", text.Value, line);
        if (control.Placeholder is { IsReference: true } placeholder && !Strings.ContainsKey(placeholder.Value))
            throw Unknown(name, "placeholder", placeholder.Value, line);
        if (control.Tooltip is { } tooltip && !Strings.ContainsKey(tooltip))
            throw Unknown(name, "tooltip", tooltip, line);

        // A grid doesn't scroll, so every control it holds needs a cell, at the size the document gives it. One in a stack
        // can leave its size to the stack, which makes room for them all.
        if (control is { Grid: { } grid, Frame: { Width: { } width, Height: { } height } })
        {
            var fits = grid.Capacity(width, height);
            if (grid.Contents.Count > fits)
                throw new UIScriptException(
                    $"The grid \"{name}\" holds {grid.Contents.Count} things, but its cells fit {fits}. A grid doesn't scroll, so make it larger or its cells smaller.",
                    line);
        }

        ValidateFrame(control.Frame, name, line);
    }

    /// <summary>
    /// A control's images, and that it has a size. Only a button's image can give it one, since a checkbox's is its box
    /// without the label. In a stack, only a height is needed, and not even that where the contents have one.
    /// </summary>
    private void ValidateImages(UIControl control)
    {
        var (name, type, line) = (control.Name, control.Type, control.Line);
        if (control.Image is not null && type is not (UIControlType.Button or UIControlType.Checkbox))
            throw OnlyFor(name, "image", "a Button or Checkbox", line);
        if (control.CheckedImage is not null && type != UIControlType.Checkbox)
            throw OnlyFor(name, "checkedImage", "a Checkbox", line);
        if (type == UIControlType.Checkbox && (control.Image is null) != (control.CheckedImage is null))
            throw new UIScriptException($"\"{name}\" needs both image and checkedImage, or neither.", line);
        foreach (var (attribute, value) in new[] { ("image", control.Image), ("checkedImage", control.CheckedImage) })
        {
            if (value is not null && !HasImage(value))
                throw Unknown(name, attribute, value, line);
        }

        if (type == UIControlType.Button && control.Image is not null)
            return;
        var stacked = control.Place.IsStacked;
        if (control.Frame.Width is null && !stacked)
            throw new UIScriptException($"\"{name}\" needs a width and a height.", line);
        var hasOwnHeight = type is UIControlType.Text or UIControlType.FormattedText or UIControlType.Grid;
        if (control.Frame.Height is null && !(stacked && hasOwnHeight))
            throw new UIScriptException(stacked ? $"\"{name}\" needs a height." : $"\"{name}\" needs a width and a height.", line);
    }

    private static void ValidateFrame(UIFrame frame, string owner, int line)
    {
        if (frame.Width < 0 || frame.Height < 0)
            throw new UIScriptException($"\"{owner}\" has a negative width or height.", line);
    }

    private static void Unique(HashSet<string> names, string name, int line)
    {
        if (!names.Add(name))
            throw Duplicate(name, line);
    }

    private static UIScriptException Duplicate(string name, int line) =>
        new($"The name \"{name}\" is used more than once.", line);

    private static UIScriptException Unknown(string owner, string property, string reference, int line) =>
        new($"\"{owner}\" has {property}=\"{reference}\", which isn't declared.", line);

    private static UIScriptException OnlyFor(string owner, string attribute, string kind, int line) =>
        new($"\"{owner}\" can't have {attribute}; only {kind} takes it.", line);

    /// <summary>What a control in a grid can't have, since its cell places it.</summary>
    public static readonly IReadOnlyList<string> GridPlacedAttributes =
        ["x", "y", "width", "height", "edgeOffsetLeft", "edgeOffsetRight", "edgeOffsetTop", "edgeOffsetBottom", "centerOffsetX", "centerOffsetY"];

    /// <summary>What something in a stack can't have, since the stack places it. It can still ask for a size.</summary>
    public static readonly IReadOnlyList<string> StackPlacedAttributes =
        ["x", "y", "edgeOffsetLeft", "edgeOffsetRight", "edgeOffsetTop", "edgeOffsetBottom", "centerOffsetX", "centerOffsetY"];

    /// <summary>What something on a scrolling page can't have, since the page has no bottom, and so no middle, of its own.</summary>
    public static readonly IReadOnlyList<string> PagePlacedAttributes = ["edgeOffsetBottom", "centerOffsetY"];

    /// <summary>A grid's cells: their size and the room between them. Its controls join it as they're read.</summary>
    private static UIGridLayout ReadGrid(Attributes reader, string name, int line)
    {
        var width = reader.RequiredNumber("cellWidth");
        var height = reader.RequiredNumber("cellHeight");
        var spacing = reader.Number("spacing") ?? UIGridLayout.DefaultSpacing;
        if (width <= 0 || height <= 0 || spacing < 0)
            throw new UIScriptException(
                $"\"{name}\" needs a cellWidth and cellHeight above 0, and a spacing of 0 or more.", line);
        return new UIGridLayout(width, height, spacing, []);
    }

    /// <summary>Why a document scrolling a list by hand is refused, and what to do instead.</summary>
    private const string ScrollingRemoved =
        "Lists and text areas show their own scroll bars, so nothing scrolls them by hand any more; remove it.";

    private static UIScriptException RangeProblem(string owner, int line) =>
        new($"\"{owner}\" has a minValue and maxValue that don't fit: only a ProgressBar or a Slider takes them, and minValue must be below maxValue.", line);

    // A style's colors, each attribute's name after the prefix: textColor, or with "dark", darkTextColor.
    private static UIStyleColors ReadColors(Attributes reader, string prefix)
    {
        string Name(string color) => prefix.Length == 0 ? color : prefix + char.ToUpperInvariant(color[0]) + color[1..];
        return new UIStyleColors(
            reader.StyleColor(Name("textColor")),
            reader.StyleColor(Name("selectedTextColor")),
            reader.StyleColor(Name("highlightedTextColor")),
            reader.StyleColor(Name("disabledTextColor")),
            reader.StyleColor(Name("backgroundColor")),
            reader.StyleColor(Name("selectedBackgroundColor")),
            reader.StyleColor(Name("borderColor")),
            reader.StyleColor(Name("fillColor")));
    }

    private static UIMenuRole? ParseMenuRole(string value) => value switch
    {
        "file" => UIMenuRole.File,
        "edit" => UIMenuRole.Edit,
        "view" => UIMenuRole.View,
        "help" => UIMenuRole.Help,
        _ => null,
    };

    private static UIColorRole? ParseColorRole(string value) => value switch
    {
        "text" => UIColorRole.Text,
        "secondaryText" => UIColorRole.SecondaryText,
        "disabledText" => UIColorRole.DisabledText,
        "highlightedText" => UIColorRole.HighlightedText,
        "accent" => UIColorRole.Accent,
        "panel" => UIColorRole.Panel,
        "inputBackground" => UIColorRole.InputBackground,
        "border" => UIColorRole.Border,
        "selection" => UIColorRole.Selection,
        "good" => UIColorRole.Good,
        "warning" => UIColorRole.Warning,
        _ => null,
    };

    private static UIFontSizeRole? ParseSizeRole(string value) => value switch
    {
        "caption" => UIFontSizeRole.Caption,
        "body" => UIFontSizeRole.Body,
        "title" => UIFontSizeRole.Title,
        "largeTitle" => UIFontSizeRole.LargeTitle,
        _ => null,
    };

    private static UIFont? ParseFont(string value) => value switch
    {
        "interface" => UIFont.Interface,
        "monospace" => UIFont.Monospace,
        "title" => UIFont.Title,
        _ => null,
    };

    private static UITextAlignment? ParseAlignment(string value) => value switch
    {
        "left" => UITextAlignment.Left,
        "center" => UITextAlignment.Center,
        "right" => UITextAlignment.Right,
        _ => null,
    };

    private static UITextOverflow? ParseOverflow(string value) => value switch
    {
        "wrap" => UITextOverflow.Wrap,
        "shorten" => UITextOverflow.Shorten,
        _ => null,
    };

    private static UIStackAlignment? ParseStackAlignment(string value) => value switch
    {
        "top" => UIStackAlignment.Top,
        "center" => UIStackAlignment.Center,
        "bottom" => UIStackAlignment.Bottom,
        _ => null,
    };

    /// <summary>Reads one element's attributes as typed values, and tracks which ones were read.</summary>
    private sealed class Attributes(FlatXmlElement element)
    {
        private readonly HashSet<string> used = [];

        public string? String(string attribute)
        {
            used.Add(attribute);
            return element[attribute];
        }

        public string RequiredString(string attribute) => String(attribute) ?? throw Missing(attribute);

        public int? Integer(string attribute)
        {
            if (String(attribute) is not { } value)
                return null;
            return int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
                ? number
                : throw Invalid(attribute, value);
        }

        public int RequiredInteger(string attribute) => Integer(attribute) ?? throw Missing(attribute);

        public float? Number(string attribute)
        {
            if (String(attribute) is not { } value)
                return null;
            const NumberStyles Style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
            return float.TryParse(value, Style, CultureInfo.InvariantCulture, out var number) && float.IsFinite(number)
                ? number
                : throw Invalid(attribute, value);
        }

        public float RequiredNumber(string attribute) => Number(attribute) ?? throw Missing(attribute);

        public bool? Boolean(string attribute) => String(attribute) switch
        {
            null => null,
            "true" => true,
            "false" => false,
            var value => throw Invalid(attribute, value),
        };

        public T? Enum<T>(string attribute, Func<string, T?> parse)
            where T : struct
        {
            if (String(attribute) is not { } value)
                return null;
            return parse(value) ?? throw Invalid(attribute, value);
        }

        public UIColor? Color(string attribute)
        {
            if (String(attribute) is not { } value)
                return null;

            var digits = value.StartsWith('#') ? value[1..] : null;
            if (digits is not { Length: 6 or 8 } || !IsHex(digits)
                || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number))
                throw Invalid(attribute, value);

            var rgba = digits.Length == 6 ? (number << 8) | 0xFF : number;
            return new UIColor((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
        }

        /// <summary>A style's color: written as a color, or a role's name.</summary>
        public UIStyleColor? StyleColor(string attribute)
        {
            if (String(attribute) is not { } value)
                return null;
            if (!value.StartsWith('#'))
            {
                return ParseColorRole(value) is { } role
                    ? UIStyleColor.FromRole(role)
                    : throw new UIScriptException(
                        $"{attribute}=\"{value}\" isn't a color: use #RRGGBB, #RRGGBBAA, or a role such as secondaryText.",
                        element.Line);
            }

            return UIStyleColor.Literal(Color(attribute)!.Value);
        }

        /// <summary>A style's text size: points, or a role's name.</summary>
        public UIStyleSize? Size(string attribute)
        {
            if (String(attribute) is not { } value)
                return null;
            if (ParseSizeRole(value) is { } role)
                return UIStyleSize.FromRole(role);
            return Integer(attribute) is { } points
                ? UIStyleSize.Points(points)
                : null;
        }

        public UIText? Text(string literal, string reference) => (String(literal), String(reference)) switch
        {
            (null, null) => null,
            ({ } value, null) => UIText.Literal(value),
            (null, { } name) => UIText.Reference(name),
            _ => throw new UIScriptException(
                $"<{element.Name}> can't have both {literal} and {reference}; use one.", element.Line),
        };

        /// <summary>A menu's or menu item's title, or the name of the string it comes from and an empty title.</summary>
        public (string Title, string? String) Title() => Text("title", "string") switch
        {
            { IsReference: false } title => (title.Value, null),
            { } name => ("", name.Value),
            null => throw Missing("title"),
        };

        public char? Hotkey(string attribute)
        {
            if (String(attribute) is not { } value)
                return null;
            return value.Length == 1 && char.IsAsciiLetterOrDigit(value[0]) ? value[0] : throw Invalid(attribute, value);
        }

        /// <summary>A shortcut such as <c>Ctrl+N</c> or <c>Ctrl+Shift+S</c>: modifiers, then one letter or digit.</summary>
        public UIShortcut? Shortcut(string attribute)
        {
            if (String(attribute) is not { } value)
                return null;

            var parts = value.Split('+');
            var key = parts[^1];
            if (key.Length != 1 || !char.IsAsciiLetterOrDigit(key[0]))
                throw Invalid(attribute, value);

            bool control = false, shift = false, alt = false;
            for (var index = 0; index < parts.Length - 1; index++)
            {
                // Each modifier once, so Ctrl+Ctrl+N is refused rather than read as Ctrl+N.
                var seen = parts[index] switch
                {
                    "Ctrl" => Set(ref control),
                    "Shift" => Set(ref shift),
                    "Alt" => Set(ref alt),
                    _ => false,
                };
                if (!seen)
                    throw Invalid(attribute, value);
            }

            // Without Ctrl or Alt, a shortcut would take the letter from whatever's being typed.
            if (!control && !alt)
                throw new UIScriptException(
                    $"The shortcut \"{value}\" needs Ctrl or Alt, so it doesn't take a letter being typed.", element.Line);

            return new UIShortcut(control, shift, alt, char.ToUpperInvariant(key[0]));
        }

        public UIScriptException Missing(string attribute) =>
            new($"<{element.Name}> needs {attribute}=\"...\".", element.Line);

        public UIScriptException Invalid(string attribute, string value) =>
            new($"<{element.Name}> has {attribute}=\"{value}\", which isn't a valid value.", element.Line);

        public UIScriptException Conflicting(string attribute, string other) =>
            new($"<{element.Name}> can't have both {attribute} and {other}; use one.", element.Line);

        /// <summary>The attributes nothing read, sorted by name, as Hudini lists them.</summary>
        public IEnumerable<UIIgnoredAttribute> Unused()
        {
            List<UIIgnoredAttribute> unused = [];
            foreach (var (name, _) in element.Attributes)
            {
                if (!used.Contains(name))
                    unused.Add(new UIIgnoredAttribute(element.Name, name, element.Line));
            }

            unused.Sort((left, right) => string.CompareOrdinal(left.Attribute, right.Attribute));
            return unused;
        }

        /// <summary>Sets a flag that wasn't set yet, and says whether it wasn't.</summary>
        private static bool Set(ref bool flag)
        {
            if (flag)
                return false;
            flag = true;
            return true;
        }

        private static bool IsHex(string digits)
        {
            foreach (var digit in digits)
            {
                if (!char.IsAsciiHexDigit(digit))
                    return false;
            }

            return true;
        }
    }
}
