using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.Imaging;
using Depot.Designer;
using Depot.Interface;
using Depot.Rendering;

namespace Depot;

/// <summary>The window's canvas: how large it's shown, what's drawn over it, and designing on it.</summary>
public sealed partial class MainWindow
{
    /// <summary>The sizes the canvas can be shown at, besides as large as fits.</summary>
    public static IReadOnlyList<double> Zooms { get; } = [0.5, 1, 2];

    // The room kept around the picture, which is CanvasHost's margin in the XAML.
    private const double Surround = 24;

    // About three lines of text for each notch of the wheel, which is as far as it goes in a game.
    private const double WheelStep = 54;

    // Page Up and Page Down leave a little of what was showing, to find your place by.
    private const float PageShare = 0.9f;

    // What stands in for a game behind a shell or a scene: plain, and far enough from the canvas's own colour to have an edge.
    private static readonly IBrush DarkBackdrop = new ImmutableSolidColorBrush(Color.FromRgb(0x20, 0x24, 0x2C));
    private static readonly IBrush LightBackdrop = new ImmutableSolidColorBrush(Color.FromRgb(0xE9, 0xEB, 0xEF));

    private Drag? drag;
    private (LibraryControl Part, DropPlace? Place)? carried;
    private double? chosenZoom;
    private bool isBackdropLight;

    /// <summary>How large the canvas's pixels are shown, or <see langword="null"/> for as large as fits, up to their own size.</summary>
    public double? ChosenZoom
    {
        get => chosenZoom;
        set
        {
            chosenZoom = value;
            ShowZoom();
            RefreshMenus();
        }
    }

    /// <summary>How large the canvas's pixels are shown now.</summary>
    public double Zoom { get; private set; } = 1;

    /// <summary>Whether a shell is shown on light rather than on dark.</summary>
    public bool IsBackdropLight
    {
        get => isBackdropLight;
        set
        {
            isBackdropLight = value;
            ShowBackdrop();
            RefreshMenus();
        }
    }

    /// <summary>Whether what's behind the document shows: a shell without a style, which the game shows through, or a scene.</summary>
    public bool HasBackdrop => Design?.Xml?.Children.Any(child => child.Name == "Scene" || (child.Name == "Shell" && child["style"] is null)) == true;

    /// <summary>What's drawn over the canvas now, for tests.</summary>
    public Overlay Overlay => overlay.Shown;

    /// <summary>The largest zoom, up to 1, in whole hundredths, that shows all of a picture in the room there is.</summary>
    public static double Fit(Size room, Size picture)
    {
        // Before the window is laid out there's no room at all, which says nothing.
        if (room.Width <= 0 || room.Height <= 0 || picture.Width <= 0 || picture.Height <= 0)
            return 1;
        var fits = Math.Min((room.Width - (2 * Surround)) / picture.Width, (room.Height - (2 * Surround)) / picture.Height);
        return Math.Clamp(Math.Floor(fits * 100) / 100, 0.1, 1);
    }

    // Shows the picture at its zoom. A drag keeps the one it started at, since fitting a window as it grows would move
    // it under the pointer.
    private void ShowZoom()
    {
        var picture = canvas.Source?.Size ?? default;
        var fit = Fit(canvasScroll.Bounds.Size, picture);
        if (drag is null)
            Zoom = chosenZoom ?? fit;
        (canvas.Width, canvas.Height) = (picture.Width * Zoom, picture.Height * Zoom);
        // Whole pixels stay sharp; a smaller picture is smoothed, or thin lines would come and go.
        RenderOptions.SetBitmapInterpolationMode(canvas, Zoom >= 1 ? BitmapInterpolationMode.None : BitmapInterpolationMode.HighQuality);
        overlay.Zoom = Zoom;
        zoomButton.Content = (chosenZoom is { } chosen
            ? Words.Get(TextKeys.ZoomPercent, $"{chosen * 100:0}")
            : canvas.Source is null ? Words.Get(TextKeys.ZoomFit) : Words.Get(TextKeys.ZoomFitPercent, $"{fit * 100:0}")) + " ▾";
    }

