using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Depot.Parts;

/// <summary>
/// The tray of elements to add, under the inspector: a tile for each, with its picture and its name. Clicking one adds
/// it where someone is working, and dragging one out takes it to its place on the canvas. While it's out, its tile is
/// an empty slot. The arrow keys go from tile to tile, and Tab goes past them all.
/// </summary>
public sealed class AddTray : UniformGrid
{
    /// <summary>How far a tile is dragged before it comes out, so a click that slips is still a click.</summary>
    public const double Slip = 5;

    private readonly Dictionary<string, Button> tiles = new(StringComparer.Ordinal);
    private (string Element, Button Tile, Point Start)? pressed;
    private bool isOut;
    // The click that ends a drag over its own tile isn't one.
    private bool ignoresClick;

    /// <summary>What the tray offers, in order. The Insert menu has these and everything else that can be added.</summary>
    public static IReadOnlyList<string> Elements { get; } =
    [
        "Text", "Button", "TextField",
        "TextArea", "Checkbox", "Popup",
        "Slider", "ProgressBar", "List",
        "Grid", "Visual", "Scroll",
        "Box", "HStack", "VStack",
    ];

    public AddTray()
    {
        Columns = 3;
        RowSpacing = ColumnSpacing = 5;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Once);
        XYFocus.SetNavigationModes(this, XYFocusNavigationModes.Keyboard);
        foreach (var element in Elements)
            Children.Add(tiles[element] = MakeTile(element));
    }

    /// <summary>A tile was clicked: add its element where someone is working.</summary>
    public event Action<string>? Chosen;

    /// <summary>A tile is out of the tray, and the pointer moved.</summary>
    public event Action<string, PointerEventArgs>? Dragged;

    /// <summary>A tile that was out was let go of, at the last place it was dragged to.</summary>
    public event Action<string>? Dropped;

    /// <summary>A tile that was out went back without being let go of.</summary>
    public event Action? Cancelled;

    /// <summary>The tile for an element, for tests.</summary>
    public Button Tile(string element) => tiles[element];

    /// <summary>Puts back a tile that's out, as Escape does.</summary>
    /// <returns>Whether one was.</returns>
    public bool Cancel()
    {
        if (!isOut)
            return false;
        PutBack();
        ignoresClick = true;
        Cancelled?.Invoke();
        return true;
    }

    private Button MakeTile(string element)
    {
        Button tile = new()
        {
            Classes = { "tile" },
            Content = new Panel
            {
                Children =
                {
                    new Border { CornerRadius = new CornerRadius(7), ClipToBounds = true, Child = new Grain() },
                    new StackPanel
                    {
                        Spacing = 4,
                        VerticalAlignment = VerticalAlignment.Center,
                        Children =
                        {
                            new PartPicture { Kind = element, Width = 22, Height = 22, HorizontalAlignment = HorizontalAlignment.Center },
                            new TextBlock { Text = element, Classes = { "caption" }, HorizontalAlignment = HorizontalAlignment.Center },
                        },
                    },
                },
            },
        };
        AutomationProperties.SetName(tile, element);
        ToolTip.SetTip(tile, Words.Get(TextKeys.TrayTip, element));
        tile.Click += (_, _) =>
        {
            if (!ignoresClick)
                Chosen?.Invoke(element);
            ignoresClick = false;
        };

        // The button handles the pointer for itself first, so these ask to hear of it anyway.
        tile.AddHandler(PointerPressedEvent, (_, e) =>
        {
            ignoresClick = false;
            if (e.GetCurrentPoint(tile).Properties.IsLeftButtonPressed)
                pressed = (element, tile, e.GetPosition(this));
        }, RoutingStrategies.Bubble, handledEventsToo: true);
        tile.AddHandler(PointerMovedEvent, (_, e) => OnMoved(e), RoutingStrategies.Bubble, handledEventsToo: true);
        tile.AddHandler(PointerReleasedEvent, (_, _) => OnReleased(), RoutingStrategies.Tunnel, handledEventsToo: true);
        tile.PointerCaptureLost += (_, _) => Cancel();
        return tile;
    }

    private void OnMoved(PointerEventArgs e)
    {
        if (pressed is not { } held)
            return;
        var moved = e.GetPosition(this) - held.Start;
        if (!isOut)
        {
            if (Math.Abs(moved.X) < Slip && Math.Abs(moved.Y) < Slip)
                return;
            isOut = true;
            held.Tile.Classes.Add("out");
            ToolTip.SetIsOpen(held.Tile, false);
        }

        Dragged?.Invoke(held.Element, e);
    }

    private void OnReleased()
    {
        if (pressed is not { } held)
            return;
        var wasOut = isOut;
        PutBack();
        if (!wasOut)
            return;
        ignoresClick = true;
        Dropped?.Invoke(held.Element);
    }

    private void PutBack()
    {
        pressed?.Tile.Classes.Remove("out");
        pressed = null;
        isOut = false;
    }
}
