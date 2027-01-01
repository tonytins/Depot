using Depot.Designer;
using Depot.Interface;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>Finding elements on the canvas from depot-render's frames, by name.</summary>
public sealed class DesignMapTests
{
    private static readonly UIDocument Document = UIDocument.Read("""
        <UIScript version="1">
          <Window width="200" height="100"/>
          <Style name="s"/>
          <Image name="art" path="art.png"/>
          <Visual name="art" image="art" x="0" y="0" width="200" height="100"/>
          <Button name="back" x="10" y="10" width="80" height="40"/>
          <Button name="front" x="50" y="20" width="80" height="40"/>
        </UIScript>
        """);

    private static FrameMap Frames(params FrameElement[] elements) =>
        new("window", 200, 130, new FrameRect(0, 30, 200, 100), elements, [], [], [], []);

    private static readonly FrameMap Drawn = Frames(
        new("art", "Visual", new FrameRect(0, 30, 200, 100), false),
        new("back", "Button", new FrameRect(10, 40, 80, 40), false),
        new("front", "Button", new FrameRect(50, 50, 80, 40), false));

    [Fact]
    public void FindsTheFrontmostElementAtAPoint()
    {
        DesignMap map = new(Document, Drawn);

        Assert.Equal(5, map.ElementAt(60, 60));   // front, drawn over back
        Assert.Equal(4, map.ElementAt(15, 45));   // back alone
        Assert.Equal(3, map.ElementAt(150, 120)); // the visual behind them
    }

    private static readonly UIDocument Tools = UIDocument.Read("""
        <UIScript version="1">
          <Window width="200" height="100"/>
          <Grid name="tools" x="10" y="10" width="88" height="64" cellWidth="42" cellHeight="30" spacing="4">
            <Button name="road" text="Road"/>
            <Button name="park" text="Park"/>
          </Grid>
        </UIScript>
        """);

    // Hudini's cells for the grid's two buttons, which come after it.
    private static readonly FrameElement[] ToolsDrawn =
    [
        new("tools", "Grid", new FrameRect(10, 40, 88, 64), false),
        new("road", "Button", new FrameRect(10, 40, 42, 30), false),
        new("park", "Button", new FrameRect(56, 40, 42, 30), false),
    ];

    [Fact]
    public void AClickOnAGridsControlPicksItAndBetweenThemTheGrid()
    {
        DesignMap map = new(Tools, Frames(ToolsDrawn));

        Assert.Equal(2, map.ElementAt(20, 50));   // road
        Assert.Equal(3, map.ElementAt(60, 50));   // park
        Assert.Equal(1, map.ElementAt(54, 50));   // between them
        Assert.Equal(1, map.ElementAt(20, 90));   // below them
        Assert.Equal(new FrameRect(56, 40, 42, 30), map.BoundsOf(3));
    }

    [Fact]
    public void WhatRepeatsIsPickedByAnyOfItsRowsAndOutlinedAroundThemAll()
    {
        var list = UIDocument.Read("""
            <UIScript version="1">
              <Window width="200" height="100"/>
              <VStack name="list" x="10" y="0" width="100"><Instance name="saves" scene="save.uix" repeats="true"/></VStack>
            </UIScript>
            """);
        FrameRect whole = new(10, 30, 100, 70);
        DesignMap map = new(list, Frames(
            new("list", "VStack", whole, false),
            new("saves", "Instance", whole, false, Rows: [new(10, 30, 100, 30), new(10, 70, 100, 30)])));

        Assert.Equal(2, map.ElementAt(50, 40));
        Assert.Equal(2, map.ElementAt(50, 80));
        Assert.Equal(1, map.ElementAt(50, 65));   // between the rows
        Assert.Equal(whole, map.BoundsOf(2));
    }

    [Fact]
    public void AHiddenGridsControlsArentOnTheCanvas()
    {
        // depot-render marks a hidden grid's controls hidden too.
        DesignMap map = new(Tools, Frames([.. ToolsDrawn.Select(element => element with { Hidden = true })]));

        Assert.Null(map.BoundsOf(2));
        Assert.Equal(0, map.ElementAt(20, 50));
    }

    [Fact]
    public void TheWindowIsAnywhereElseOnThePictureAndNothingIsOffIt()
    {
        DesignMap map = new(Document, Frames());

        Assert.Equal(0, map.Window);
        Assert.Equal(0, map.ElementAt(5, 5));     // the title bar
        Assert.Null(map.ElementAt(250, 50));
        Assert.Equal(new FrameRect(0, 30, 200, 100), map.BoundsOf(0));
    }

    [Fact]
    public void ElementsAreMatchedByKindAndName()
    {
        // The image and the visual share a name; only the visual is drawn. A frame for an element the document
        // no longer has, from a picture drawn before an edit, finds nothing.
        DesignMap map = new(Document, Frames(
            new("art", "Visual", new FrameRect(0, 30, 200, 100), false),
            new("gone", "Button", new FrameRect(0, 30, 10, 10), false)));

        Assert.Null(map.BoundsOf(2));
        Assert.Equal(new FrameRect(0, 30, 200, 100), map.BoundsOf(3));
        Assert.Equal(3, map.ElementAt(5, 35));
        Assert.Null(map.BoundsOf(1)); // a style isn't drawn
    }

    [Fact]
    public void HiddenElementsCantBeFound()
    {
        DesignMap map = new(Document, Frames(new FrameElement("front", "Button", new FrameRect(50, 50, 80, 40), true)));

        Assert.Null(map.BoundsOf(5));
        Assert.Equal(0, map.ElementAt(60, 60));
    }

    [Fact]
    public void OnlyADocumentHudiniReadsIsMapped() =>
        Assert.Throws<ArgumentException>(() => new DesignMap(UIDocument.Read("<UIScript><Menu/></UIScript>"), Frames()));
}