    private void ShowBackdrop()
    {
        backdropGroup.IsVisible = HasBackdrop;
        backdropButton.Content = Words.Get(isBackdropLight ? TextKeys.BackdropLight : TextKeys.BackdropDark) + " ▾";
        backdropFill.IsVisible = canvas.Source is not null && Frames?.Kind is "shell" or "scene";
        backdropFill.Background = isBackdropLight ? LightBackdrop : DarkBackdrop;
    }

    private IReadOnlyList<Handle> HandlesOf(int element) =>
        Design is { IsEditable: true } design ? FrameEdit.HandlesFor(design, element) : [];

    /// <summary>
    /// Outlines the selection over the canvas, with handles on what can be resized. In a stack, the stack is outlined
    /// too, and the room it leaves between things is tinted.
    /// </summary>
    private void ShowSelection()
    {
        if (Selection is not { } element || Map is not { } map || map.BoundsOf(element) is not { } bounds || Design?.Xml is not { } xml)
        {
            overlay.Shown = new Overlay();
            return;
        }

        var parent = xml.Children[element].Parent;
        var isInStack = parent != UIDocument.Root && FrameEdit.IsStack(xml.Children[parent].Name);
        int? stack = FrameEdit.IsStack(xml.Children[element].Name) ? element : isInStack ? parent : null;
        overlay.Shown = new Overlay(
            bounds,
            HandlesOf(element),
            isInStack ? map.BoundsOf(parent) : null,
            stack is { } shown && map.BoundsOf(shown) is { } around
                ? CanvasOverlay.GapsBetween(around, [.. xml.ChildrenOf(shown).Select(map.BoundsOf).OfType<FrameRect>()], xml.Children[shown].Name == "HStack")
                : null);
    }

    /// <summary>A drag on the canvas: what it moves, from where, and what it would do so far.</summary>
    private sealed class Drag(int element, Handle handle, Point start, FrameRect bounds, UIDocument from, bool isPlaced, int? over)
    {
        public int Element { get; } = element;
        public Handle Handle { get; } = handle;
        public Point Start { get; } = start;
        public FrameRect Bounds { get; } = bounds;
        public UIDocument From { get; } = from;

        /// <summary>Whether a stack or a grid places it, so it goes from one place in one to another.</summary>
        public bool IsPlaced { get; } = isPlaced;

        /// <summary>The stack or grid it was over to begin with. Something laid over a stack is moved about, not put in it.</summary>
        public int? Over { get; } = over;

        public FrameChange Change { get; set; }
        public UIDocument? Pending { get; set; }
        public DropPlace? Into { get; set; }
    }

    /// <summary>Presses on the canvas at a point in its picture's pixels, as a click does; for the pointer and for tests.</summary>
    public void PressCanvas(Point point)
    {
        if (Map is null || Design is not { IsEditable: true } current)
            return;

        // A handle of what's selected wins over whatever is under it; otherwise the press selects what's there.
        var (x, y) = ((float)point.X, (float)point.Y);
        var handle = Handle.None;
        var element = Selection is { } selected && Map.BoundsOf(selected) is { } bounds
            && (handle = FrameDrag.HandleAt(bounds, x, y, HandlesOf(selected), (float)Zoom)) != Handle.None
                ? selected
                : Map.ElementAt(x, y);
        Select(element, isInView: true);

        // A handle resizes what has one. Dragging anywhere else moves what has a place of its own, or takes what a
        // stack or a grid places to another place in one.
        if (element is not { } index || Map?.BoundsOf(index) is not { } from)
            return;
        var isPlaced = FrameEdit.Placement(current, index) is UIPlacement.InStack or UIPlacement.InGrid;
        if (handle != Handle.None || isPlaced || FrameEdit.IsMovable(current, index))
            drag = new Drag(index, handle, point, from, current, isPlaced, isPlaced ? null : DropPlace.ForMove(current, Map, x, y, index)?.Parent);
    }

