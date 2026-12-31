using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Depot.Rendering;

namespace Depot.Designer;

/// <summary>What's drawn over the canvas's picture: the selection, and where a drag would go.</summary>
/// <param name="Bounds">The selection, or the frame a drag gives it.</param>
/// <param name="Handles">The handles it's resized by.</param>
/// <param name="Around">The stack the selection is in, or that a drag goes in.</param>
/// <param name="Gaps">The room a stack leaves between what it holds.</param>
/// <param name="Drop">Where a drag would go: a line, or a frame when <paramref name="IsDropFrame"/> says so.</param>
/// <param name="Label">What a drag is doing, such as the size it gives.</param>
public sealed record Overlay(
    FrameRect? Bounds = null,
    IReadOnlyList<Handle>? Handles = null,
    FrameRect? Around = null,
    IReadOnlyList<FrameRect>? Gaps = null,
    FrameRect? Drop = null,
    bool IsDropFrame = false,
    string? Label = null);

/// <summary>
/// Draws an <see cref="Overlay"/> over the canvas. Its lines, handles, and words are the same size at every zoom, so
/// they can always be seen and grabbed.
/// </summary>
public sealed class CanvasOverlay : Control
{
    // GNOME's blue, so the selection reads over the amber accent and every look's surfaces. Immutable, since a
    // mutable brush belongs to the thread that made it, and a static one is made wherever the class is first used.
    private static readonly Color Blue = Color.FromRgb(0x35, 0x84, 0xE4);
    private static readonly IBrush Selected = new ImmutableSolidColorBrush(Blue);
    private static readonly IBrush Tint = new ImmutableSolidColorBrush(Blue, 0.2);
    // Darkened, so white words read on it.
    private static readonly IBrush Label = new ImmutableSolidColorBrush(Color.FromRgb(0x1F, 0x62, 0xB8));

    private Overlay shown = new();
    private double zoom = 1;

    public CanvasOverlay() => IsHitTestVisible = false;

    /// <summary>What's drawn.</summary>
    public Overlay Shown
    {
        get => shown;
        set
        {
            shown = value;
            InvalidateVisual();
        }
    }

    /// <summary>How large the picture's pixels are drawn.</summary>
    public double Zoom
    {
        get => zoom;
        set
        {
            zoom = value;
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        Pen dashed = new(Selected, 1, new DashStyle([3, 3], 0)), solid = new(Selected, 2), edge = new(Label, 1.5);
        foreach (var gap in shown.Gaps ?? [])
            context.FillRectangle(Tint, Scaled(gap));
        if (shown.Around is { } around)
            context.DrawRectangle(null, dashed, Scaled(around).Inflate(2.5), 3, 3);
        if (shown.Bounds is { } bounds)
        {
            var frame = Scaled(bounds);
            context.DrawRectangle(null, solid, frame.Inflate(1), 2, 2);
            foreach (var handle in shown.Handles ?? [])
            {
                var (x, y) = FrameDrag.Centre(bounds, handle);
                context.DrawRectangle(Brushes.White, edge, new Rect(x * zoom, y * zoom, 0, 0).Inflate(FrameDrag.HandleSize / 2), 1, 1);
            }
        }

        if (shown.Drop is { } drop)
        {
            if (shown.IsDropFrame)
                context.DrawRectangle(Tint, dashed, Scaled(drop), 3, 3);
            else
                context.DrawRectangle(Selected, null, Line(Scaled(drop)), 1.5, 1.5);
        }

        if (shown.Label is { } words && (shown.Around ?? shown.Bounds ?? shown.Drop) is { } labelled)
            DrawLabel(context, words, Scaled(labelled));
    }

    private void DrawLabel(DrawingContext context, string words, Rect over)
    {
        FormattedText text = new(words, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 11, Brushes.White);
        // Above it, or just inside when there's no room above.
        var height = text.Height + 5;
        var top = over.Top - height - 5 >= -20 ? over.Top - height - 5 : over.Top + 5;
        Rect back = new(over.Left - 1, top, text.Width + 12, height);
        context.DrawRectangle(Label, null, back, 3, 3);
        context.DrawText(text, new Point(back.X + 6, back.Y + 2.5));
    }

    private Rect Scaled(FrameRect rect) => new(rect.X * zoom, rect.Y * zoom, rect.Width * zoom, rect.Height * zoom);

    // A line stays three pixels thick when the canvas is shown small.
    private static Rect Line(Rect line) =>
        line.Width < line.Height
            ? new Rect(line.Center.X - 1.5, line.Y - 2, 3, line.Height + 4)
            : new Rect(line.X - 2, line.Center.Y - 1.5, line.Width + 4, 3);

    /// <summary>The room a stack leaves between the things it holds, across the whole stack.</summary>
    /// <param name="held">Where they're drawn, in order.</param>
    public static IReadOnlyList<FrameRect> GapsBetween(FrameRect stack, IReadOnlyList<FrameRect> held, bool isRow)
    {
        ArgumentNullException.ThrowIfNull(stack);
        ArgumentNullException.ThrowIfNull(held);
        List<FrameRect> gaps = [];
        for (var index = 1; index < held.Count; index++)
        {
            var (before, after) = (held[index - 1], held[index]);
            var gap = isRow
                ? new FrameRect(before.X + before.Width, stack.Y, after.X - before.X - before.Width, stack.Height)
                : new FrameRect(stack.X, before.Y + before.Height, stack.Width, after.Y - before.Y - before.Height);
            if (gap is { Width: > 0, Height: > 0 })
                gaps.Add(gap);
        }

        return gaps;
    }
}
