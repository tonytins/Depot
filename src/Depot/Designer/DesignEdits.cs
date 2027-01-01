using System.Globalization;
using Depot.Interface;
using Depot.Interface.Xml;
using Depot.Rendering;

namespace Depot.Designer;

/// <summary>A control the library adds: its element, and the size and text it starts with.</summary>
/// <param name="Element">The element, such as <c>Button</c>.</param>
/// <param name="Text">The text it starts with, or <see langword="null"/> for a control that shows none.</param>
/// <param name="Scene">The scene an <c>Instance</c> places, by its path from the document, or <see langword="null"/> for anything else.</param>
public sealed record LibraryControl(string Element, int Width, int Height, string? Text, string? Scene = null);

/// <summary>
/// The designer's edits beyond a frame: adding from the library, duplicating, moving an element in front of or behind
/// the others, and moving it in and out of what holds others. Deleting is <see cref="UIDocument.RemoveElement"/> itself. Each gives the edited document and
/// the element to select after it, and each is refused, with Hudini's reason, when Hudini wouldn't read the result.
/// </summary>
public static class DesignEdits
{
    /// <summary>The room left between a new control and one already there, and how far a copy is set off from its original.</summary>
    public const int Step = 8;

    /// <summary>How far an arrow key moves something with Shift held.</summary>
    public const int BigNudge = 10;

    // The height an empty stack is given when finding room, since it has none until something's in it.
    private const int EmptyStackHeight = 24;

    /// <summary>The size a new picture is drawn at.</summary>
    private const int PictureSize = 64;

    /// <summary>How many placeholder buttons a new grid starts with, so it shows something to design.</summary>
    public const int NewGridControls = 3;

    // A new grid's cells: wide enough for a placeholder button's text.
    private const int NewCellWidth = 64;
    private const int NewCellHeight = 32;

    /// <summary>
    /// The controls the library offers, in the order it lists them: every one Hudini draws. A grid comes with
    /// <see cref="NewGridControls"/> placeholder buttons.
    /// </summary>
    public static IReadOnlyList<LibraryControl> Library { get; } =
    [
        new("Text", 100, 20, "Text"),
        new("FormattedText", 160, 40, "Formatted text"),
        new("Button", 80, 24, "Button"),
        new("Checkbox", 120, 20, "Checkbox"),
        new("Popup", 140, 24, null),
        new("TextField", 140, 24, null),
        new("TextArea", 180, 100, null),
        new("List", 140, 120, null),
        new("ProgressBar", 140, 12, null),
        new("Slider", 140, 20, null),
        new("Region", 100, 60, null),
        // Three cells across and two rows down, 8 apart, Hudini's spacing when a grid doesn't say: room for its
        // placeholders and three more, since a grid doesn't scroll.
        new("Grid", (NewGridControls * NewCellWidth) + ((NewGridControls - 1) * 8), (2 * NewCellHeight) + 8, null),
    ];

    /// <summary>
    /// What holds and lays out other things, in the order the library lists them. Each starts empty, and what's added
    /// while it's selected goes in it. A form has no size, and a stack no height.
    /// </summary>
    public static IReadOnlyList<LibraryControl> Layout { get; } =
    [
        new("VStack", 160, 0, null),
        new("HStack", 240, 0, null),
        new("Box", 160, 80, null),
        new("Scroll", 200, 160, null),
        new("Form", 0, 0, null),
    ];

    /// <summary>The room between a stack and a new box around it.</summary>
    private const int BoxPadding = 8;

    /// <summary>The parts of a window that aren't controls, which the library adds too.</summary>
    public static IReadOnlyList<(string Element, string Title)> Parts { get; } =
    [
        ("Visual", Words.Get(TextKeys.PartPicture)),
        ("ToolbarItem", Words.Get(TextKeys.PartToolbarItem)),
        ("TitleField", Words.Get(TextKeys.PartTitleField)),
    ];