    /// <summary>Drags what was pressed to a point; the outline follows now, Hudini's picture as soon as it's drawn.</summary>
    public void DragCanvas(Point point)
    {
        if (drag is null)
            return;

        // A click that slips a little is still a click.
        var moved = point - drag.Start;
        var isSlip = drag.Into is null && Math.Max(Math.Abs(moved.X), Math.Abs(moved.Y)) * Zoom < Parts.AddTray.Slip;
        if (drag.Handle == Handle.None && !(isSlip && drag.IsPlaced))
        {
            var into = Map is { } map ? DropPlace.ForMove(drag.From, map, (float)point.X, (float)point.Y, drag.Element) : null;
            drag.Into = into?.Parent == drag.Over ? null : into;
            if (drag.Into is { } place)
            {
                // It's drawn where it was until it's let go of, since the stack decides where it goes.
                if (drag.Pending is not null)
                {
                    (drag.Pending, drag.Change) = (null, default);
                    RequestPicture();
                }

                ShowDrop(place, drag.From, drag.Bounds);
                return;
            }

            if (drag.IsPlaced)
            {
                ShowSelection();
                return;
            }
        }
        else if (drag.IsPlaced && drag.Handle == Handle.None)
        {
            return;
        }

        // Whole pixels, as documents are written.
        var change = FrameDrag.Change(drag.Bounds, drag.Handle, (float)Math.Round(moved.X), (float)Math.Round(moved.Y));
        var isShown = change == drag.Change && overlay.Shown.Drop is null;
        if (isShown)
            return;
        drag.Change = change;

        try
        {
            drag.Pending = change.IsEmpty ? null : FrameEdit.Apply(drag.From, drag.Element, drag.Bounds, change);
            var frame = change.ApplyTo(drag.Bounds);
            overlay.Shown = new Overlay(frame, HandlesOf(drag.Element), Label: drag.Handle == Handle.None
                ? $"{frame.X - Map?.Content.X ?? 0:0}, {frame.Y - Map?.Content.Y ?? 0:0}"
                : $"{frame.Width:0} × {frame.Height:0}");
            RequestPicture((drag.Pending ?? drag.From).Text);
        }
        catch (UIScriptException exception)
        {
            ShowStatus(Words.Get(TextKeys.StatusRefused, exception.Message), isProblem: true);
        }
    }

    /// <summary>Lets go of a drag: the text changes once, so one Undo takes the whole drag back.</summary>
    public void ReleaseCanvas()
    {
        if (drag is not { } released)
            return;
        drag = null;
        if (released.Into is { } place)
        {
            Edit(current => DesignEdits.MoveTo(current, released.Element, place, Map));
        }
        else if (released.Pending is { } pending)
        {
            Apply(pending);
        }

        ShowZoom();
        ShowSelection();
    }

    /// <summary>Stops a drag, on the canvas or from the tray, leaving everything as it was.</summary>
    /// <returns>Whether there was one.</returns>
    public bool CancelDrag()
    {
        if (tray.Cancel() || PutFileBack())
            return true;
        if (drag is not { } stopped)
            return false;
        drag = null;
        if (stopped.Pending is not null)
            RequestPicture();
        ShowSelection();
        return true;
    }

    /// <summary>Carries something new over the canvas, to a point in its picture's pixels, or off it for <see langword="null"/>.</summary>
    public void CarryOver(LibraryControl part, Point? point)
    {
        var place = point is { } at && Map is { } map && Design is { IsEditable: true } current
            ? DropPlace.ForNew(current, map, (float)at.X, (float)at.Y, part)
            : null;
        carried = (part, place);
        if (place is null)
            ShowSelection();
        else
            ShowDrop(place, Design!, null);
    }

