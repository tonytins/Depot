using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Depot.Parts;

/// <summary>
/// The small picture of a kind of element, the same wherever it's shown: the Add tray, the outline, the inspector, and
/// the welcome window. Its name is always beside it, so it's never the only thing saying what something is.
/// </summary>
/// <remarks>
/// Every picture is drawn on a 16 by 16 square, in <see cref="Shapes"/>. The outline is a role, <c>partOutline</c>,
/// since it has to show on light and on dark; the fills are exactly the colours they are, being pictures.
/// </remarks>
public sealed class PartPicture : Control
{
    /// <summary>The side of the square every picture is drawn on.</summary>
    public const double DrawnSize = 16;

    /// <summary>The kind an empty stack is shown as, since all it does is take up room.</summary>
    public const string Space = "Space";

    /// <summary>A game.</summary>
    public const string Game = "Game";

    /// <summary>A script.</summary>
    public const string Script = "Script";

    /// <summary>A font.</summary>
    public const string Font = "Font";

    /// <summary>An appearance.</summary>
    public const string Appearance = "Appearance";

    /// <summary>A data file.</summary>
    public const string Data = "Data";

    public static readonly StyledProperty<string?> KindProperty = AvaloniaProperty.Register<PartPicture, string?>(nameof(Kind));

    public static readonly StyledProperty<IBrush?> OutlineProperty = AvaloniaProperty.Register<PartPicture, IBrush?>(nameof(Outline));

    static PartPicture() => AffectsRender<PartPicture>(KindProperty, OutlineProperty);

    public PartPicture()
    {
        Width = Height = DrawnSize;
        IsHitTestVisible = false;
    }

    /// <summary>The element's name, such as <c>Button</c>, or <see cref="Space"/>.</summary>
    public string? Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>What the shapes are outlined with, from App.axaml.</summary>
    public IBrush? Outline
    {
        get => GetValue(OutlineProperty);
        set => SetValue(OutlineProperty, value);
    }

    /// <summary>The kinds that have a picture. Any other shows a plain one.</summary>
    public static IReadOnlyCollection<string> Kinds => Shapes.Keys;

    public override void Render(DrawingContext context)
    {
        if (Kind is not { } kind)
            return;
        var scale = Math.Min(Bounds.Width, Bounds.Height) / DrawnSize;
        using var scaled = context.PushTransform(Matrix.CreateScale(scale, scale));
        foreach (var shape in Shapes.GetValueOrDefault(kind, Plain))
            shape.Draw(context, Outline);
    }

    // The fills. Shapes are told apart by their form, so the colours are only for character.
    private static readonly IBrush Paper = Fill(0xFFF8E6), Red = Fill(0xE8604F), Green = Fill(0x4DB56A), DeepGreen = Fill(0x2F8649),
        Violet = Fill(0xA67BDB), Teal = Fill(0x35ADA6), Pink = Fill(0xEE8FB0), Sky = Fill(0xBDE6F2), White = Fill(0xFFFFFF);

    private static readonly IBrush Ink = Fill(0x221E33), RedInk = Fill(0xC63F30);

    private static readonly Shape[] Plain = [Box(2, 1, 12, 14, Paper), Line("M5,5 H11 M5,8 H11 M5,11 H9")];

