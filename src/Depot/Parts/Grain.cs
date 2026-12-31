using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;

namespace Depot.Parts;

/// <summary>
/// A fine, faint grain, as moulded plastic has, over the tiles that add things: light specks on dark and dark ones on
/// light. It's only texture, so it's kept faint enough that words over it read as they would without.
/// </summary>
public sealed class Grain : Control
{
    private const int Side = 96;

    // The most any speck covers what's under it.
    private const int DarkMost = 22, LightMost = 14;

    // The same specks every time, since they're only made to look scattered. Made once, on Avalonia's thread.
    private static ImageBrush? onDark, onLight;

    public Grain()
    {
        IsHitTestVisible = false;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var brush = ActualThemeVariant == ThemeVariant.Dark ? onDark ??= Specks(0xFF, DarkMost) : onLight ??= Specks(0x00, LightMost);
        context.FillRectangle(brush, new Rect(Bounds.Size));
    }

    private static ImageBrush Specks(byte shade, int most)
    {
        Random random = new(1998);
        var pixels = new byte[Side * Side * 4];
        for (var at = 0; at < pixels.Length; at += 4)
        {
            // Mostly nothing, so it's specks rather than a tint.
            var alpha = (byte)Math.Max(0, random.Next(-most, most));
            pixels[at] = pixels[at + 1] = pixels[at + 2] = shade;
            pixels[at + 3] = alpha;
        }

        WriteableBitmap specks = new(new PixelSize(Side, Side), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using (var locked = specks.Lock())
        {
            for (var row = 0; row < Side; row++)
                System.Runtime.InteropServices.Marshal.Copy(pixels, row * Side * 4, locked.Address + (row * locked.RowBytes), Side * 4);
        }

        return new ImageBrush(specks)
        {
            TileMode = TileMode.Tile,
            Stretch = Stretch.None,
            DestinationRect = new RelativeRect(0, 0, Side, Side, RelativeUnit.Absolute),
        };
    }
}