    /// <summary>
    /// Adds a control, one of the <see cref="Layout"/>, or one of the <see cref="Parts"/>, named after its kind
    /// (<c>button</c>, <c>button2</c>, and so on). It goes in what's selected if that can hold it, or else beside it,
    /// in the nearest thing around it that can. Where it has a place of its own, that's the middle of what it's in, or
    /// the nearest room under or over what's there already. A box added with a stack selected goes around the stack.
    /// </summary>
    /// <param name="selected">What's selected, or <see langword="null"/> to add directly to the document.</param>
    /// <param name="map">Where things were drawn, or <see langword="null"/> to go by what the document says.</param>
    /// <exception cref="ArgumentException">The library has no such element.</exception>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result, such as a second title field.</exception>
    public static (UIDocument Document, int Element) Add(UIDocument document, string element, int? selected = null, DesignMap? map = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(element);
        if (!document.IsEditable)
            throw new InvalidOperationException("Only a document Hudini reads can be edited.");
        var end = document.Xml!.Children.Count;
        switch (element)
        {
            case "ToolbarItem":
                return Insert(document, end, element, [new("name", UniqueName(document, "item")), new("title", "Item")]);
            case "TitleField":
                return Insert(document, end, element, [new("name", UniqueName(document, "title")), new("placeholder", "Title")]);
            case "Visual":
                return AddPicture(document, selected, map);
            case "Box" when selected is { } stack && FrameEdit.IsStack(Child(document, stack).Name):
                return AddBoxAround(document, stack);
        }

        return Add(document, LibraryItem(element) ?? throw new ArgumentException($"The library has no <{element}>.", nameof(element)), selected, map);
    }

    /// <summary>Adds something from the library, or a scene, in or beside what's selected.</summary>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result.</exception>
    public static (UIDocument Document, int Element) Add(UIDocument document, LibraryControl part, int? selected = null, DesignMap? map = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(part);
        var (parent, index) = PlaceFor(document, part.Element, selected);
        return AddIn(document, part, parent, index, FreePlace(document, parent, part.Width, part.Height, map));
    }

    /// <summary>
    /// Adds one of the <see cref="Library"/> or the <see cref="Layout"/>, a picture, or a scene, where it was dropped: at a
    /// place in a stack or a grid, around a stack for a box, or with its top left at a point.
    /// </summary>
    /// <param name="selected">What's selected, whose tab, pane, or form something dropped at a point goes in.</param>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result, such as a grid with no cell left.</exception>
    public static (UIDocument Document, int Element) AddAt(UIDocument document, LibraryControl part, DropPlace place, DesignMap map, int? selected)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(part);
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(map);
        var xml = document.Xml ?? throw new InvalidOperationException("Only a document Hudini reads can be edited.");
        if (place.Kind == DropKind.Around)
            return AddBoxAround(document, place.Parent);

        int parent, index;
        (int X, int Y) at = default;
        if (place.Kind == DropKind.Among)
        {
            var siblings = xml.ChildrenOf(place.Parent);
            (parent, index) = (place.Parent, place.Index < siblings.Length ? siblings[place.Index] : xml.End(place.Parent));
        }
        else
        {
            (parent, index) = place.Parent != UIDocument.Root ? (place.Parent, xml.End(place.Parent)) : FreePlaceFor(document, part.Element, selected);
            var (left, top) = parent != UIDocument.Root && NearestPage(document, parent) is { } page
                ? PageOrigin(document, page, map) : (map.Content.X, map.Content.Y);
            at = ((int)MathF.Round(place.Line.X - left), (int)MathF.Round(place.Line.Y - top));
        }

        if (part.Element != "Visual")
            return AddIn(document, part, parent, index, at);