    private static readonly Dictionary<string, Shape[]> Shapes = new(StringComparer.Ordinal)
    {
        ["Text"] = [Box(1, 1, 14, 14, Paper, 2), Line("M4.5,12 L8,3.8 L11.5,12 M5.7,9.3 H10.3", 1.8, RedInk)],
        ["FormattedText"] = [Box(1, 1, 14, 14, Paper, 2), Line("M4,5 H7", 2, RedInk), Line("M9.5,5 H12 M4,8 H12 M4,11 H9")],
        ["Button"] = [Box(1, 4, 14, 9, DeepGreen, 3), Box(1, 3, 14, 8, Green, 3), Line("M4.5,7 H11.5", 1.8, White)],
        ["TextField"] = [Box(1, 4, 14, 8, Paper), Line("M4,6 V10")],
        ["TextArea"] = [Box(1, 1, 14, 14, Paper), Line("M4,4.5 H12 M4,7.5 H12 M4,10.5 H8")],
        ["Checkbox"] = [Box(2, 2, 12, 12, Paper, 2), Line("M4.8,8.2 L7.2,10.8 L11.5,5", 2.2, RedInk)],
        ["Popup"] = [Box(1, 4, 14, 8, Violet, 2), Solid("M8.5,6.7 H13.1 L10.8,9.8 Z", White, 0.8)],
        ["Slider"] = [Box(1, 6.5, 14, 3, Teal), Box(6, 3, 4, 10, Paper)],
        ["ProgressBar"] = [Box(1, 5, 14, 6, Paper), Box(1, 5, 8, 6, Teal)],
        ["List"] = [Box(1, 1, 14, 14, Paper), Box(1, 5.5, 14, 4.5, Violet, 0), Line("M4,3.3 H11 M4,12.5 H11")],
        ["Region"] = [new Shape(Rounded(1.5, 2.5, 13, 11, 1), null, 1.3, null, IsDashed: true), Box(5, 6, 6, 4, Teal)],
        ["Grid"] = [Box(1, 1, 6.5, 6.5, Red), Box(8.5, 1, 6.5, 6.5, Green), Box(1, 8.5, 6.5, 6.5, Violet), Box(8.5, 8.5, 6.5, 6.5, Teal)],
        ["Visual"] = Picture,
        ["Image"] = Picture,
        ["HStack"] = [Box(1, 3, 4, 10, Pink), Box(6, 3, 4, 10, Pink), Box(11, 3, 4, 10, Pink)],
        ["VStack"] = [Box(3, 1, 10, 4, Pink), Box(3, 6, 10, 4, Pink), Box(3, 11, 10, 4, Pink)],
        ["Box"] = [Box(1, 1, 14, 14, Pink, 2), Box(4, 4, 8, 8, Paper)],
        ["Scroll"] = [Box(1, 1, 14, 14, Paper), Box(10.5, 1, 4.5, 14, Teal), Line("M12.7,4 V8 M4,5 H7.5 M4,8 H7.5")],
        ["Form"] = [Box(2, 1, 12, 14, Paper), Line("M5,4.5 H11 M5,7.5 H11"), Box(7, 10, 5, 3, Green)],
        [Space] = [new Shape(Rounded(1.5, 4, 13, 8, 1), null, 1.3, null, IsDashed: true)],
        [Game] = [Box(1, 4, 14, 9, Red, 4), Line("M4.2,8.5 H7.2 M5.7,7 V10"), new Shape(new EllipseGeometry(new Rect(9.6, 7.1, 2.8, 2.8)), Paper, 1, null)],
        [Script] = [Box(2, 1, 12, 14, Paper), Line("M5,4.5 H9 M6.5,7.5 H11 M6.5,10.5 H9"), Box(9.5, 10, 5.5, 5, Violet)],
        [Data] = [Box(2, 1, 12, 14, Paper), Box(4, 3.5, 3, 3, Teal), Line("M8.5,5 H12 M8.5,11 H12"), Box(4, 9.5, 3, 3, Green)],
        [Font] = [Box(1, 1, 14, 14, Paper, 2), Line("M4,12 L7,4 L10,12 M5,9.5 H9", 1.7, Teal)],
        [Appearance] = [Box(1, 1, 14, 14, Paper, 2), Box(3.5, 3.5, 4, 4, Teal), Box(8.5, 3.5, 4, 4, Pink), Box(3.5, 8.5, 4, 4, Violet), Box(8.5, 8.5, 4, 4, Green)],
        ["Window"] = [Box(1, 2, 14, 12, Paper), Box(1, 2, 14, 4, Red)],
        ["Panel"] = [Box(1, 2, 14, 12, Sky), Box(1, 10, 14, 4, Red)],
        ["Drawer"] = [Box(1, 2, 14, 12, Sky), Box(1, 2, 6, 12, Teal)],
        ["Shell"] =
        [
            Box(1, 2, 14, 12, Sky),
            new Shape(Geometry.Parse("M1.7,13.3 V10.3 H4.7 V8.5 H7.7 V11 H10.7 V7 H13.2 V10.5 H14.4 V13.3 Z"), Violet, 0, null),
            Line("M4,4.5 H8 M4,6.7 H7"),
        ],
        // A piece of an interface, with the notch and the tab that fit it to others, and where one goes.
        ["Scene"] = [Solid("M1.7,3 H6 V5.5 H9 V3 H14.3 V14 H1.7 Z", Teal), Line("M4.5,8.5 H11.5 M4.5,11 H9", 1.3, White)],
        ["Instance"] = [new Shape(Rounded(1.5, 1.5, 13, 13, 1), null, 1.3, null, IsDashed: true), Solid("M4,4.5 H6.5 V6.5 H9.5 V4.5 H12 V12 H4 Z", Teal)],
        ["Property"] = [Box(1, 4, 14, 8, Teal, 2), Box(9, 5.5, 4.5, 5, Paper)],
        ["Set"] = [Box(1, 4, 14, 8, Paper, 2), Box(9, 5.5, 4.5, 5, Teal)],
        ["ToolbarItem"] = [Box(1, 2, 14, 5, Red), Box(4, 5, 8, 8, Green, 2)],
        ["TitleField"] = [Box(1, 2, 14, 12, Red), Box(3, 5, 10, 5, Paper), Line("M5,6.5 V8.5")],
        ["Tab"] = [Box(1, 6, 14, 8, Paper), Box(1, 2, 7, 5, Violet)],
        ["Sidebar"] = [Box(1, 2, 14, 12, Paper), Box(1, 2, 5, 12, Violet)],
        ["Pane"] = [Box(1, 2, 14, 12, Violet), Box(6, 2, 9, 12, Paper)],
        ["Style"] = [Box(1, 1, 14, 14, Paper, 2), Box(3.5, 3.5, 4, 4, Red), Box(8.5, 3.5, 4, 4, Teal), Box(3.5, 8.5, 9, 4, Violet)],
        ["String"] = [Box(1, 2, 14, 9, Paper, 2), Solid("M4,11 L4,14.5 L8,11 Z", Paper), Line("M4.5,5 H11.5 M4.5,8 H9")],
    };

