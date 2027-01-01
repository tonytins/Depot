using System.Text;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Depot.Interface;
using Depot.Interface.Xml;
using Depot.Parts;

namespace Depot.Designer;

/// <summary>A property in the inspector.</summary>
/// <param name="Info">What its field is for, by the property's name or the part it changes.</param>
/// <param name="Value">What's written, or <see langword="null"/>.</param>
/// <param name="Placeholder">What it is while nothing's written, for a text field.</param>
/// <param name="Names">What it can name, for a <see cref="UIAttributeKind.Reference"/>.</param>
public sealed record PropertyRow(UIAttributeInfo Info, string? Value, string? Placeholder = null, IReadOnlyList<string>? Names = null);

/// <summary>
/// The inspector: every attribute Hudini reads on the selected element, grouped as <see cref="UIScriptSchema"/> groups
/// them, and any it has that Hudini doesn't read, under Other, so nothing in the file is hidden. What a stack or a grid
/// places says so, with buttons that move it. A change is committed when the field is left or Enter is pressed; an
/// empty field removes the attribute.
/// </summary>
public sealed class InspectorPanel : StackPanel
{
    private readonly Dictionary<string, Field> fields = new(StringComparer.Ordinal);
    private string? shownElement;
    private string[] shownNames = [];
    private bool updating;

