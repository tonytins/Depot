using Depot.Interface.Xml;

namespace Depot.Interface;

/// <summary>
/// A scene from a document of its own, placed in this one. What's in the scene is its own business, so nothing here says
/// what that is: <see cref="UIScript"/> reads one document, and never the scenes it places.
/// </summary>
/// <param name="Scene">The scene's path, from the document it's written in, with <c>/</c> between folders.</param>
/// <param name="Frame">Where it is. A size it leaves out is the scene's.</param>
/// <param name="Repeats">Whether it's placed once for each row a game gives it, rather than once.</param>
/// <param name="Values">What it gives the scene's properties.</param>
public sealed record UIInstance(
    string Name, string Scene, UIFrame Frame, int Line, UIPlace Place, bool Repeats, IReadOnlyList<UIPropertyValue> Values);

/// <summary>A value an instance gives one of its scene's properties, from a <c>&lt;Set&gt;</c>.</summary>
public sealed record UIPropertyValue(string Property, UIText Value, int Line);

/// <summary>Something a scene lets whatever places it change.</summary>
/// <param name="Sets">What it changes, such as <c>caption.text</c>.</param>
public sealed record UIProperty(string Name, string Sets, int Line);

/// <summary>What a scene's property takes.</summary>
public enum UIPropertyKind
{
    /// <summary>Words, as written or from a string table.</summary>
    Words,

    /// <summary>The name of an image.</summary>
    Image,

    /// <summary>The name of a style.</summary>
    Style,

    /// <summary>A number.</summary>
    Number,

    /// <summary><c>true</c> or <c>false</c>.</summary>
    Flag,

    /// <summary>Rows, which only a game gives.</summary>
    Rows,
}

/// <summary>Scenes: what one lets others change, and placing one.</summary>
public sealed partial class UIScript
{
    /// <summary>What every instance has without its scene saying so.</summary>
    public static readonly IReadOnlyList<string> InstanceProperties = ["shown", "enabled"];

    // What something other than a placed scene can have that a property changes.
    private static readonly string[] SettableParts = ["text", "image", "style", "value", "selected", "enabled", "shown"];

    /// <summary>What a property takes that changes a part, such as <c>text</c>, or <see langword="null"/> for no such part.</summary>
    public static UIPropertyKind? KindOf(string part) => part switch
    {
        "text" => UIPropertyKind.Words,
        "image" => UIPropertyKind.Image,
        "style" => UIPropertyKind.Style,
        "value" => UIPropertyKind.Number,
        "shown" or "enabled" or "selected" => UIPropertyKind.Flag,
        "rows" => UIPropertyKind.Rows,
        _ => null,
    };