    private static Shape[] Picture =>
    [
        Box(1, 2, 14, 12, Sky),
        Solid("M1.7,13 L6,7 L9,10.5 L11,8.5 L14.4,13 Z", Green),
        new Shape(new EllipseGeometry(new Rect(10, 3.5, 3, 3)), White, 0, null),
    ];

    private static Shape Box(double x, double y, double width, double height, IBrush fill, double radius = 1) =>
        new(Rounded(x, y, width, height, radius), fill, 1.3, null);

    private static Shape Line(string path, double thickness = 1.3, IBrush? stroke = null) => new(Geometry.Parse(path), null, thickness, stroke ?? Ink);

    private static Shape Solid(string path, IBrush fill, double thickness = 1.3) => new(Geometry.Parse(path), fill, thickness, Ink);

    private static RectangleGeometry Rounded(double x, double y, double width, double height, double radius) =>
        new(new Rect(x, y, width, height), radius, radius);

    private static ImmutableSolidColorBrush Fill(uint color) => new(Color.FromUInt32(0xFF000000 | color));

    /// <summary>A part of a picture; one without a stroke of its own is outlined with the role.</summary>
    private sealed record Shape(Geometry Geometry, IBrush? Fill, double Thickness, IBrush? Stroke, bool IsDashed = false)
    {
        public void Draw(DrawingContext context, IBrush? outline)
        {
            var pen = Thickness == 0 ? null
                : new Pen(Stroke ?? outline, Thickness, IsDashed ? new DashStyle([1.5, 1.5], 0) : null, PenLineCap.Round, PenLineJoin.Round);
            context.DrawGeometry(Fill, pen, Geometry);
        }
    }
}