    /// <summary>Lets go of what's carried, which adds it where it would go, or nowhere off the canvas.</summary>
    /// <returns>Whether it was added.</returns>
    public bool DropCarried()
    {
        var dropped = carried;
        carried = null;
        var isAdded = dropped is { Place: { } place } && Map is { } map
            && EditNew(current => DesignEdits.AddAt(current, dropped.Value.Part, place, map, Selection));
        ShowSelection();
        return isAdded;
    }

    private void ShowDrop(DropPlace place, UIDocument document, FrameRect? from)
    {
        var holder = place.Parent == UIDocument.Root ? null : document.Xml!.Children[place.Parent];
        var name = holder is null ? "" : holder["name"] ?? holder.Name;
        overlay.Shown = new Overlay(
            from,
            Around: place.Holder,
            Drop: place.Kind == DropKind.Around ? null : place.Line,
            IsDropFrame: place.Kind == DropKind.At,
            Label: place.Kind switch
            {
                DropKind.Among => Words.Get(TextKeys.CanvasInto, name),
                DropKind.Around => Words.Get(TextKeys.CanvasAround, name),
                _ => holder is null ? $"{place.Line.X - Map!.Content.X:0}, {place.Line.Y - Map.Content.Y:0}" : Words.Get(TextKeys.CanvasInto, name),
            });
    }

    private Point OnPicture(PointerEventArgs e) => e.GetPosition(canvas) / Zoom;

    private void OnTrayDragged(string element, PointerEventArgs e)
    {
        ShowInHand(element, element, e);
        CarryOver(DesignEdits.Part(element), PointOnCanvas(e));
    }

    // Shows what's carried beside the pointer.
    private void ShowInHand(string kind, string name, PointerEventArgs e)
    {
        var at = e.GetPosition(this);
        (handPicture.Kind, handName.Text, hand.IsVisible) = (kind, name, true);
        Avalonia.Controls.Canvas.SetLeft(hand, at.X + 12);
        Avalonia.Controls.Canvas.SetTop(hand, at.Y + 10);
    }

    // Where the pointer is on the picture, only where the canvas can be seen, not where it's scrolled out of the way under a pane.
    private Point? PointOnCanvas(PointerEventArgs e) =>
        !isPaneExpanded && new Rect(canvasScroll.Bounds.Size).Contains(e.GetPosition(canvasScroll)) ? OnPicture(e) : null;

    private void OnTrayDropped(string element)
    {
        hand.IsVisible = false;
        if (DropCarried())
            canvasHost.Focus();
    }

    private void OnTrayCancelled()
    {
        hand.IsVisible = false;
        carried = null;
        ShowSelection();
    }

