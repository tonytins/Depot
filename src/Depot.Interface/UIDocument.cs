using System.Text;
using Depot.Interface.Xml;

namespace Depot.Interface;

/// <summary>An element to add to a document, where <see cref="UIDocument.InsertElement"/> takes them.</summary>
public sealed record UINewElement(
    int Index, string Name, IReadOnlyList<KeyValuePair<string, string>> Attributes, int Parent = UIDocument.Root);

/// <summary>
/// A <c>.uix</c> document as an editor holds it: its exact text, where each element and attribute sits in that text,
/// and what Hudini reads from it, short of what Depot doesn't design yet (<see cref="UIScriptSchema.NotDesigned"/>).
/// Edits change the text in place, so everything else in the file (comments, spacing, attribute order, quotes, and
/// entities) stays as it was written, and a document nobody edited is written back byte for byte.
/// </summary>
/// <remarks>
/// A document Hudini refuses still opens, so its text can be fixed, but it can only be edited as text:
/// <see cref="Problem"/> says why, and <see cref="IsEditable"/> is <see langword="false"/>.
/// </remarks>
public sealed class UIDocument
{
    // Strict UTF-8: text that isn't valid UTF-8 couldn't be written back as it was, so it's refused instead.
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>The root element, <c>&lt;UIScript&gt;</c>, wherever an edit takes an element's index.</summary>
    public const int Root = FlatXmlEditor.Root;

    private UIDocument(string text, FlatXmlDocument? xml, UIScript? script, UIScriptException? problem, HudiniAppearance? appearance)
    {
        Appearance = appearance;
        Text = text;
        Xml = xml;
        Script = script;
        Problem = problem;
    }

    /// <summary>The document's text, exactly, including a byte order mark if the file has one.</summary>
    public string Text { get; }

    /// <summary>
    /// The Hudini appearance the document is read with, whose images and styles it may name without declaring, or
    /// <see langword="null"/> for none. Every edit reads the result with it too.
    /// </summary>
    public HudiniAppearance? Appearance { get; }

    /// <summary>
    /// The document's elements with where each sits in <see cref="Text"/>, or <see langword="null"/> when the text
    /// isn't well-formed XML. Its <see cref="FlatXmlDocument.Children"/> are every element in document order, each
    /// before those inside it, and that order is what every edit's element index counts.
    /// </summary>
    public FlatXmlDocument? Xml { get; }

    /// <summary>What Hudini reads from the document, or <see langword="null"/> when it refuses it.</summary>
    public UIScript? Script { get; }

    /// <summary>Why Hudini refuses the document, with the line, or <see langword="null"/> when it reads it.</summary>
    public UIScriptException? Problem { get; }

    /// <summary>
    /// Whether the document can be edited other than as text: only one Hudini reads, so an edit never starts from
    /// a document Hudini would refuse, such as one with a menu.
    /// </summary>
    public bool IsEditable => Script is not null;

    /// <summary>
    /// Reads a document from its text, with the Hudini appearance a game reads it with, if any. Text Hudini refuses
    /// still gives a document, with its <see cref="Problem"/>.
    /// </summary>
    public static UIDocument Read(string text, HudiniAppearance? appearance = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        FlatXmlDocument xml;
        try
        {
            xml = FlatXml.Parse(text, allowNesting: true);
        }
        catch (FlatXmlException exception)
        {
            return new UIDocument(text, null, null, new UIScriptException(exception.Reason, exception.Line), appearance);
        }

        try
        {
            UIScriptSchema.CheckDesignable(xml);
            return new UIDocument(text, xml, UIScript.Build(xml, appearance), null, appearance);
        }
        catch (UIScriptException exception)
        {
            return new UIDocument(text, xml, null, exception, appearance);
        }
    }

    /// <summary>Reads a UTF-8 file, keeping every byte of it, a byte order mark included.</summary>
    /// <exception cref="IOException">The file couldn't be read.</exception>
    /// <exception cref="InvalidDataException">The file isn't UTF-8, so it couldn't be written back unchanged.</exception>
    public static UIDocument Load(string path, HudiniAppearance? appearance = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        var bytes = File.ReadAllBytes(path);
        try
        {
            // GetString keeps a byte order mark as U+FEFF, where reading the file as text would drop it.
            return Read(Utf8.GetString(bytes), appearance);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException($"{path} isn't UTF-8 text.", exception);
        }
    }