        return InsertPicture(document, parent, index, at);
    }

    /// <summary>Something the tray offers, at the size it starts at.</summary>
    public static LibraryControl Part(string element) => LibraryItem(element) ?? new LibraryControl(element, PictureSize, PictureSize, null);

    /// <summary>
    /// Moves an element to a place in a stack or a grid, its own or another, and gives up what it said about its place
    /// that the stack or grid now decides.
    /// </summary>
    /// <returns>The document as it was, when that's where the element is.</returns>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result, such as a grid with no cell left.</exception>
    public static (UIDocument Document, int Element) MoveTo(UIDocument document, int element, DropPlace place, DesignMap? map)
    {
        ArgumentNullException.ThrowIfNull(place);
        var moved = Child(document, element);
        var index = element;
        var to = place.Index;
        if (moved.Parent == place.Parent)
        {
            var now = Array.IndexOf(document.Xml!.ChildrenOf(place.Parent), element);
            // The places just before and just after it are both where it is.
            to = to > now ? to - 1 : to;
        }
        else
        {
            (document, index) = document.MoveInto(element, place.Parent, PlaceIn(document, element, place.Parent, map));
        }

        var parent = document.Xml!.Children[index].Parent;
        var siblings = document.Xml.ChildrenOf(parent);
        if (to >= siblings.Length || siblings[to] == index)
            return (document, index);
        var placed = document.MoveElement(index, siblings[to]);
        return (placed, placed.Xml!.ChildrenOf(parent)[to]);
    }

    private static (UIDocument, int) AddIn(UIDocument document, LibraryControl control, int parent, int index, (int X, int Y) at)
    {
        var element = control.Element;
        if (control.Scene is { } scene)
        {
            // A size it doesn't say is the scene's, so it follows the scene's when that changes. A row shares out its room
            // among what says none, which isn't what was made.
            var isInRow = parent != UIDocument.Root && document.Xml!.Children[parent].Name == "HStack";
            return Insert(document, index, element,
                [
                    new("name", UniqueName(document, NameFor(scene))),
                    new("scene", scene),
                    .. NewFrame(document, parent, element, control.Width, control.Height, at)
                        .Where(each => each.Key is "x" or "y" || (isInRow && each.Key == "width")),
                ],
                parent);
        }

        if (element == "Button" && parent != UIDocument.Root && document.Xml!.Children[parent].Name == "Grid")
            return AddToGrid(document, parent, index);

        List<KeyValuePair<string, string>> attributes =
        [
            new("name", UniqueName(document, char.ToLowerInvariant(element[0]) + element[1..])),
            .. element == "Form" ? [] : NewFrame(document, parent, element, control.Width, control.Height, at),
        ];
        if (control.Text is { } text)
            attributes.Add(new("text", text));
        if (element != "Grid")
            return Insert(document, index, element, attributes, parent);

        attributes.Add(new("cellWidth", Number(NewCellWidth)));
        attributes.Add(new("cellHeight", Number(NewCellHeight)));
        var (edited, grid) = Insert(document, index, element, attributes, parent);
        for (var button = 0; button < NewGridControls; button++)
            (edited, _) = AddToGrid(edited, grid, edited.Xml!.End(grid));
        return (edited, grid);
    }

    // What a scene's instance is called: its file's name, without what a name can't have or a property's sets would trip on.
    private static string NameFor(string scene)
    {
        var name = string.Concat(Path.GetFileNameWithoutExtension(scene).Select(letter => char.IsLetterOrDigit(letter) || letter is '-' or '_' ? letter : '-')).Trim('-');
        return name.Length == 0 ? "scene" : name;
    }

    private static LibraryControl? LibraryItem(string element) =>
        Library.Concat(Layout).FirstOrDefault(item => item.Element == element);

    /// <summary>Adds a button to a grid, its text by its place, such as <c>Button 4</c>. Its cell places it, so it has no frame.</summary>
    private static (UIDocument, int) AddToGrid(UIDocument document, int grid, int index)
    {
        var text = "Button " + Number(document.Xml!.ChildrenOf(grid).Length + 1);
        return Insert(document, index, "Button", [new("name", UniqueName(document, "button")), new("text", text)], grid);
    }

    // Goes just before the stack, in what the outermost stack is in, since a box can't be in a stack.
    private static (UIDocument, int) AddBoxAround(UIDocument document, int stack)
    {
        var outermost = OutermostStack(document, stack)!.Value;
        return Insert(document, outermost, "Box",
            [
                new("name", UniqueName(document, "box")),
                new("around", document.Xml!.Children[stack]["name"]!),
                new("padding", Number(BoxPadding)),
            ],
            document.Xml.Children[outermost].Parent);
    }

    /// <summary>
    /// What a new <paramref name="element"/> goes in, and its index there: what's selected, at its end, or the nearest
    /// thing around it that can hold one, just after what's selected.
    /// </summary>
    private static (int Parent, int Index) PlaceFor(UIDocument document, string element, int? selected)
    {
        var xml = document.Xml!;
        var inside = selected;
        for (var at = selected ?? UIDocument.Root; at != UIDocument.Root; at = xml.Children[at].Parent)
        {
            if (UIScriptSchema.CanHold(xml, at, element))
                return (at, inside == at ? xml.End(at) : xml.End(inside!.Value));
            inside = at;
        }

        return (UIDocument.Root, xml.Children.Count);
    }

    // What something dropped at a point goes in: the tab, pane, or form around what's selected, or the document.
    private static (int Parent, int Index) FreePlaceFor(UIDocument document, string element, int? selected)
    {
        var (parent, index) = PlaceFor(document, element, selected);
        while (parent != UIDocument.Root && UIScriptSchema.PlacementInside(document.Xml!, parent) != UIPlacement.Free)
        {
            var around = document.Xml!.Children[parent].Parent;
            (parent, index) = PlaceFor(document, element, around == UIDocument.Root ? null : around);
        }

        return (parent, index);
    }

    /// <summary>
    /// The place and size of something new in <paramref name="parent"/>, as much of it as is its own to say. In a column
    /// it's left as wide as the column, and words are left as tall as they come to.
    /// </summary>
    private static List<KeyValuePair<string, string>> NewFrame(UIDocument document, int parent, string element, int width, int height, (int X, int Y) at)
    {
        var placement = UIScriptSchema.PlacementInside(document.Xml!, parent);
        var isStack = FrameEdit.IsStack(element);
        List<KeyValuePair<string, string>> frame = [];
        switch (placement)
        {
            case UIPlacement.InGrid:
                return frame;
            case UIPlacement.InStack:
                var isWords = element is "Text" or "FormattedText";
                if (element == "Visual" || (document.Xml!.Children[parent].Name == "HStack" && !isWords && !isStack))
                    frame.Add(new("width", Number(width)));
                if (!isWords && !isStack && element != "Grid")
                    frame.Add(new("height", Number(height)));
                return frame;
            default:
                frame.AddRange([new("x", Number(at.X)), new("y", Number(at.Y)), new("width", Number(width))]);
                if (!isStack)
                    frame.Add(new("height", Number(height)));
                return frame;
        }
    }

    /// <summary>
    /// Copies an element just after it, with everything in it, each with a new name. One with a place of its own is set
    /// off down and right; what a stack or grid places goes next in it. What names something else in the copy, such as
    /// a form's submit button, names the copied one. Comments aren't copied, and each element is written on one line.
    /// </summary>
    /// <exception cref="ArgumentException">The element has no name, so a copy couldn't be told apart, such as the window.</exception>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result, such as a second title field.</exception>
    public static (UIDocument Document, int Element) Duplicate(UIDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        var original = Child(document, element);
        if (original["name"] is null)
            throw new ArgumentException($"<{original.Name}> has no name, so it can't be copied.", nameof(element));

        var xml = document.Xml!;
        var end = xml.End(element);
        var taken = NamesIn(document);
        Dictionary<string, string> copyNames = [];
        for (var index = element; index < end; index++)
        {
            if (xml.Children[index]["name"] is { } name && !copyNames.ContainsKey(name))
                copyNames[name] = UniqueName(taken, TrimNumber(name));
        }

        List<UINewElement> copies = [];
        for (var index = element; index < end; index++)
        {
            // The copies follow the originals in the same order, so each is as far from its original as the first.
            var source = xml.Children[index];
            var attributes = source.Attributes.Select(each =>
                (each.Key == "name" || NamesSomethingPlaced(source.Name, each.Key)) && copyNames.TryGetValue(each.Value, out var name)
                    ? new KeyValuePair<string, string>(each.Key, name)
                    : each);
            copies.Add(new UINewElement(
                index + end - element, source.Name, [.. attributes], index == element ? source.Parent : source.Parent + end - element));
        }

        var edited = document.InsertElements(copies);
        if (FrameEdit.IsMovable(edited, end))
            edited = FrameEdit.Apply(edited, end, new FrameRect(0, 0, 0, 0), new FrameChange(Step, Step, 0, 0));
        return (edited, end);
    }

    // Whether an attribute names something with a place in the document, rather than a resource such as a style.
    private static bool NamesSomethingPlaced(string element, string attribute) =>
        UIScriptSchema.Find(element, attribute)?.RefersTo is "Button" or "Stack" or "Tab" or "Pane";

    /// <summary>
    /// What <see cref="MoveIn"/> would move an element into: the nearest thing before it, beside it, that can hold it,
    /// or else the nearest after; <see langword="null"/> when there's none.
    /// </summary>
    public static int? HolderBeside(UIDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        var moved = Child(document, element);
        var xml = document.Xml!;
        var siblings = xml.ChildrenOf(moved.Parent);
        var place = Array.IndexOf(siblings, element);
        foreach (var beside in siblings[..place].Reverse().Concat(siblings[(place + 1)..]))
        {
            if (UIScriptSchema.CanHold(xml, beside, moved.Name))
                return beside;
        }

        return null;
    }

    /// <summary>Whether <see cref="MoveOut"/> can move an element: it's in something, and what's around that can hold it.</summary>
    public static bool CanMoveOut(UIDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        var parent = Child(document, element).Parent;
        return parent != UIDocument.Root
            && UIScriptSchema.CanHold(document.Xml!, document.Xml!.Children[parent].Parent, document.Xml.Children[element].Name);
    }

    /// <summary>
    /// Moves an element into <see cref="HolderBeside"/>, after what's already there. On a page it stays where it was
    /// drawn; a stack or a grid places it.
    /// </summary>
    /// <param name="map">Where things were drawn, or <see langword="null"/> when they haven't been.</param>
    /// <exception cref="ArgumentException">There's nothing beside it to move it into.</exception>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result, such as a grid with no cell left.</exception>
    public static (UIDocument Document, int Element) MoveIn(UIDocument document, int element, DesignMap? map)
    {
        var holder = HolderBeside(document, element)
            ?? throw new ArgumentException($"There's nothing beside <{Child(document, element).Name}> to move it into.", nameof(element));
        return document.MoveInto(element, holder, PlaceIn(document, element, holder, map));
    }

    /// <summary>
    /// Moves an element out of what it's in, to just after it. What a stack or a grid placed keeps the place and size it
    /// was drawn at, or goes in the middle if it wasn't.
    /// </summary>
    /// <param name="map">Where things were drawn, or <see langword="null"/> when they haven't been.</param>
    /// <exception cref="ArgumentException">It isn't in anything it can leave.</exception>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result.</exception>
    public static (UIDocument Document, int Element) MoveOut(UIDocument document, int element, DesignMap? map)
    {
        if (!CanMoveOut(document, element))
            throw new ArgumentException($"<{Child(document, element).Name}> isn't in anything it can leave.", nameof(element));
        var xml = document.Xml!;
        return document.MoveOut(element, PlaceIn(document, element, xml.Children[xml.Children[element].Parent].Parent, map));
    }

    /// <summary>
    /// Sets an attribute as the inspector does, or removes it for <see langword="null"/>, along with what has to change
    /// with it: what names an element follows its name, a smallest width comes and goes with a smallest height, and a box
    /// gives up its place to go around a stack, and takes the one it was drawn at when it no longer does.
    /// </summary>
    /// <param name="kindOf">What a property of a placed scene takes, as <see cref="UIDocument.Rename"/> asks.</param>
    /// <exception cref="ArgumentException"><paramref name="attribute"/> isn't an attribute name.</exception>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result.</exception>
    public static UIDocument SetAttribute(
        UIDocument document, int element, string attribute, string? value, DesignMap? map, Func<UIInstance, string, UIPropertyKind?>? kindOf = null)
    {
        var target = Child(document, element);
        if (attribute == "name" && value is not null)
            return document.Rename(element, value, kindOf);
        if (attribute is "minWidth" or "minHeight" && UIScriptSchema.Roots.Contains(target.Name))
        {
            // Hudini wants both or neither, so the other starts at the size it's designed at, and goes when this does.
            var (other, size) = attribute == "minWidth" ? ("minHeight", "height") : ("minWidth", "width");
            return document.SetAttributes(element, [new(attribute, value), new(other, value is null ? null : target[other] ?? target[size])]);
        }

        if (target.Name != "Box" || attribute != "around" || (value is null) == (target["around"] is null))
            return value is null ? document.RemoveAttribute(element, attribute) : document.SetAttribute(element, attribute, value);

        return document.SetAttributes(element, value is null
            ? [new("around", null), new("padding", null), .. DrawnPlace(document, element, target.Parent, map)]
            : [.. UIScriptSchema.DecidedBy(UIPlacement.AroundStack).Select(name => new KeyValuePair<string, string?>(name, null)), new("around", value)]);
    }

    /// <summary>
    /// What an element has to say about its place to be in <paramref name="parent"/>, besides what it says now: where it
    /// was drawn, when it's placed by something else until now or its place is measured from somewhere else.
    /// </summary>
    private static List<KeyValuePair<string, string?>> PlaceIn(UIDocument document, int element, int parent, DesignMap? map)
    {
        // A form has no place, and what isn't drawn has none either.
        if (FrameEdit.Placement(document, element) is not { } now)
            return [];
        var next = UIScriptSchema.PlacementInside(document.Xml!, parent);
        switch (next)
        {
            case UIPlacement.InGrid:
                return [];
            case UIPlacement.InStack:
                // Its cell gave it a height, which a stack doesn't.
                return now == UIPlacement.InGrid ? [.. DrawnPlace(document, element, parent, map).Where(each => each.Key == "height")] : [];
            default:
                return now == next || now == UIPlacement.AroundStack ? [] : DrawnPlace(document, element, parent, map);
        }
    }

    // An element's place and size as it was drawn, measured from where places in parent are.
    private static List<KeyValuePair<string, string?>> DrawnPlace(UIDocument document, int element, int parent, DesignMap? map)
    {
        var target = Child(document, element);
        float x, y, width, height;
        if (map?.BoundsOf(element) is { } bounds)
        {
            var (left, top) = Origin(document, element, parent, map);
            (x, y, width, height) = (bounds.X - left, bounds.Y - top, bounds.Width, bounds.Height);
        }
        else
        {
            var size = LibraryItem(target.Name) ?? new LibraryControl(target.Name, PictureSize, PictureSize, null);
            var (middle, centre) = FreePlace(document, parent, size.Width, size.Height, map);
            (x, y, width, height) = (middle, centre, size.Width, size.Height);
        }

        List<KeyValuePair<string, string?>> place = [new("x", FrameEdit.Write(MathF.Round(x))), new("y", FrameEdit.Write(MathF.Round(y)))];
        if (target["width"] is null)
            place.Add(new("width", FrameEdit.Write(MathF.Round(width))));
        if (target["height"] is null && !FrameEdit.IsStack(target.Name))
            place.Add(new("height", FrameEdit.Write(MathF.Round(height))));
        return place;
    }

    // Where places in parent are measured from, on the canvas. A page may be scrolled, which a stack on it shows: it's
    // drawn as far from its own place as the page's top is from the origin.
    private static (float X, float Y) Origin(UIDocument document, int element, int parent, DesignMap map)
    {
        var origin = NearestPage(document, parent) is { } page && map.BoundsOf(page) is { } room ? (room.X, room.Y) : (map.Content.X, map.Content.Y);
        if (OutermostStack(document, element) is not { } stack || map.BoundsOf(stack) is not { } drawn)
            return origin;
        var written = Child(document, stack);
        bool IsPlain(params string[] offsets) => offsets.All(offset => written[offset] is null);
        if (IsPlain("edgeOffsetLeft", "edgeOffsetRight", "centerOffsetX") && FrameEdit.Number(written["x"]) is { } x)
            origin.X = drawn.X - x;
        if (IsPlain("edgeOffsetTop", "edgeOffsetBottom", "centerOffsetY") && FrameEdit.Number(written["y"]) is { } y)
            origin.Y = drawn.Y - y;
        return origin;
    }

    // Where places on a page are measured from, on the canvas, from anything on it that says its own plainly, since the
    // page may be scrolled. An empty page isn't.
    private static (float X, float Y) PageOrigin(UIDocument document, int page, DesignMap map)
    {
        var xml = document.Xml!;
        for (var at = page + 1; at < xml.End(page); at++)
        {
            var child = xml.Children[at];
            if (FrameEdit.IsMovable(document, at) && map.BoundsOf(at) is { } drawn
                && FrameEdit.Number(child["x"]) is { } x && FrameEdit.Number(child["y"]) is { } y
                && !child.Attributes.Any(each => each.Key.StartsWith("edgeOffset", StringComparison.Ordinal) || each.Key.StartsWith("centerOffset", StringComparison.Ordinal)))
            {
                return (drawn.X - x, drawn.Y - y);
            }
        }

        return map.BoundsOf(page) is { } room ? (room.X, room.Y) : (map.Content.X, map.Content.Y);
    }

    private static int? OutermostStack(UIDocument document, int element)
    {
        int? outermost = null;
        for (var at = element; at != UIDocument.Root; at = document.Xml!.Children[at].Parent)
        {
            if (FrameEdit.IsStack(document.Xml!.Children[at].Name))
                outermost = at;
        }

        return outermost;
    }

    private static int? NearestPage(UIDocument document, int parent)
    {
        for (var at = parent; at != UIDocument.Root; at = document.Xml!.Children[at].Parent)
        {
            if (document.Xml!.Children[at].Name == "Scroll")
                return at;
        }

        return null;
    }

    /// <summary>
    /// Moves a control or visual in front of the next one drawn after it, so it covers it; one already in front stays.
    /// Elements that aren't drawn, such as styles, are passed over. In a grid or a stack, it moves one place later.
    /// </summary>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result.</exception>
    public static (UIDocument Document, int Element) BringForward(UIDocument document, int element) => Restack(document, element, 1);

    /// <summary>
    /// Moves a control or visual behind the one drawn before it; one already at the back stays. In a grid or a stack, it
    /// moves one place earlier.
    /// </summary>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result.</exception>
    public static (UIDocument Document, int Element) SendBackward(UIDocument document, int element) => Restack(document, element, -1);

    /// <summary>A name no element in the document has: <paramref name="stem"/>, or it with the lowest number from 2 that's free.</summary>
    public static string UniqueName(UIDocument document, string stem)
    {
        ArgumentNullException.ThrowIfNull(document);
        return UniqueName(NamesIn(document), stem);
    }

    private static HashSet<string> NamesIn(UIDocument document) =>
        [.. document.Xml?.Children.Select(child => child["name"]).OfType<string>() ?? []];

    // The name is taken from then on, so several can be asked for before any is written.
    private static string UniqueName(HashSet<string> taken, string stem)
    {
        var name = stem;
        for (var number = 2; !taken.Add(name); number++)
            name = stem + number.ToString(CultureInfo.InvariantCulture);
        return name;
    }

    /// <summary>
    /// What an element is in front of or behind: boxes, drawn behind the rest; visuals, behind the controls; controls
    /// and stacks of them; pages, in front of the rest; and toolbar items, whose order is left to right along the title
    /// bar. In a stack or a grid the order is where each goes, so everything there counts alike.
    /// </summary>
    private static string? Layer(UIDocument document, int element)
    {
        var name = Child(document, element).Name;
        if (name == "ToolbarItem")
            return name;
        return FrameEdit.Placement(document, element) switch
        {
            null => null,
            UIPlacement.InStack or UIPlacement.InGrid => "placed",
            _ => name is "Visual" or "Box" or "Scroll" ? name : "control",
        };
    }

    private static (UIDocument, int) Restack(UIDocument document, int element, int direction)
    {
        ArgumentNullException.ThrowIfNull(document);
        var xml = document.Xml ?? throw new InvalidOperationException("Only a document Hudini reads can be edited.");
        if (Layer(document, element) is not { } layer)
            return (document, element);

        var siblings = xml.ChildrenOf(xml.Children[element].Parent);
        for (var place = Array.IndexOf(siblings, element) + direction; place >= 0 && place < siblings.Length; place += direction)
        {
            var index = siblings[place];
            if (Layer(document, index) == layer)
            {
                var moved = document.MoveElement(element, index);
                return (moved, moved.Xml!.ChildrenOf(xml.Children[element].Parent)[place]);
            }
        }

        return (document, element);
    }

    /// <summary>
    /// Adds an <c>&lt;Image&gt;</c> after the other resources and a <c>&lt;Visual&gt;</c> of the same name showing it,
    /// placed as any new control is. Its path is a placeholder to change in the inspector; until then Hudini outlines it
    /// in red.
    /// </summary>
    private static (UIDocument, int) AddPicture(UIDocument document, int? selected, DesignMap? map)
    {
        var (parent, index) = PlaceFor(document, "Visual", selected);
        return InsertPicture(document, parent, index, FreePlace(document, parent, PictureSize, PictureSize, map));
    }

    // Its image goes in first, which moves everything after it along.
    private static (UIDocument, int) InsertPicture(UIDocument document, int parent, int index, (int X, int Y) at)
    {
        var (withImage, name, after) = AddImage(document);
        (parent, index) = (parent >= after ? parent + 1 : parent, index >= after ? index + 1 : index);
        return Insert(withImage, index, "Visual",
            [new("name", name), new("image", name), .. NewFrame(withImage, parent, "Visual", PictureSize, PictureSize, at)], parent);
    }

    // Gives the image's name, which is free for the picture too, and its index, which moved what was there along.
    private static (UIDocument Document, string Name, int Image) AddImage(UIDocument document)
    {
        var xml = document.Xml!;
        var name = UniqueName(document, "picture");
        var after = 0;
        foreach (var child in xml.ChildrenOf(UIDocument.Root))
        {
            if (UIScriptSchema.Roots.Contains(xml.Children[child].Name) || xml.Children[child].Name is "Image" or "String" or "Style")
                after = xml.End(child);
        }

        return (document.InsertElement(after, "Image", [new("name", name), new("path", "picture.png")]), name, after);
    }

    private static (UIDocument, int) Insert(
        UIDocument document, int index, string element, List<KeyValuePair<string, string>> attributes, int parent = UIDocument.Root) =>
        (document.InsertElement(index, element, attributes, parent), index);

    private static FlatXmlElement Child(UIDocument document, int element)
    {
        var children = document.Xml?.Children ?? throw new InvalidOperationException("Only a document Hudini reads can be edited.");
        if (element < 0 || element >= children.Count)
            throw new ArgumentOutOfRangeException(nameof(element), element, "The document has no such element.");
        return children[element];
    }

    /// <summary>
    /// Where something new goes in <paramref name="parent"/>: its middle, or the nearest room under what's there already, or
    /// over it. Where there's neither, it's set off down and right from whatever starts in the middle.
    /// </summary>
    private static (int X, int Y) FreePlace(UIDocument document, int parent, int width, int height, DesignMap? map)
    {
        var page = NearestPage(document, parent);
        var room = document.Script!.Window.Size;
        if (page is { } on && document.Script.Scrolls.FirstOrDefault(each => each.Name == document.Xml!.Children[on]["name"]) is { } scroll)
            room = new UISize(scroll.Frame.Width ?? room.Width, scroll.Frame.Height ?? room.Height);
        // A page goes down as far as what's on it.
        var bottom = page is null ? room.Height : float.PositiveInfinity;
        var x = (int)MathF.Max(0, MathF.Round((room.Width - width) / 2));
        var middle = (int)MathF.Max(0, MathF.Round((room.Height - height) / 2));
        var tall = Math.Max(height, EmptyStackHeight);

        var there = FramesBeside(document, parent, page, map);
        FrameRect? InTheWay(int y) => there.Find(each =>
            each.Frame.X < x + width && each.Frame.X + each.Frame.Width > x && each.Frame.Y < y + tall && each.Frame.Y + each.Frame.Height > y
            && !(each.IsBackdrop && IsAround(each.Frame, new FrameRect(x, y, width, tall)))).Frame;

        for (var y = middle; y == middle || y + tall <= bottom;)
        {
            if (InTheWay(y) is not { } taken)
                return (x, y);
            y = (int)MathF.Ceiling(taken.Y + taken.Height) + Step;
        }

        for (var y = middle; y >= 0;)
        {
            if (InTheWay(y) is not { } taken)
                return (x, y);
            y = (int)MathF.Floor(taken.Y) - Step - tall;
        }

        var start = (X: x, Y: middle);
        // Bounded, since a document has only so many elements.
        for (var tries = 0; tries <= there.Count && there.Exists(each => (each.Frame.X, each.Frame.Y) == start); tries++)
            start = (start.X + Step, start.Y + Step);
        return start;
    }

    // Whether one frame is larger than another and has all of it inside.
    private static bool IsAround(FrameRect frame, FrameRect inside) =>
        frame.X <= inside.X && frame.Y <= inside.Y && frame.X + frame.Width >= inside.X + inside.Width && frame.Y + frame.Height >= inside.Y + inside.Height
        && frame.Width * frame.Height > inside.Width * inside.Height;

    /// <summary>
    /// What's placed on the same page as something in <paramref name="parent"/> would be, where it was drawn, or else where
    /// the document says. Boxes and pictures are what other things are put on, so they're backdrops.
    /// </summary>
    private static List<(FrameRect Frame, bool IsBackdrop)> FramesBeside(UIDocument document, int parent, int? page, DesignMap? map)
    {
        var xml = document.Xml!;
        List<(FrameRect, bool)> frames = [];
        var (left, top) = map is null ? (0, 0) : page is { } on ? PageOrigin(document, on, map) : (map.Content.X, map.Content.Y);
        for (var index = 0; index < xml.Children.Count; index++)
        {
            // What a stack or a grid places is inside it, so that's what's in the way.
            if (FrameEdit.Placement(document, index) is null or UIPlacement.InStack or UIPlacement.InGrid
                || NearestPage(document, xml.Children[index].Parent) != page)
            {
                continue;
            }

            var element = xml.Children[index];
            FrameRect frame;
            if (map?.BoundsOf(index) is { } drawn)
                frame = drawn with { X = drawn.X - left, Y = drawn.Y - top };
            else if (!IsInAnotherPart(xml, index, parent) && FrameEdit.Number(element["x"]) is { } x && FrameEdit.Number(element["y"]) is { } y)
                frame = new FrameRect(x, y, FrameEdit.Number(element["width"]) ?? 0, FrameEdit.Number(element["height"]) ?? 0);
            else
                continue;

            if (FrameEdit.IsStack(element.Name))
                frame = frame with { Height = MathF.Max(frame.Height, EmptyStackHeight) };
            frames.Add((frame, element.Name is "Box" or "Visual"));
        }

        return frames;
    }

    // Whether an element is in a tab or a pane that parent isn't in, which may not be the one shown.
    private static bool IsInAnotherPart(FlatXmlDocument xml, int element, int parent)
    {
        for (var at = xml.Children[element].Parent; at != UIDocument.Root; at = xml.Children[at].Parent)
        {
            if (xml.Children[at].Name is "Tab" or "Pane" && (parent == UIDocument.Root || parent < at || parent >= xml.End(at)))
                return true;
        }

        return false;
    }

    private static string TrimNumber(string name)
    {
        var end = name.Length;
        while (end > 1 && char.IsAsciiDigit(name[end - 1]))
            end--;
        return name[..end];
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