    private void OnCanvasPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(canvasHost).Properties.IsLeftButtonPressed)
            return;
        canvasHost.Focus();
        PressCanvas(OnPicture(e));
        if (e.ClickCount == 2 && PlacedScene is not null)
        {
            CancelDrag();
            OpenScene();
            e.Handled = true;
            return;
        }

        if (drag is not null)
            e.Pointer.Capture(canvasHost);
        e.Handled = true;
    }

    // A page that can't go further that way leaves the wheel to the canvas, which may be larger than its room.
    private void OnCanvasWheel(object? sender, PointerWheelEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.None && ScrollPageAt(OnPicture(e), (float)(-e.Delta.Y * WheelStep)))
            e.Handled = true;
    }

    /// <summary>
    /// Scrolls the page at a point in the picture down by some of its pixels, or up when they're negative, and says
    /// whether it moved; for the wheel and for tests.
    /// </summary>
    public bool ScrollPageAt(Point point, float distance) => ScrollPage(Map?.PageAt((float)point.X, (float)point.Y), distance);

    /// <summary>Scrolls the page that's selected, or that the selection is on, by nearly all it shows, as Page Up and Page Down do.</summary>
    public bool ScrollSelectedPage(int direction)
    {
        if (Selection is not { } element || Design is not { Xml: { } xml } design)
            return false;
        var name = xml.Children[element].Name == "Scroll" ? xml.Children[element]["name"] : PageScroll.PageOf(design, element);
        var page = name is null ? null : Map?.PageNamed(name);
        return ScrollPage(page, direction * PageShare * (page?.Frame.Height ?? 0));
    }

    // A drag goes by where things were when it began, so nothing moves under it.
    private bool ScrollPage(FrameElement? page, float distance)
    {
        if (page is null || drag is not null || carried is not null || Design is not { IsEditable: true } design
            || !tab.Scroll.By(design, page, distance))
        {
            return false;
        }

        RequestPicture();
        return true;
    }

    private void OnCanvasMoved(object? sender, PointerEventArgs e)
    {
        if (drag is not null)
        {
            DragCanvas(OnPicture(e));
            return;
        }

        ShowCursor(OnPicture(e));
    }

    // A handle shows which way it resizes.
    private void ShowCursor(Point point)
    {
        var handle = Selection is { } selected && Map?.BoundsOf(selected) is { } bounds
            ? FrameDrag.HandleAt(bounds, (float)point.X, (float)point.Y, HandlesOf(selected), (float)Zoom)
            : Handle.None;
        if (handle == cursorHandle)
            return;
        cursorHandle = handle;
        canvasHost.Cursor = handle switch
        {
            Handle.None => null,
            Handle.Left or Handle.Right => new Cursor(StandardCursorType.SizeWestEast),
            Handle.Top or Handle.Bottom => new Cursor(StandardCursorType.SizeNorthSouth),
            Handle.TopLeft => new Cursor(StandardCursorType.TopLeftCorner),
            Handle.TopRight => new Cursor(StandardCursorType.TopRightCorner),
            Handle.BottomLeft => new Cursor(StandardCursorType.BottomLeftCorner),
            _ => new Cursor(StandardCursorType.BottomRightCorner),
        };
    }

    private Handle cursorHandle;

    private void OnCanvasReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (drag is null)
            return;
        // Losing the pointer cancels a drag, so it's let go of first.
        ReleaseCanvas();
        e.Pointer.Capture(null);
    }

    // The designer's keys, while the canvas or outline has the keyboard, so they still edit text in the editor.
    private void OnCanvasKeyDown(object? sender, KeyEventArgs e)
    {
        var command = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var step = shift ? DesignEdits.BigNudge : 1;
        Action? action = (e.Key, command, shift) switch
        {
            (Key.Z, true, false) => Undo,
            (Key.Z, true, true) or (Key.Y, true, _) => Redo,
            (Key.Delete or Key.Back, false, _) => () => DeleteSelection(),
            (Key.D, true, _) => () => DuplicateSelection(),
            (Key.OemCloseBrackets, true, false) => () => BringForward(),
            (Key.OemOpenBrackets, true, false) => () => SendBackward(),
            (Key.OemCloseBrackets, true, true) => () => MoveIn(),
            (Key.OemOpenBrackets, true, true) => () => MoveOut(),
            (Key.Escape, false, _) => SelectAround,
            (Key.PageUp, false, _) when sender == canvasHost => () => ScrollSelectedPage(-1),
            (Key.PageDown, false, _) when sender == canvasHost => () => ScrollSelectedPage(1),
            (Key.Left, false, _) when sender == canvasHost => () => Nudge(-step, 0),
            (Key.Right, false, _) when sender == canvasHost => () => Nudge(step, 0),
            (Key.Up, false, _) when sender == canvasHost => () => Nudge(0, -step),
            (Key.Down, false, _) when sender == canvasHost => () => Nudge(0, step),
            _ => null,
        };
        if (action is null)
            return;
        action();
        e.Handled = true;
    }

    /// <summary>Selects what the selection is in, and the document's window from the outermost.</summary>
    public void SelectAround()
    {
        if (Selection is not { } element || Design?.Xml is not { } xml)
            return;
        var parent = xml.Children[element].Parent;
        if (parent != UIDocument.Root)
            Select(parent);
        else if (RootOf(xml) is { } root)
            Select(root);
    }

    /// <summary>
    /// Adds a control or part from the library, in or beside what's selected, selects it, and says why if Hudini
    /// wouldn't read it.
    /// </summary>
    public bool Add(string element) => EditNew(current => DesignEdits.Add(current, element, Selection, Map));

    // The canvas gets the keyboard, so the arrows place what was just added.
    private void AddFromTray(string element)
    {
        if (Add(element))
            canvasHost.Focus();
    }

    /// <summary>
    /// Moves the selection by whole pixels, as the arrow keys do. Something in a stack moves a place earlier or later
    /// instead, by the arrows that run along the stack.
    /// </summary>
    public bool Nudge(int dx, int dy)
    {
        if (Selection is { } stacked && Design is { IsEditable: true } design && FrameEdit.Placement(design, stacked) == UIPlacement.InStack)
        {
            var isRow = design.Xml!.Children[design.Xml.Children[stacked].Parent].Name == "HStack";
            var along = isRow ? dx : dy;
            return along != 0 && (along > 0 ? BringForward() : SendBackward());
        }

        if (Selection is not { } element || Map?.BoundsOf(element) is not { } bounds || Design?.Xml is not { } xml
            || !FrameEdit.IsMovable(Design, element))
        {
            return false;
        }

        return Edit(current => (FrameEdit.Apply(current, element, bounds, new FrameChange(dx, dy, 0, 0)), element));
    }

    /// <summary>Deletes the selection, with the comments above it, leaving nothing selected.</summary>
    public bool DeleteSelection() =>
        Selection is { } element && Edit(current => (current.RemoveElement(element), (int?)null));

    /// <summary>Copies the selection just after it, set off down and right, and selects the copy.</summary>
    public bool DuplicateSelection() =>
        Selection is { } element && EditNew(current => DesignEdits.Duplicate(current, element));

    /// <summary>Moves the selected control or visual in front of the next one.</summary>
    public bool BringForward() => Selection is { } element && Edit(current => DesignEdits.BringForward(current, element));

    /// <summary>Moves the selected control or visual behind the one before it.</summary>
    public bool SendBackward() => Selection is { } element && Edit(current => DesignEdits.SendBackward(current, element));

    /// <summary>Moves the selection into the nearest thing beside it that can hold it, such as a stack.</summary>
    public bool MoveIn() => Selection is { } element && Edit(current => DesignEdits.MoveIn(current, element, Map));

    /// <summary>Moves the selection out of what it's in, to just after it.</summary>
    public bool MoveOut() => Selection is { } element && Edit(current => DesignEdits.MoveOut(current, element, Map));

    // Makes an edit that adds something, and shows the inspector from the top, where what's new is named.
    private bool EditNew(Func<UIDocument, (UIDocument Document, int Element)> edit)
    {
        if (!Edit(edit))
            return false;
        inspectorScroll.ScrollToHome();
        return true;
    }

    // Makes a designer edit, selecting what it says to, or says why Hudini wouldn't read the result.
    private bool Edit(Func<UIDocument, (UIDocument Document, int Element)> edit) =>
        Edit(current => { var (edited, element) = edit(current); return (edited, (int?)element); });

    private bool Edit(Func<UIDocument, (UIDocument Document, int? Element)> edit)
    {
        if (Design is not { IsEditable: true } current)
            return false;
        try
        {
            var (edited, element) = edit(current);
            Apply(edited);
            Select(element);
            return true;
        }
        catch (Exception exception) when (exception is UIScriptException or ArgumentException)
        {
            ShowStatus(Words.Get(TextKeys.StatusRefused, exception.Message), isProblem: true);
            return false;
        }
    }
}
