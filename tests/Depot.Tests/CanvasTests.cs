using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Depot.Designer;
using Depot.Interface;
using Depot.Parts;

namespace Depot.Tests;

/// <summary>The canvas in the window: its zoom and backdrop, dragging in and out of stacks, the tray, and the breadcrumbs.</summary>
public sealed class CanvasTests : IDisposable
{
    // With the title bar: a is at (20, 40), 100 by 20, b at (20, 70), and free at (200, 50), 60 by 20.
    private const string Stacked = """
        <UIScript version="1">
          <Window width="300" height="150"/>
          <VStack name="column" x="20" y="10" width="100" spacing="10">
            <Button name="a" height="20"/>
            <Button name="b" height="20"/>
          </VStack>
          <Button name="free" x="200" y="20" width="60" height="20"/>
        </UIScript>
        """;

    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    private (MainWindow Window, FakeRenderer Renderer) Open(string text = Stacked)
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        Assert.True(window.Open(folder.File("stacked.uix", text)));
        return (window, renderer);
    }

    private static string? Selected(MainWindow window) =>
        window.Selection is { } element ? window.Design!.Xml!.Children[element]["name"] ?? window.Design.Xml.Children[element].Name : null;

    [Fact]
    public void FitShowsAllOfAPictureAndNeverEnlargesIt() => TestApp.Run(() =>
    {
        Assert.Equal(1, MainWindow.Fit(new Size(1000, 1000), new Size(300, 200)));
        Assert.Equal(0.5, MainWindow.Fit(new Size(448, 900), new Size(800, 200)));
        Assert.Equal(0.5, MainWindow.Fit(new Size(1000, 148), new Size(100, 200)));
        Assert.Equal(1, MainWindow.Fit(default, new Size(100, 200)));
        Assert.True(MainWindow.Fit(new Size(10, 10), new Size(100, 200)) > 0);
    });

    [Fact]
    public void AZoomIsKeptAndShownInTheMenusAndTheDesignStaysInPixels() => TestApp.Run(() =>
    {
        var (window, _) = Open();
        window.ChosenZoom = 2;

        Assert.Equal((2, 600), (window.Zoom, window.Get<Image>("Canvas").Width));

        window.PressCanvas(new Point(230, 60));
        window.DragCanvas(new Point(240, 60));
        window.ReleaseCanvas();
        Assert.Contains("name=\"free\" x=\"210\" y=\"20\"", window.Text);

        window.ChosenZoom = null;
        Assert.InRange(window.Zoom, 0.1, 1);
    });

    [Fact]
    public void AHandleIsAsEasyToTakeAtAnyZoom()
    {
        Rendering.FrameRect frame = new(0, 0, 200, 100);
        var handles = FrameDrag.Handles;

        // Seven of its own pixels off the corner is under four on screen when it's shown at half its size.
        Assert.Equal(Handle.None, FrameDrag.HandleAt(frame, 207, 107, handles));
        Assert.Equal(Handle.BottomRight, FrameDrag.HandleAt(frame, 207, 107, handles, zoom: 0.5f));
        Assert.Equal(Handle.None, FrameDrag.HandleAt(frame, 204, 104, handles, zoom: 2));
    }

    [Fact]
    public void OnlyAShellTheGameShowsThroughHasABackdrop() => TestApp.Run(() =>
    {
        const string shell = "<UIScript version=\"1\"><Shell width=\"300\" height=\"200\"/></UIScript>";
        var (window, _) = Open(shell);
        Assert.True(window.HasBackdrop);
        Assert.True(window.Get<Control>("BackdropGroup").IsVisible);

        window.IsBackdropLight = true;
        Assert.Equal(shell, window.Text);

        window = Open().Window;
        Assert.False(window.HasBackdrop);
        Assert.False(window.Get<Control>("BackdropGroup").IsVisible);
    });

    [Fact]
    public void DraggingInAStackReordersItAndOneUndoTakesItBack() => TestApp.Run(() =>
    {
        var (window, _) = Open();

        window.PressCanvas(new Point(60, 50));
        window.DragCanvas(new Point(60, 87));
        Assert.NotNull(window.Overlay.Drop);
        Assert.Equal(Stacked, window.Text);
        window.ReleaseCanvas();

        Assert.True(window.Text.IndexOf("\"b\"", StringComparison.Ordinal) < window.Text.IndexOf("\"a\"", StringComparison.Ordinal));
        Assert.Equal("a", Selected(window));
        window.Undo();
        Assert.Equal(Stacked, window.Text);
    });

    [Fact]
    public void AClickThatSlipsMovesNothingInAStack() => TestApp.Run(() =>
    {
        var (window, _) = Open();

        window.PressCanvas(new Point(60, 58));
        window.DragCanvas(new Point(60, 61));
        Assert.Null(window.Overlay.Drop);
        window.ReleaseCanvas();

        Assert.Equal(Stacked, window.Text);
        Assert.False(window.HasUnsavedChanges);
    });

    [Fact]
    public void AFreeThingDraggedOverAStackGoesInItAndIsDrawnWhereItWasTillThen() => TestApp.Run(() =>
    {
        var (window, renderer) = Open();

        window.PressCanvas(new Point(230, 60));
        window.DragCanvas(new Point(180, 60));
        Assert.Contains("x=\"150\"", renderer.Requests[^1].Document);
        window.DragCanvas(new Point(60, 66));
        Assert.Equal(Stacked, renderer.Requests[^1].Document);
        window.ReleaseCanvas();

        Assert.Equal("column", window.Design!.Xml!.Children[window.Design.Xml.Children[window.Selection!.Value].Parent]["name"]);
        Assert.DoesNotContain("x=\"200\"", window.Text);
    });

    [Fact]
    public void WhatAStackPlacesGoesNowhereOffOne() => TestApp.Run(() =>
    {
        var (window, _) = Open();

        window.PressCanvas(new Point(60, 50));
        window.DragCanvas(new Point(200, 140));
        window.ReleaseCanvas();

        Assert.Equal(Stacked, window.Text);
    });

    [Fact]
    public void CancellingADragLeavesEverythingAsItWas() => TestApp.Run(() =>
    {
        var (window, renderer) = Open();
        Assert.False(window.CancelDrag());

        window.PressCanvas(new Point(230, 60));
        window.DragCanvas(new Point(240, 90));
        Assert.True(window.CancelDrag());
        window.ReleaseCanvas();

        Assert.Equal((Stacked, Stacked), (window.Text, renderer.Requests[^1].Document));
        Assert.Equal(window.Map!.BoundsOf(window.Selection!.Value), window.Overlay.Bounds);
    });

    [Fact]
    public void WhatsCarriedFromTheTrayGoesWhereItsLetGoOfOrNowhere() => TestApp.Run(() =>
    {
        var (window, _) = Open();

        window.CarryOver(DesignEdits.Part("Slider"), new Point(60, 66));
        window.CarryOver(DesignEdits.Part("Slider"), null);
        Assert.False(window.DropCarried());
        Assert.False(window.DropCarried());
        Assert.Equal(Stacked, window.Text);

        window.CarryOver(DesignEdits.Part("Slider"), new Point(60, 66));
        Assert.NotNull(window.Overlay.Drop);
        Assert.True(window.DropCarried());
        Assert.Equal("Slider", window.Design!.Xml!.Children[3].Name);
        Assert.Equal(3, window.Selection);
        Assert.Null(window.Overlay.Drop);
    });

    [Fact]
    public void ATileAddsWhenClickedAndIsCarriedWhenDragged() => TestApp.Run(() =>
    {
        var (window, _) = Open();
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var tray = window.Get<AddTray>("Tray");
        List<string> chosen = [];
        List<string> dropped = [];
        tray.Chosen += chosen.Add;
        tray.Dropped += dropped.Add;
        var tile = tray.Tile("Button");
        var at = tile.TranslatePoint(new Point(20, 20), window)!.Value;

        window.MouseDown(at, MouseButton.Left);
        window.MouseMove(at + new Point(2, 1));
        window.MouseUp(at + new Point(2, 1), MouseButton.Left);
        Assert.Equal((1, 0), (chosen.Count, dropped.Count));

        window.MouseDown(at, MouseButton.Left);
        window.MouseMove(at + new Point(-9, 0));
        Assert.Contains("out", tile.Classes);
        window.MouseUp(at + new Point(-9, 0), MouseButton.Left);
        Assert.Equal((1, 1), (chosen.Count, dropped.Count));

        // Escape puts it back, and letting go after that does nothing.
        window.MouseDown(at, MouseButton.Left);
        window.MouseMove(at + new Point(-9, 0));
        Assert.True(window.CancelDrag());
        window.MouseUp(at + new Point(-9, 0), MouseButton.Left);
        Assert.Equal((1, 1), (chosen.Count, dropped.Count));
        Assert.DoesNotContain("out", tile.Classes);

        // The next click is a click again.
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Assert.Equal(2, chosen.Count);
        window.Get<AvaloniaEdit.TextEditor>("Editor").Text = Stacked;
        window.Save();
        window.Close();
    });

    [Fact]
    public void SelectingAroundGoesOutToTheWindow() => TestApp.Run(() =>
    {
        var (window, _) = Open();
        window.PressCanvas(new Point(60, 50));
        window.ReleaseCanvas();
        Assert.Equal("a", Selected(window));

        window.SelectAround();
        Assert.Equal("column", Selected(window));
        window.SelectAround();
        window.SelectAround();
        Assert.Equal("Window", Selected(window));
    });

    [Fact]
    public void TheCaretSelectsWhatItsIn() => TestApp.Run(() =>
    {
        var (window, _) = Open();
        window.Show();
        var editor = window.Get<AvaloniaEdit.TextEditor>("Editor");
        editor.TextArea.Focus();

        editor.CaretOffset = Stacked.IndexOf("\"b\"", StringComparison.Ordinal);
        Assert.Equal("b", Selected(window));
        Assert.Equal(Stacked.IndexOf("\"b\"", StringComparison.Ordinal), editor.CaretOffset);

        editor.CaretOffset = Stacked.IndexOf("spacing", StringComparison.Ordinal);
        Assert.Equal("column", Selected(window));
        window.Close();
    });
}