    private readonly PartPicture picture = new() { Width = 32, Height = 32, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock title = new() { Classes = { "title" }, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock kind = new() { Classes = { "secondary" }, Margin = new(8, 2, 0, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly DockPanel header;
    private readonly TextBlock place = new() { Classes = { "secondary", "caption" }, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel placeRows;
    private readonly StackPanel scriptRows = new() { Spacing = 4, IsVisible = false };
    private readonly PropertyRows given;
    private readonly PropertyRows offered;
    private readonly Dictionary<string, Button> scriptButtons = new(StringComparer.Ordinal);

    public InspectorPanel()
    {
        OpenSceneButton = new Button { Classes = { "raised" }, Content = Words.Get(TextKeys.InspectorOpenScene), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        OpenSceneButton.Click += (_, _) => OpenScene?.Invoke();
        given = new PropertyRows((name, value) => updating ? null : CommitValue?.Invoke(name, value), [OpenSceneButton, PropertiesHeading()]);
        offered = new PropertyRows((part, name) => updating ? null : CommitOffered?.Invoke(part, name),
            [PropertiesHeading(), new TextBlock { Text = Words.Get(TextKeys.InspectorOfferedNote), Classes = { "secondary", "caption" }, TextWrapping = TextWrapping.Wrap }]);
        Spacing = 4;
        // Its name gives way when there isn't room for both, since the kind is what says which fields there are.
        DockPanel.SetDock(picture, Dock.Left);
        picture.Margin = new(0, 0, 10, 0);
        Grid said = new() { ColumnDefinitions = new("Auto,*") };
        said.ColumnDefinitions[0].MaxWidth = 150;
        Grid.SetColumn(kind, 1);
        said.Children.AddRange([title, kind]);
        header = new DockPanel { Margin = new(0, 0, 0, 6), Children = { picture, said } };

        EarlierButton.Click += (_, _) => MoveBy(-1, EarlierButton, LaterButton);
        LaterButton.Click += (_, _) => MoveBy(1, LaterButton, EarlierButton);
        Grid buttons = new() { ColumnDefinitions = new("*,6,*") };
        Grid.SetColumn(LaterButton, 2);
        buttons.Children.AddRange([EarlierButton, LaterButton]);
        placeRows = new StackPanel { Spacing = 6, Children = { place, buttons } };
    }

    /// <summary>Opens the placed scene that's selected.</summary>
    public Button OpenSceneButton { get; }

    /// <summary>Opens the placed scene that's selected.</summary>
    public Action? OpenScene { get; set; }

    /// <summary>Gives a placed scene's property a value, or none for <see langword="null"/>, as <see cref="Commit"/> does an attribute.</summary>
    public Func<string, string?, string?>? CommitValue { get; set; }

    /// <summary>Names the property that changes a part of something in a scene, or takes it away for <see langword="null"/>.</summary>
    public Func<string, string?, string?>? CommitOffered { get; set; }

    /// <summary>The properties of the placed scene that's selected, by name.</summary>
    public IReadOnlyDictionary<string, Field> Values => given.Fields;

    /// <summary>The names of the properties that change each part of what's selected in a scene, by part.</summary>
    public IReadOnlyDictionary<string, Field> Offered => offered.Fields;

    /// <summary>Moves the element a place earlier in the stack or grid it's in.</summary>
    public Button EarlierButton { get; } = MoveButton();

    /// <summary>Moves the element a place later in the stack or grid it's in.</summary>
    public Button LaterButton { get; } = MoveButton();

    /// <summary>Moves the element a place earlier, for -1, or later, for 1.</summary>
    public Action<int>? MovePlace { get; set; }

    /// <summary>Goes to where the script answers the element in a function, or adds a place for it to.</summary>
    public Action<string>? GoToScript { get; set; }

    /// <summary>The buttons that go to the script, by the function each goes to.</summary>
    public IReadOnlyDictionary<string, Button> ScriptButtons => scriptButtons;

    /// <summary>
    /// Shows the functions that hear the element, each with the line that answers it, or a way to add one. None of them
    /// hides the section.
    /// </summary>
    public void ShowScript(IReadOnlyList<(string Function, int? Line)> places)
    {
        ArgumentNullException.ThrowIfNull(places);
        scriptRows.IsVisible = places.Count > 0;
        // The buttons stay the same ones while they can, so one keeps the keyboard.
        if (!scriptButtons.Keys.SequenceEqual(places.Select(place => place.Function)))
        {
            scriptButtons.Clear();
            scriptRows.Children.Clear();
            scriptRows.Children.Add(Heading(Words.Get(TextKeys.InspectorScript)));
            foreach (var (function, _) in places)
                scriptRows.Children.Add(ScriptRow(function));
        }

        foreach (var (function, line) in places)
        {
            var (button, label) = (scriptButtons[function], Words.Get(LabelKey(function)));
            button.Content = line is { } number ? Words.Get(TextKeys.InspectorScriptLine, number) : Words.Get(TextKeys.InspectorAddToScript);
            AutomationProperties.SetName(button, $"{label}, {button.Content}");
        }
    }

    /// <summary>Shows what a placed scene is given, or hides the section when it isn't one.</summary>
    /// <param name="canOpen">Whether its scene can be opened.</param>
    public void ShowValues(IReadOnlyList<PropertyRow>? rows, bool canOpen = false)
    {
        OpenSceneButton.IsEnabled = canOpen;
        Show(given, rows);
    }

    /// <summary>Shows what something in a scene lets be changed where the scene is placed, or hides the section when there's nothing that can be.</summary>
    public void ShowOffered(IReadOnlyList<PropertyRow>? rows) => Show(offered, rows);

    private void Show(PropertyRows section, IReadOnlyList<PropertyRow>? rows)
    {
        updating = true;
        section.Show(rows);
        updating = false;
    }

    private Grid ScriptRow(string function)
    {
        TextBlock label = new() { Text = Words.Get(LabelKey(function)), Classes = { "caption" }, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(label, function);
        Button go = new() { Classes = { "raised", "small" } };
        go.Click += (_, _) => GoToScript?.Invoke(function);
        scriptButtons[function] = go;
        Grid.SetColumn(go, 1);
        return new Grid { ColumnDefinitions = new("*,Auto"), Children = { label, go } };
    }

    private static string LabelKey(string function) => function switch
    {
        "on_press" => TextKeys.InspectorOnPress,
        "on_change" => TextKeys.InspectorOnChange,
        "on_submit" => TextKeys.InspectorOnSubmit,
        _ => throw new ArgumentOutOfRangeException(nameof(function), function, "Nothing in a document is heard by it."),
    };

    private static Button MoveButton() => new() { Classes = { "raised" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };

    // At the end of the stack the button used turns off, so the other takes the keyboard rather than nothing.
    private void MoveBy(int by, Button used, Button other)
    {
        MovePlace?.Invoke(by);
        (used.IsEnabled ? used : other).Focus();
    }

    /// <summary>
    /// Commits an attribute's new value, or removes it for <see langword="null"/>, and gives the reason when it's
    /// refused, or <see langword="null"/> when it's taken.
    /// </summary>
    public Func<string, string?, string?>? Commit { get; set; }

    /// <summary>The attributes shown, by name, each with its editor and the reason its last change was refused.</summary>
    public IReadOnlyDictionary<string, Field> Fields => fields;

    /// <summary>
    /// Shows an element's attributes, or nothing. Showing the same kind of element again only updates the values, so
    /// the field being typed in keeps its place. What's around an element decides which attributes it has: one in a
    /// stack shows no position, for one.
    /// </summary>
    /// <param name="appearance">The appearance whose styles and images the document can name, besides its own.</param>
    public void Show(FlatXmlDocument? document, int? selected, HudiniAppearance? appearance = null)
    {
        if (document is null || selected is not { } index)
        {
            Children.Clear();
            fields.Clear();
            (shownElement, shownNames) = (null, []);
            return;
        }

        var element = document.Children[index];
        var listed = UIScriptSchema.For(document, index);
        string[] others = [.. element.Attributes.Select(pair => pair.Key).Where(name => !listed.Any(info => info.Name == name))];
        var isPlaced = UIScriptSchema.PlacementOf(document, index) is UIPlacement.InStack or UIPlacement.InGrid;
        string[] names = [isPlaced ? "placed" : "", .. listed.Select(info => info.Name), .. others];
        if (element.Name != shownElement || !names.SequenceEqual(shownNames))
        {
            Build(element.Name, listed, others, isPlaced);
            shownNames = names;
        }

        picture.Kind = OutlineRow.KindOf(document, index);
        title.Text = element["name"] ?? element.Name;
        ToolTip.SetTip(title, title.Text);
        kind.Text = element["name"] is null ? null : element.Name;
        if (isPlaced)
            ShowPlace(document, index);

        updating = true;
        foreach (var (name, field) in fields)
        {
            if (field.Info.Kind == UIAttributeKind.Reference)
                field.Offer(NamesFor(document, field.Info.RefersTo, appearance));
            field.Show(element[name]);
        }

        updating = false;
    }

    private void ShowPlace(FlatXmlDocument document, int index)
    {
        var parent = document.Children[index].Parent;
        var holder = document.Children[parent];
        var siblings = document.ChildrenOf(parent);
        var at = Array.IndexOf(siblings, index);
        place.Text = Words.Get(TextKeys.InspectorPlace, at + 1, siblings.Length, holder["name"] ?? holder.Name);
        (EarlierButton.Content, LaterButton.Content) = holder.Name switch
        {
            "VStack" => (Words.Get(TextKeys.InspectorMoveUp), Words.Get(TextKeys.InspectorMoveDown)),
            "HStack" => (Words.Get(TextKeys.InspectorMoveLeft), Words.Get(TextKeys.InspectorMoveRight)),
            _ => (Words.Get(TextKeys.InspectorMoveEarlier), Words.Get(TextKeys.InspectorMoveLater)),
        };
        (EarlierButton.IsEnabled, LaterButton.IsEnabled) = (at > 0, at < siblings.Length - 1);

        // An empty size isn't nothing in a stack, so its field says what it comes to.
        if (FieldBox("width") is { } width)
            width.PlaceholderText = Words.Get(holder.Name == "VStack" ? TextKeys.InspectorWidthInColumn : TextKeys.InspectorWidthInRow);
        if (document.Children[index].Name is "Text" or "FormattedText" && FieldBox("height") is { } height)
            height.PlaceholderText = Words.Get(TextKeys.InspectorHeightOfWords);
    }

    private TextBox? FieldBox(string name) => fields.TryGetValue(name, out var field) ? field.Editor as TextBox : null;

    // What a reference can name: what the document has of that kind, then what the appearance adds, then Hudini's own styles.
    internal static List<string> NamesFor(FlatXmlDocument document, string? kind, HudiniAppearance? appearance) =>
    [
        .. document.Children
            .Where(child => kind == "Stack" ? FrameEdit.IsStack(child.Name) : child.Name == kind)
            .Select(child => child["name"]).OfType<string>()
            .Union((kind switch { "Style" => appearance?.StyleNames, "Image" => appearance?.ImageNames, _ => null }) ?? Enumerable.Empty<string>())
            .Union(kind == "Style" ? UIScript.ReadyMadeStyles : []),
    ];

    private void Build(string element, IReadOnlyList<UIAttributeInfo> listed, string[] others, bool isPlaced)
    {
        Children.Clear();
        fields.Clear();
        shownElement = element;

        Children.Add(header);
        foreach (var group in Enum.GetValues<UIAttributeGroup>())
        {
            var members = listed.Where(info => info.Group == group && !IsOffset(info)).ToList();
            // Its name is the first field, under its picture and its name, so it needs no heading.
            if (members.Count > 0 && group != UIAttributeGroup.Identity)
                AddHeading(GroupTitle(group));
            foreach (var info in members)
                AddField(info);
            if (group == UIAttributeGroup.Identity)
                Children.AddRange([given, offered, scriptRows]);
            if (group == UIAttributeGroup.Identity && isPlaced)
            {
                AddHeading(Words.Get(TextKeys.GroupPlace));
                Children.Add(placeRows);
            }
        }

        // Few things use them, so they're out of the way of what everything does.
        var offsets = listed.Where(IsOffset).ToList();
        if (offsets.Count > 0)
            AddHeading(Words.Get(TextKeys.GroupOffsets));
        foreach (var info in offsets)
            AddField(info);

        if (others.Length > 0)
        {
            AddHeading(Words.Get(TextKeys.GroupOther));
            Children.Add(new TextBlock
            {
                Text = Words.Get(TextKeys.InspectorOtherNote),
                Classes = { "secondary", "caption" },
                TextWrapping = TextWrapping.Wrap,
            });
            foreach (var name in others)
                AddField(new UIAttributeInfo(name, UIAttributeGroup.Behaviour, UIAttributeKind.Text));
        }
    }

    // How far something keeps from an edge or the centre, which takes its position's place.
    private static bool IsOffset(UIAttributeInfo info) =>
        info.Name.StartsWith("edgeOffset", StringComparison.Ordinal) || info.Name.StartsWith("centerOffset", StringComparison.Ordinal);

    /// <summary>
    /// An attribute's name as a label: <c>Edge offset left</c> for <c>edgeOffsetLeft</c>. It's still the format's own
    /// name for it, which its tooltip has as it's written.
    /// </summary>
    public static string LabelFor(string attribute)
    {
        ArgumentException.ThrowIfNullOrEmpty(attribute);
        StringBuilder label = new();
        for (var at = 0; at < attribute.Length; at++)
        {
            var letter = attribute[at];
            var startsWord = at > 0 && char.IsUpper(letter) && !char.IsUpper(attribute[at - 1]);
            if (startsWord)
                label.Append(' ');
            // Letters that stand for words, as in legacyID, stay as they are.
            var isInitials = char.IsUpper(letter) && at + 1 < attribute.Length && char.IsUpper(attribute[at + 1]) || at > 0 && char.IsUpper(attribute[at - 1]);
            label.Append(at == 0 ? char.ToUpperInvariant(letter) : isInitials ? letter : char.ToLowerInvariant(letter));
        }

        return label.ToString();
    }

    /// <summary>A group's heading, as the inspector shows it.</summary>
    public static string GroupTitle(UIAttributeGroup group) => Words.Get(group switch
    {
        UIAttributeGroup.Identity => TextKeys.GroupIdentity,
        UIAttributeGroup.Frame => TextKeys.GroupFrame,
        UIAttributeGroup.Text => TextKeys.GroupText,
        UIAttributeGroup.Appearance => TextKeys.GroupAppearance,
        UIAttributeGroup.Behaviour => TextKeys.GroupBehaviour,
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, "There's no such group."),
    });

    private void AddHeading(string text) => Children.Add(Heading(text));

    private static TextBlock Heading(string text) => new() { Text = text, Classes = { "heading" }, Margin = new(0, 10, 0, 2) };

    private void AddField(UIAttributeInfo info)
    {
        Field field = new(info, value => updating ? null : Commit?.Invoke(info.Name, value));
        fields[info.Name] = field;
        Children.Add(field.Row);
    }

    private static TextBlock PropertiesHeading() => Heading(Words.Get(TextKeys.InspectorProperties));

    /// <summary>A section of properties, shown in the same fields as attributes.</summary>
    private sealed class PropertyRows : StackPanel
    {
        private readonly Func<string, string?, string?> commit;
        private readonly Control[] top;
        private UIAttributeInfo[] shown = [];

        public PropertyRows(Func<string, string?, string?> commit, Control[] top)
        {
            (this.commit, this.top) = (commit, top);
            Spacing = 4;
            IsVisible = false;
        }

        public Dictionary<string, Field> Fields { get; } = new(StringComparer.Ordinal);

        public void Show(IReadOnlyList<PropertyRow>? rows)
        {
            IsVisible = rows is not null;
            rows ??= [];
            // The fields stay the same ones while they can, so one being typed in keeps its place.
            if (!shown.SequenceEqual(rows.Select(row => row.Info)))
            {
                shown = [.. rows.Select(row => row.Info)];
                Fields.Clear();
                Children.Clear();
                Children.AddRange(top);
                foreach (var info in shown)
                {
                    Field field = new(info, value => commit(info.Name, value));
                    Fields[info.Name] = field;
                    Children.Add(field.Row);
                }
            }

            foreach (var row in rows)
            {
                var field = Fields[row.Info.Name];
                // One it can't find is still what's written, and is shown rather than passed off as the scene's own.
                if (row.Names is { } names)
                    field.Offer(row.Value is { } written && !names.Contains(written) ? [.. names, written] : names);
                if (field.Editor is TextBox box)
                    box.PlaceholderText = row.Placeholder;
                field.Show(row.Value);
            }
        }
    }

    /// <summary>One attribute's row: its label, its editor, and why its last change was refused.</summary>
    public sealed class Field
    {
        private readonly Func<string?, string?> commit;
        private readonly TextBlock problem = new() { Classes = { "problem", "caption" }, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        private string? value;

        internal Field(UIAttributeInfo info, Func<string?, string?> commit)
        {
            Info = info;
            this.commit = commit;
            var label = new TextBlock
            {
                Text = info.IsRequired ? $"{LabelFor(info.Name)} *" : LabelFor(info.Name),
                Classes = { "caption" },
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            ToolTip.SetTip(label, info.IsRequired ? Words.Get(TextKeys.InspectorRequired, info.Name) : info.Name);

            Editor = info.Kind switch
            {
                UIAttributeKind.Boolean => MakeCheckBox(),
                UIAttributeKind.Choice => MakeChoices(info.Choices ?? []),
                // Naming what the document doesn't have is refused, so what it has is all there is to choose.
                UIAttributeKind.Reference => MakeChoices([]),
                _ => MakeTextBox(),
            };

            AutomationProperties.SetName(Editor, LabelFor(info.Name));
            Grid row = new() { ColumnDefinitions = new("110,*"), RowDefinitions = new("Auto,Auto") };
            row.Children.Add(label);
            Grid.SetColumn(Editor, 1);
            row.Children.Add(Editor);
            Grid.SetRow(problem, 1);
            Grid.SetColumn(problem, 1);
            row.Children.Add(problem);
            Row = row;
        }

        /// <summary>What the attribute is.</summary>
        public UIAttributeInfo Info { get; }

        /// <summary>The control that edits it: a text box, a check box for true or false, or a list of its choices or of what it can name.</summary>
        public Control Editor { get; }

        /// <summary>Why the last change was refused, or <see langword="null"/>.</summary>
        public string? Problem => problem.IsVisible ? problem.Text : null;

        internal Control Row { get; }

        internal void Offer(IReadOnlyList<string> names)
        {
            // Setting the same names again would close the list if it's open.
            if (Editor is ComboBox choices && !((IEnumerable<string>)choices.ItemsSource!).Skip(1).SequenceEqual(names))
                choices.ItemsSource = WithDefault(names);
        }

        private static List<string> WithDefault(IReadOnlyList<string> choices) => [Words.Get(TextKeys.InspectorDefault), .. choices];

        internal void Show(string? written)
        {
            value = written;
            switch (Editor)
            {
                case TextBox box when !box.IsFocused || Problem is null:
                    box.Text = written ?? "";
                    break;
                case CheckBox check:
                    check.IsChecked = written == "true";
                    break;
                case ComboBox choices:
                    choices.SelectedIndex = written is null ? 0 : Math.Max(0, ((IList<string>)choices.ItemsSource!).IndexOf(written));
                    break;
            }
        }

        private void Send(string? changed) => ShowProblem(commit(changed));

        private void ShowProblem(string? reason)
        {
            problem.Text = reason;
            problem.IsVisible = reason is not null;
        }

        private TextBox MakeTextBox()
        {
            // Short fields, styled by App.axaml's field class.
            TextBox box = new() { Classes = { "field" }, VerticalContentAlignment = VerticalAlignment.Center };
            box.LostFocus += (_, _) => CommitText(box);
            box.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    CommitText(box);
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    box.Text = value ?? "";
                    ShowProblem(null);
                    e.Handled = true;
                }
            };
            return box;
        }

        private void CommitText(TextBox box)
        {
            var typed = box.Text ?? "";
            if (typed == (value ?? ""))
                return;
            Send(typed.Length == 0 ? null : typed);
        }

        private CheckBox MakeCheckBox()
        {
            // Every flag defaults to false, so unchecking removes it rather than writing false.
            CheckBox check = new();
            check.IsCheckedChanged += (_, _) => Send(check.IsChecked == true ? "true" : null);
            return check;
        }

        private ComboBox MakeChoices(IReadOnlyList<string> choices)
        {
            ComboBox box = new()
            {
                ItemsSource = WithDefault(choices),
                Classes = { "field" },
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            box.SelectionChanged += (_, _) =>
            {
                var chosen = box.SelectedIndex <= 0 ? null : (string)box.SelectedItem!;
                if (chosen != value && box.SelectedIndex >= 0)
                    Send(chosen);
            };
            return box;
        }
    }
}
