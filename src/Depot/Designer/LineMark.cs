using Avalonia;
using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;

namespace Depot.Designer;

/// <summary>Marks the selected element's line in the text, so it's easy to find among the others.</summary>
/// <param name="brush">What to mark it with, asked for each time, since it changes with light and dark.</param>
public sealed class LineMark(Func<IBrush?> brush) : IBackgroundRenderer
{
    /// <summary>The line marked, from 1, or <see langword="null"/> for none.</summary>
    public int? Line { get; set; }

    public KnownLayer Layer => KnownLayer.Background;

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(textView);
        ArgumentNullException.ThrowIfNull(drawingContext);
        if (Line is not { } line || brush() is not { } fill || textView.Document is not { } document || line > document.LineCount)
            return;
        foreach (var rect in BackgroundGeometryBuilder.GetRectsForSegment(textView, new TextSegment { StartOffset = document.GetLineByNumber(line).Offset }))
            drawingContext.FillRectangle(fill, new Rect(0, rect.Top, textView.Bounds.Width, rect.Height));
    }
}