    /// <summary>
    /// The parts of something in the document that a property can change, such as <c>text</c>. A placed scene also has its
    /// own properties, which only its document says.
    /// </summary>
    public IReadOnlyList<string> PartsOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (Instance(name) is not { } placed)
            return [.. SettableParts.Where(part => Has(part, name))];
        return placed.Repeats ? ["rows", .. InstanceProperties] : InstanceProperties;
    }

    /// <summary>The scenes placed in the document, in document order.</summary>
    public IReadOnlyList<UIInstance> Instances { get; private init; } = [];

    /// <summary>What a scene lets whatever places it change, in document order. Only a scene has any.</summary>
    public IReadOnlyList<UIProperty> Properties { get; private init; } = [];

    /// <summary>
    /// The name of what a property <paramref name="sets"/>, such as <c>caption</c> for <c>caption.text</c>, or
    /// <see langword="null"/> when there's no such thing, or it has no such part.
    /// </summary>
    public string? OwnerOf(string sets)
    {
        ArgumentNullException.ThrowIfNull(sets);
        var dot = sets.LastIndexOf('.');
        // A name with a / is inside an instance, where only its own properties reach.
        if (dot < 0 || sets.Contains('/', StringComparison.Ordinal))
            return null;
        var (owner, part) = (sets[..dot], sets[(dot + 1)..]);
        if (Instance(owner) is { } instance)
            // Only its scene says what else it has, and that's read when it's drawn.
            return part.Length > 0 && (!instance.Repeats || part == "rows" || InstanceProperties.Contains(part)) ? owner : null;
        if (Has(part, owner))
            return owner;
        // A property of a placed .uis file has a . of its own, as PriceSlider.value does in stand.PriceSlider.value.
        for (var at = sets.IndexOf('.', StringComparison.Ordinal); at >= 0; at = sets.IndexOf('.', at + 1))
        {
            if (Instance(sets[..at]) is { Repeats: false } placed)
                return placed.Name;
        }

        return null;
    }

    private UIInstance? Instance(string name) => Instances.FirstOrDefault(each => each.Name == name);

    // Whether a part, such as text, is one that what's named has.
    private bool Has(string part, string name)
    {
        var control = Control(name)?.Type;
        return part switch
        {
            "text" => control is UIControlType.Text or UIControlType.FormattedText or UIControlType.Button or UIControlType.Checkbox
                or UIControlType.TextField or UIControlType.TextArea,
            "image" => control == UIControlType.Button || Visuals.Any(each => each.Name == name),
            "style" => control is not (null or UIControlType.Region or UIControlType.Grid) || Boxes.Any(each => each.Name == name),
            "value" => control is UIControlType.Slider or UIControlType.ProgressBar,
            "shown" => control is not null || Visuals.Any(each => each.Name == name) || Boxes.Any(each => each.Name == name)
                || Stacks.Any(each => each.Name == name) || Scrolls.Any(each => each.Name == name) || Forms.Any(each => each.Name == name),
            "enabled" => control is UIControlType.Button or UIControlType.Checkbox or UIControlType.Popup or UIControlType.Slider,
            "selected" => control is UIControlType.Button or UIControlType.Checkbox,
            _ => false,
        };
    }

    private static UIWindow ReadScene(Attributes reader)
    {
        UISize size = new(reader.RequiredNumber("width"), reader.RequiredNumber("height"));
        return new UIWindow(size, ReadMinimum(reader), Role: UIWindowRole.Scene);
    }

    /// <summary>Reads an instance, which has its cell's size in <paramref name="grid"/>. The values in it follow, as they're read.</summary>
    private static UIInstance ReadInstance(Attributes reader, int line, UIPlace place, UIGridLayout? grid, List<UIPropertyValue> values)
    {
        var name = reader.RequiredString("name");
        var scene = reader.RequiredString("scene");
        // So a document works wherever its folder goes.
        if (scene.Length == 0 || scene.StartsWith('/') || scene.Contains(':', StringComparison.Ordinal) || scene.Contains('\\', StringComparison.Ordinal))
            throw new UIScriptException(
                $"\"{name}\" has scene=\"{scene}\"; a scene is named by its path from this document, with / between folders.", line);
        var repeats = reader.Boolean("repeats") ?? false;
        if (repeats && place is { Stack: null, Grid: null })
            throw new UIScriptException($"\"{name}\" can't repeat here: only a stack or a grid gives each row a place.", line);
        var frame = grid is null ? ReadFrame(reader, place) : new UIFrame(0, 0, grid.CellWidth, grid.CellHeight, null);
        return new UIInstance(name, scene, frame, line, place, repeats, values);
    }

    private static UIPropertyValue ReadSet(Attributes reader, int line)
    {
        var property = reader.RequiredString("property");
        var value = reader.Text("value", "string") ?? throw reader.Missing("value");
        return new UIPropertyValue(property, value, line);
    }

    /// <summary>A scene has no bar, no frame, and no place on the screen, so nothing that lives in one.</summary>
    private void ValidateScene()
    {
        if (ToolbarItems.Count > 0)
            throw new UIScriptException("A scene has no title bar, so no toolbar items.", ToolbarItems[0].Line);
        if (TitleField is { } field)
            throw new UIScriptException("A scene has no title bar, so no title field.", field.Line);
        if (Tabs.Count > 0)
            throw new UIScriptException("A scene has no title bar, so no tabs.", Tabs[0].Line);
        if (Sidebar is { } side)
            throw new UIScriptException("A scene can't have a sidebar.", side.Line);
        if (Panes.Count > 0)
            throw new UIScriptException("A scene can't have a sidebar, so no panes.", Panes[0].Line);
        if (Menus.Count > 0)
            throw new UIScriptException("A scene can't have menus.", Menus[0].Line);
    }

    private void ValidateProperties()
    {
        if (Window.Role != UIWindowRole.Scene && Properties is [var misplaced, ..])
            throw new UIScriptException(
                $"The property \"{misplaced.Name}\" is for what places this document, and only a <Scene> can be placed.", misplaced.Line);

        HashSet<string> names = [];
        foreach (var property in Properties)
        {
            if (property.Name.Contains('.', StringComparison.Ordinal) || InstanceProperties.Contains(property.Name))
                throw new UIScriptException(
                    $"A property can't be named \"{property.Name}\": shown and enabled are every scene's, and no name has a . in it.", property.Line);
            Unique(names, property.Name, property.Line);
            if (OwnerOf(property.Sets) is null)
                throw new UIScriptException(
                    $"The property \"{property.Name}\" sets \"{property.Sets}\", which isn't something here and a part it has, such as caption.text.", property.Line);
        }
    }

    // Whether a value suits its property is mostly the scene's to say, and it's read when the document is drawn.
    private void ValidateInstance(UIInstance instance)
    {
        ValidateFrame(instance.Frame, instance.Name, instance.Line);
        HashSet<string> given = [];
        foreach (var set in instance.Values)
        {
            if (!given.Add(set.Property))
                throw new UIScriptException($"\"{instance.Name}\" sets \"{set.Property}\" more than once.", set.Line);
            if (set.Value is { IsReference: true } named && !Strings.ContainsKey(named.Value))
                throw Unknown(instance.Name, "string", named.Value, set.Line);
            if (InstanceProperties.Contains(set.Property) && set.Value is not { IsReference: false, Value: "true" or "false" })
                throw new UIScriptException($"\"{instance.Name}\" sets \"{set.Property}\" to \"{set.Value.Value}\"; use true or false.", set.Line);
            if (instance.Repeats && set.Property == "rows")
                throw new UIScriptException($"\"{instance.Name}\" sets its rows, which only a game can give it.", set.Line);
        }
    }
}