    /// <summary>Writes the text to a file as UTF-8, byte for byte as <see cref="Load"/> read it if it's unchanged.</summary>
    /// <exception cref="IOException">The file couldn't be written.</exception>
    /// <exception cref="EncoderFallbackException">The text holds a broken surrogate pair, which UTF-8 can't hold.</exception>
    public void Save(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        File.WriteAllBytes(path, Utf8.GetBytes(Text));
    }

    /// <summary>
    /// Sets an attribute, in place if the element has it, or after its last attribute if not, laid out as the
    /// element's attributes are: on the same line, or each on its own line with the same indentation. Nothing else in
    /// the text changes; a value that already reads as <paramref name="value"/> is left as written.
    /// </summary>
    /// <param name="element">The element's index in <see cref="Xml"/>'s children, or <see cref="Root"/>.</param>
    /// <returns>The edited document; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such element.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> isn't an attribute name.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result, such as a width that isn't a number.</exception>
    public UIDocument SetAttribute(int element, string name, string value) =>
        Finish(FlatXmlEditor.SetAttribute(Text, Editable(), element, name, value));

    /// <summary>
    /// Removes an attribute and the space before it, leaving the rest of the text as it was. Removing an attribute
    /// the element doesn't have changes nothing.
    /// </summary>
    /// <param name="element">The element's index in <see cref="Xml"/>'s children, or <see cref="Root"/>.</param>
    /// <returns>The edited document; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such element.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> isn't an attribute name.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result, such as a window without a width.</exception>
    public UIDocument RemoveAttribute(int element, string name) =>
        Finish(FlatXmlEditor.RemoveAttribute(Text, Editable(), element, name));

    /// <summary>
    /// Sets or removes several attributes of an element at once, for a change that Hudini would refuse halfway through,
    /// such as a box giving up its place to go around a stack.
    /// </summary>
    /// <param name="element">The element's index in <see cref="Xml"/>'s children, or <see cref="Root"/>.</param>
    /// <param name="changes">Each attribute's new value, or <see langword="null"/> to remove it, made in order.</param>
    /// <returns>The edited document; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such element.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result.</exception>
    public UIDocument SetAttributes(int element, IReadOnlyList<KeyValuePair<string, string?>> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        return Finish(Rewrite(Text, Editable(), element, changes).Text);
    }

    /// <summary>
    /// Changes an element's name, and every attribute that names it, such as a button's <c>style</c> or a box's
    /// <c>around</c>, or a scene's <c>sets</c>, which would otherwise name nothing.
    /// </summary>
    /// <param name="element">The element's index in <see cref="Xml"/>'s children.</param>
    /// <param name="kindOf">
    /// What a property of a placed scene takes, for the values that name an image or a style, or <see langword="null"/>
    /// when that isn't known.
    /// </param>
    /// <returns>The edited document; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such element.</exception>
    /// <exception cref="UIScriptException">
    /// Hudini would refuse the result, such as a name that's taken, or a placed scene may use the name and nothing says.
    /// </exception>
    public UIDocument Rename(int element, string name, Func<UIInstance, string, UIPropertyKind?>? kindOf = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        var xml = Editable();
        ArgumentOutOfRangeException.ThrowIfNegative(element);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(element, xml.Children.Count);
        var renamed = xml.Children[element];
        var kind = renamed.Name is "VStack" or "HStack" ? "Stack" : renamed.Name;
        var text = Text;
        var (sets, values) = renamed["name"] is { } was ? (SetsNaming(was, renamed), ValuesNaming(was, renamed, kindOf)) : ([], []);
        for (var index = 0; index < xml.Children.Count; index++)
        {
            KeyValuePair<string, string?>[] naming =
            [
                .. UIScriptSchema.For(xml.Children[index].Name)
                    .Where(info => info.RefersTo == kind && renamed["name"] is { } old && xml.Children[index][info.Name] == old)
                    .Select(info => new KeyValuePair<string, string?>(info.Name, name)),
            ];
            (text, xml) = Rewrite(text, xml, index, naming);
        }

        foreach (var index in values)
            (text, xml) = Rewrite(text, xml, index, [new("value", name)]);
        foreach (var index in sets)
            (text, xml) = Rewrite(text, xml, index, [new("sets", name + xml.Children[index]["sets"]![renamed["name"]!.Length..])]);

        return Finish(Rewrite(text, xml, element, [new("name", name)]).Text);
    }

