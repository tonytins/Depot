using System.Globalization;
using Depot.Interface;

namespace Depot.Designer;

/// <summary>Edits about scenes: what a placed one is given, and what a scene lets be changed where it's placed.</summary>
public static class SceneEdits
{
    /// <summary>
    /// Gives a placed scene's property a value, in place of the one it had, or leaves it as the scene has it for
    /// <see langword="null"/>.
    /// </summary>
    /// <param name="kind">What the property takes, or <see langword="null"/> when that isn't known.</param>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result, or the value isn't one the property takes.</exception>
    public static UIDocument SetValue(UIDocument document, int instance, string property, UIPropertyKind? kind, string? value)
    {
        ArgumentNullException.ThrowIfNull(document);
        var xml = document.Xml ?? throw new ArgumentException("The document isn't one Hudini reads.", nameof(document));
        // Hudini only says so once it's drawn, which is too late to keep what was there.
        if (kind == UIPropertyKind.Number && value is not null
            && !(float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && float.IsFinite(number)))
        {
            throw new UIScriptException(Words.Get(TextKeys.InspectorNeedsNumber, value));
        }

        int? set = null;
        foreach (var child in xml.ChildrenOf(instance))
        {
            if (xml.Children[child]["property"] == property)
                set = child;
        }

        return (set, value) switch
        {
            (null, null) => document,
            ({ } given, null) => document.RemoveElement(given),
            // It has one or the other, so a string's name gives way.
            ({ } given, _) => document.SetAttributes(given, [new("string", null), new("value", value)]),
            _ => document.InsertElement(xml.End(instance), "Set", [new("property", property), new("value", value)], instance),
        };
    }

    /// <summary>The name of the property that changes a part of something in a scene, such as <c>text</c>, or <see langword="null"/> for none.</summary>
    public static string? Offered(UIDocument document, int element, string part) =>
        PropertyFor(document, element, part) is { } property ? document.Xml!.Children[property]["name"] : null;

    /// <summary>
    /// Lets a part of something in a scene be changed where the scene is placed, by a property with this name, renames the
    /// property that does, or takes it away for <see langword="null"/>.
    /// </summary>
    /// <returns>The edited document, and the element's index in it.</returns>
    /// <exception cref="UIScriptException">Hudini wouldn't read the result, such as a name that's taken.</exception>
    public static (UIDocument Document, int Element) Offer(UIDocument document, int element, string part, string? name)
    {
        ArgumentNullException.ThrowIfNull(document);
        var property = PropertyFor(document, element, part);
        if (property is { } there)
        {
            return name is null
                ? (document.RemoveElement(there), there < element ? element - 1 : element)
                : (document.Rename(there, name), element);
        }

        if (name is null)
            return (document, element);

        // With the others, or first after the scene itself.
        var xml = document.Xml!;
        var after = 0;
        foreach (var child in xml.ChildrenOf(UIDocument.Root))
        {
            if (xml.Children[child].Name is "Scene" or "Property")
                after = xml.End(child);
        }

        var added = document.InsertElement(after, "Property", [new("name", name), new("sets", $"{xml.Children[element]["name"]}.{part}")]);
        return (added, after <= element ? element + 1 : element);
    }

    private static int? PropertyFor(UIDocument document, int element, string part)
    {
        var children = document.Xml!.Children;
        var sets = $"{children[element]["name"]}.{part}";
        for (var index = 0; index < children.Count; index++)
        {
            if (children[index] is { Name: "Property" } property && property["sets"] == sets)
                return index;
        }

        return null;
    }
}
