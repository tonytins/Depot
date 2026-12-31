using Depot.Designer;
using Depot.Interface;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>Dragging frames, and writing what changed into the document.</summary>
public sealed class FrameEditTests
{
    private static readonly FrameRect Box = new(10, 20, 80, 40);

    [Fact]
    public void DraggingTheMiddleMoves() => Assert.Equal(new FrameChange(5, -3, 0, 0), FrameDrag.Change(Box, Handle.None, 5, -3));

    [Fact]
    public void ACornerMovesAndGrowsTogether() =>
        Assert.Equal(new FrameChange(5, 5, -5, -5), FrameDrag.Change(Box, Handle.TopLeft, 5, 5));

    [Fact]
    public void AFrameNeverShrinksBelowAPixel()
    {
        Assert.Equal(1, FrameDrag.Change(Box, Handle.Right, -500, 0).ApplyTo(Box).Width);
        Assert.Equal(1, FrameDrag.Change(Box, Handle.Top, 0, 500).ApplyTo(Box).Height);
    }

    [Fact]
    public void AHandleIsFoundAtItsCentreAndALittleAround()
    {
        Assert.Equal(Handle.BottomRight, FrameDrag.HandleAt(Box, 90, 60, FrameDrag.Handles));
        Assert.Equal(Handle.BottomRight, FrameDrag.HandleAt(Box, 94, 64, FrameDrag.Handles));
        Assert.Equal(Handle.None, FrameDrag.HandleAt(Box, 50, 40, FrameDrag.Handles));
        Assert.Equal(Handle.None, FrameDrag.HandleAt(Box, 10, 20, [Handle.Right]));
    }

    [Fact]
    public void WritesOnlyWhatChangedAndLeavesTheRestAsWritten()
    {
        var document = UIDocument.Read("""
            <UIScript version="1">
              <Window width="200" height="100"/>
              <!-- The one button. -->
              <Button name="ok"   x="10" y="20" width="80" height="40" text="OK"/>
            </UIScript>
            """);

        var moved = FrameEdit.Apply(document, 1, Box, new FrameChange(5, 0, 0, 0));

        Assert.Equal(document.Text.Replace("x=\"10\"", "x=\"15\""), moved.Text);
    }

    [Fact]
    public void ASizeTheDocumentLeavesOutStartsFromTheDrawnSize()
    {
        var document = UIDocument.Read("""<UIScript version="1"><Window width="200" height="100"/><Image name="i" path="i.png"/><Button name="b" x="0" y="0" image="i"/></UIScript>""");

        var grown = FrameEdit.Apply(document, 2, new FrameRect(0, 30, 32, 16), new FrameChange(0, 0, 8, 0));

        Assert.Equal("40", grown.Xml!.Children[2]["width"]);
        Assert.Null(grown.Xml.Children[2]["height"]);
    }

    [Fact]
    public void TheWindowGrowsButDoesntMove()
    {
        var document = UIDocument.Read("""<UIScript version="1"><Window width="200" height="100"/></UIScript>""");

        var grown = FrameEdit.Apply(document, 0, new FrameRect(0, 30, 200, 100), new FrameChange(5, 5, 20, 10));

        Assert.Equal(("220", "110"), (grown.Xml!.Children[0]["width"], grown.Xml.Children[0]["height"]));
        Assert.Equal([Handle.Right, Handle.BottomRight, Handle.Bottom], FrameEdit.HandlesFor(document, 0));
    }

    [Fact]
    public void OnlyFramedElementsMove()
    {
        var document = UIDocument.Read("""<UIScript version="1"><Window width="200" height="100"/><Style name="s"/></UIScript>""");

        Assert.Throws<ArgumentException>(() => FrameEdit.Apply(document, 1, Box, new FrameChange(1, 0, 0, 0)));
        Assert.Empty(FrameEdit.HandlesFor(document, 1));
        Assert.False(FrameEdit.IsFramed("Shelf"));
    }