    /// <summary>
    /// The values that name the image or style being renamed, by their index. Only the scene says whether one is a name or
    /// words that happen to match, so it's refused when <paramref name="kindOf"/> can't say.
    /// </summary>
    private List<int> ValuesNaming(string was, FlatXmlElement renamed, Func<UIInstance, string, UIPropertyKind?>? kindOf)
    {
        List<int> naming = [];
        if (renamed.Name is not ("Image" or "Style"))
            return naming;
        var kind = renamed.Name == "Image" ? UIPropertyKind.Image : UIPropertyKind.Style;
        var children = Xml!.Children;
        for (var index = 0; index < children.Count; index++)
        {
            if (children[index] is not { Name: "Set" } set || set["value"] != was || UIScript.InstanceProperties.Contains(set["property"]!))
                continue;
            var placed = Script!.Instances.First(each => each.Name == children[set.Parent]["name"]);
            var takes = kindOf?.Invoke(placed, set["property"]!) ?? throw new UIScriptException(
                $"This <Set> gives \"{set["property"]}\" the value \"{was}\", which may be the {renamed.Name.ToLowerInvariant()}'s name or only words. Rename both in the text.",
                set.Line);
            if (takes == kind)
                naming.Add(index);
        }

        return naming;
    }

    /// <summary>The properties that change what's being renamed, by their index.</summary>
    private int[] SetsNaming(string was, FlatXmlElement renamed)
    {
        // Resources and properties have names of their own, apart from what's in the scene.
        if (renamed.Name is "Image" or "Style" or "String" or "Property")
            return [];
        var children = Xml!.Children;
        return [.. Enumerable.Range(0, children.Count)
            .Where(index => children[index] is { Name: "Property" } property && Script!.OwnerOf(property["sets"]!) == was)];
    }

    /// <summary>
    /// Adds an element, written as <c>&lt;Name a="1"/&gt;</c>, inside <paramref name="parent"/> so that its index
    /// becomes <paramref name="index"/>: right after the element before it, on a line of its own with the same
    /// indentation as its neighbours, or on their line when they share one. A comment above the element now after it
    /// stays with that element.
    /// </summary>
    /// <param name="index">
    /// Where the element goes: before one of <paramref name="parent"/>'s elements, by its index, or at
    /// <see cref="FlatXmlDocument.End"/> of the parent, after them all. Directly inside the root, that's from 0 to
    /// the count of elements in a document that doesn't nest.
    /// </param>
    /// <param name="parent">The element it goes inside, or <see cref="Root"/>.</param>
    /// <returns>The edited document; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such parent, or <paramref name="index"/> isn't a place inside it.</exception>
    /// <exception cref="ArgumentException">A name isn't one, or an attribute is given twice.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result, such as a second window.</exception>
    public UIDocument InsertElement(int index, string name, IReadOnlyList<KeyValuePair<string, string>> attributes, int parent = Root) =>
        InsertElements([new UINewElement(index, name, attributes, parent)]);

    /// <summary>
    /// Adds several elements as one change, such as a stack and what's in it, for ones Hudini wouldn't read without the
    /// others. Each is added as <see cref="InsertElement"/> does, in order, and its indices count those before it.
    /// </summary>
    /// <returns>The edited document; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such parent, or an index isn't a place inside it.</exception>
    /// <exception cref="ArgumentException">A name isn't one, or an attribute is given twice.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result.</exception>
    public UIDocument InsertElements(IReadOnlyList<UINewElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        var (text, xml) = (Text, Editable());
        foreach (var added in elements)
        {
            // The text between two of them is only read as XML.
            if (!ReferenceEquals(text, Text))
                xml = FlatXml.Parse(text, allowNesting: true);
            text = FlatXmlEditor.InsertElement(text, xml, added.Index, added.Name, added.Attributes, added.Parent);
        }

        return Finish(text);
    }

    /// <summary>
    /// Removes the element at <paramref name="index"/>, everything inside it, and the comments that describe it (those
    /// right above it, with no blank line between); one on a line of its own takes the line.
    /// </summary>
    /// <returns>The edited document; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such element.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result, such as one without its window.</exception>
    public UIDocument RemoveElement(int index) => Finish(FlatXmlEditor.RemoveElement(Text, Editable(), index));