    [Fact]
    public void AControlInAGridIsPlacedByItsCell()
    {
        var document = UIDocument.Read("""
            <UIScript version="1"><Window width="200" height="100"/>
            <Grid name="g" x="0" y="0" width="100" height="40" cellWidth="20" cellHeight="20"><Button name="b"/></Grid>
            </UIScript>
            """);

        // The window is 0, the grid 1, and its button 2.
        Assert.True(FrameEdit.IsMovable(document, 1));
        Assert.Equal(FrameDrag.Handles, FrameEdit.HandlesFor(document, 1));
        Assert.False(FrameEdit.IsMovable(document, 2));
        Assert.Empty(FrameEdit.HandlesFor(document, 2));
        Assert.Throws<ArgumentException>(() => FrameEdit.Apply(document, 2, Box, new FrameChange(1, 0, 0, 0)));
    }

    // A change to one button in a 200 by 100 window, as the attributes it leaves the button with.
    private static UIDocument Changed(string place, FrameChange change)
    {
        var document = UIDocument.Read($"""<UIScript version="1"><Window width="200" height="100"/><Button name="b" x="10" y="20" width="80" height="40" {place}/></UIScript>""");
        return FrameEdit.Apply(document, 1, Box, change);
    }

    [Theory]
    // Moved right by 5 and down by 3.
    [InlineData("edgeOffsetRight=\"30\"", 5, 0, "edgeOffsetRight", "25")]
    [InlineData("edgeOffsetLeft=\"30\"", 5, 0, "edgeOffsetLeft", "35")]
    [InlineData("edgeOffsetBottom=\"30\"", 5, 0, "edgeOffsetBottom", "27")]
    [InlineData("centerOffsetX=\"-4\"", 5, 0, "centerOffsetX", "1")]
    // Its right edge dragged out by 6: what's held to the right follows the edge, and a centre moves half as far.
    [InlineData("edgeOffsetRight=\"30\"", 0, 6, "edgeOffsetRight", "24")]
    [InlineData("edgeOffsetLeft=\"30\"", 0, 6, "edgeOffsetLeft", "30")]
    [InlineData("centerOffsetX=\"0\"", 0, 6, "centerOffsetX", "3")]
    public void AnOffsetIsChangedSinceItTakesThePositionsPlace(string place, float moved, float grown, string attribute, string expected)
    {
        var button = Changed(place, new FrameChange(moved, moved == 0 ? 0 : 3, grown, 0)).Xml!.Children[1];

        Assert.Equal(expected, button[attribute]);
        // The position is kept in step, for readers from before offsets.
        Assert.Equal(moved == 0 ? "10" : "15", button["x"]);
        Assert.Equal(grown == 0 ? "80" : "86", button["width"]);
    }

    [Fact]
    public void WhatsStretchedMovesBothEdges()
    {
        var button = Changed("edgeOffsetLeft=\"10\" edgeOffsetRight=\"110\"", new FrameChange(5, 0, 0, 0)).Xml!.Children[1];

        Assert.Equal(("15", "105"), (button["edgeOffsetLeft"], button["edgeOffsetRight"]));
    }

    [Fact]
    public void AStackGrowsOnlyAcrossAndWhatsInItOnlyGrows()
    {
        var document = UIDocument.Read("""
            <UIScript version="1"><Window width="200" height="100"/>
            <VStack name="s" x="10" y="20" width="80"><Button name="b" height="40"/><HStack name="gap"/></VStack>
            </UIScript>
            """);

        Assert.Equal([Handle.Right, Handle.Left], FrameEdit.HandlesFor(document, 1));
        Assert.Equal([Handle.Right, Handle.BottomRight, Handle.Bottom], FrameEdit.HandlesFor(document, 2));
        Assert.Equal([Handle.Right], FrameEdit.HandlesFor(document, 3));
        Assert.True(FrameEdit.IsMovable(document, 1));
        Assert.False(FrameEdit.IsMovable(document, 2));

        Assert.Null(FrameEdit.Apply(document, 1, Box, new FrameChange(1, 1, 5, 5)).Xml!.Children[1]["height"]);
        // Its width was the stack's, so it grows from what was drawn.
        var button = FrameEdit.Apply(document, 2, Box, new FrameChange(3, 3, 5, 0)).Xml!.Children[2];
        Assert.Equal((null, null, "85", "40"), (button["x"], button["y"], button["width"], button["height"]));
    }
}