    /// <summary>
    /// Moves the element at <paramref name="from"/> into the place of <paramref name="to"/>, inside the same
    /// parent, written exactly as it was, with everything inside it and the comments that describe it (those right
    /// above it, with no blank line between). Later controls are drawn over earlier ones, so this changes what's in
    /// front.
    /// </summary>
    /// <returns>The edited document; this one is unchanged, and it's returned as is when the element doesn't move.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such element, or the two aren't inside the same parent.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result.</exception>
    public UIDocument MoveElement(int from, int to) => Finish(FlatXmlEditor.MoveElement(Text, Editable(), from, to));

    /// <summary>
    /// Moves the element at <paramref name="element"/>, with everything inside it, into <paramref name="parent"/>,
    /// after everything already there, such as an item into a menu or a control into a stack or a tab. Its lines are
    /// indented as the parent's children are. What it said about its place that the parent now decides goes, as does a
    /// <c>menu</c> or <c>pane</c> that named one from outside.
    /// </summary>
    /// <param name="place">What to write about its place where it's going, once the rest is gone.</param>
    /// <returns>The edited document, and the element's index in it; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such element or parent, or the parent is inside the element.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result, such as a pane inside a pane.</exception>
    public (UIDocument Document, int Element) MoveInto(int element, int parent, IReadOnlyList<KeyValuePair<string, string?>>? place = null)
    {
        var xml = Editable();
        var text = Text;

        // The text between the steps is only read as XML, since it can lack something UIScript needs.
        if (element >= 0 && element < xml.Children.Count && parent >= 0 && parent < xml.Children.Count)
        {
            List<KeyValuePair<string, string?>> changes = [new(xml.Children[parent].Name == "Menu" ? "menu" : "pane", null)];
            changes.AddRange(UIScriptSchema.DecidedBy(UIScriptSchema.PlacementInside(xml, parent)).Select(name => new KeyValuePair<string, string?>(name, null)));
            (text, xml) = Rewrite(text, xml, element, [.. changes, .. place ?? []]);
        }

        var (moved, index) = FlatXmlEditor.MoveInto(text, xml, element, parent);
        return (Finish(moved), index);
    }

    /// <summary>
    /// Moves the element at <paramref name="element"/>, with everything inside it, out of its parent to just after
    /// it, such as a control out of a pane.
    /// </summary>
    /// <param name="place">What to write about its place, for something its parent placed until now.</param>
    /// <returns>The edited document, and the element's index in it; this one is unchanged.</returns>
    /// <exception cref="InvalidOperationException">The document can only be edited as text; see <see cref="Problem"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">There's no such element, or it's directly inside the root.</exception>
    /// <exception cref="UIScriptException">Hudini would refuse the result, such as a menu item outside any menu.</exception>
    public (UIDocument Document, int Element) MoveOut(int element, IReadOnlyList<KeyValuePair<string, string?>>? place = null)
    {
        var (placed, xml) = place is null ? (Text, Editable()) : Rewrite(Text, Editable(), element, place);
        var (text, moved) = FlatXmlEditor.MoveOut(placed, xml, element);
        return (Finish(text), moved);
    }

    // Changes an element's attributes one after another, reading the text between them only as XML.
    private static (string Text, FlatXmlDocument Xml) Rewrite(
        string text, FlatXmlDocument xml, int element, IReadOnlyList<KeyValuePair<string, string?>> changes)
    {
        foreach (var (name, value) in changes)
        {
            var edited = value is null
                ? FlatXmlEditor.RemoveAttribute(text, xml, element, name)
                : FlatXmlEditor.SetAttribute(text, xml, element, name, value);
            if (ReferenceEquals(edited, text))
                continue;
            text = edited;
            xml = FlatXml.Parse(text, allowNesting: true);
        }

        return (text, xml);
    }

    public override string ToString() => Text;

    private FlatXmlDocument Editable()
    {
        if (!IsEditable || Xml is null)
            throw new InvalidOperationException($"This document can only be edited as text: {Problem?.Message}");
        return Xml;
    }

    /// <summary>
    /// Reads edited text as Hudini would, refusing what it refuses; text the edit left as it was gives this
    /// document back.
    /// </summary>
    private UIDocument Finish(string text)
    {
        if (ReferenceEquals(text, Text))
            return this;

        var edited = Read(text, Appearance);
        return edited.Problem is { } problem ? throw problem : edited;
    }
}
