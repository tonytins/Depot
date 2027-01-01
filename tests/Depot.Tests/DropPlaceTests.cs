using Depot.Designer;
using Depot.Interface;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>Where something dragged over the canvas would go, and that it goes there.</summary>
public sealed class DropPlaceTests : IDisposable
{
    // With the stand-in's 30-pixel title bar: a is at (20, 40), 100 by 20, b at (20, 70), the row at (150, 40) with c
    // and d 45 wide and 10 apart, the grid's cells 40 by 20 from (20, 120), and the page at (150, 100), 100 by 50.
    private const string Layout = """
        <UIScript version="1">
          <Window width="300" height="200"/>
          <VStack name="column" x="20" y="10" width="100" spacing="10">
            <Button name="a" height="20"/>
            <Button name="b" height="20"/>
          </VStack>
          <HStack name="row" x="150" y="10" width="100" spacing="10">
            <Button name="c" height="20"/>
            <Button name="d" height="20"/>
          </HStack>
          <Grid name="grid" x="20" y="90" width="90" height="70" cellWidth="40" cellHeight="20" spacing="10">
            <Button name="e"/>
            <Button name="f"/>
            <Button name="g"/>
          </Grid>
          <Scroll name="page" x="150" y="70" width="100" height="50">
            <Button name="top" x="5" y="5" width="60" height="20"/>
            <Button name="low" x="5" y="80" width="60" height="20"/>
          </Scroll>
          <Button name="free" x="20" y="170" width="60" height="20"/>
        </UIScript>
        """;

    private readonly TemporaryFolder folder = new();
    private readonly UIDocument document = UIDocument.Read(Layout);

    public void Dispose() => folder.Dispose();

    private static int IndexOf(UIDocument document, string name) =>
        document.Xml!.Children.ToList().FindIndex(element => element["name"] == name);

    private static string[] NamesIn(UIDocument document, string name) =>
        [.. document.Xml!.ChildrenOf(IndexOf(document, name)).Select(each => document.Xml.Children[each]["name"]!)];

    private DesignMap Draw(params string[] reveal)
    {
        RenderRequest request = new() { Document = document.Text, Output = Path.Combine(folder.Path, "out.png"), Reveal = reveal };
        DesignMap? map = null;
        TestApp.Run(() => map = new DesignMap(document, new FakeRenderer().RenderAsync(request).Result.Frames!));
        return map!;
    }

    [Theory]
    [InlineData(60, 45, "column", 0)] // the top half of a
    [InlineData(60, 55, "column", 1)]
    [InlineData(60, 85, "column", 2)] // past the middle of the last
    [InlineData(155, 50, "row", 0)]
    [InlineData(199, 50, "row", 1)]
    [InlineData(245, 50, "row", 2)]
    [InlineData(25, 130, "grid", 0)]
    [InlineData(100, 130, "grid", 2)] // the end of the first row
    [InlineData(25, 160, "grid", 2)]
    [InlineData(90, 160, "grid", 3)]
    public void SomethingGoesBetweenTheTwoItsOver(float x, float y, string parent, int index)
    {
        var map = Draw();

        var place = DropPlace.ForNew(document, map, x, y, DesignEdits.Part("Button"))!;

        Assert.Equal((DropKind.Among, IndexOf(document, parent), index), (place.Kind, place.Parent, place.Index));
        Assert.Equal(map.BoundsOf(place.Parent), place.Holder);

        var (edited, added) = DesignEdits.AddAt(document, DesignEdits.Part("Button"), place, map, null);
        Assert.Null(edited.Problem);
        Assert.Equal(index, Array.IndexOf(NamesIn(edited, parent), edited.Xml!.Children[added]["name"]));
    }

    [Fact]
    public void TheLineIsInTheMiddleOfTheGap()
    {
        var line = DropPlace.ForNew(document, Draw(), 60, 60, DesignEdits.Part("Button"))!.Line;

        Assert.Equal((20, 65, 100), (line.X, line.Y + (line.Height / 2), line.Width));
    }

    [Fact]
    public void AnywhereElseItGoesWhereItsLetGoOf()
    {
        var map = Draw();
        var place = DropPlace.ForNew(document, map, 200, 180, DesignEdits.Part("Slider"))!;
        Assert.Equal((DropKind.At, UIDocument.Root), (place.Kind, place.Parent));

        var (edited, added) = DesignEdits.AddAt(document, DesignEdits.Part("Slider"), place, map, null);

        // Under the title bar, which isn't part of what x and y count from.
        Assert.Equal(("200", "150"), (edited.Xml!.Children[added]["x"], edited.Xml.Children[added]["y"]));
        Assert.Null(DropPlace.ForNew(document, map, 200, 10, DesignEdits.Part("Slider"))); // the title bar
        Assert.Null(DropPlace.ForNew(document, map, 400, 100, DesignEdits.Part("Slider")));
    }

    [Fact]
    public void OnAScrolledPageItGoesWhereItsSeen()
    {
        // Showing low scrolls the page by 50, so what's at its top is 50 down.
        var map = Draw("low");
        var place = DropPlace.ForNew(document, map, 240, 105, DesignEdits.Part("Checkbox"))!;
        Assert.Equal((DropKind.At, IndexOf(document, "page")), (place.Kind, place.Parent));

        var (edited, added) = DesignEdits.AddAt(document, DesignEdits.Part("Checkbox"), place, map, null);

        Assert.Contains(edited.Xml!.Children[added]["name"], NamesIn(edited, "page"));
        Assert.Equal(("90", "55"), (edited.Xml.Children[added]["x"], edited.Xml.Children[added]["y"]));
    }

    [Fact]
    public void ABoxGoesAroundAStackAndAVisualBringsItsImage()
    {
        var map = Draw();
        var around = DropPlace.ForNew(document, map, 60, 50, DesignEdits.Part("Box"))!;
        Assert.Equal((DropKind.Around, IndexOf(document, "column")), (around.Kind, around.Parent));
        var (boxed, box) = DesignEdits.AddAt(document, DesignEdits.Part("Box"), around, map, null);
        Assert.Equal("column", boxed.Xml!.Children[box]["around"]);

        var (pictured, visual) = DesignEdits.AddAt(document, DesignEdits.Part("Visual"), DropPlace.ForNew(document, map, 200, 180, DesignEdits.Part("Visual"))!, map, null);
        Assert.Null(pictured.Problem);
        Assert.Equal("Visual", pictured.Xml!.Children[visual].Name);
        Assert.Contains(pictured.Xml.Children, each => each.Name == "Image");
    }

    [Theory]
    [InlineData("a", 60, 85, "column", "b,a")]
    [InlineData("b", 60, 45, "column", "b,a")]
    [InlineData("a", 199, 50, "row", "c,a,d")]
    [InlineData("free", 60, 60, "column", "a,free,b")]
    [InlineData("g", 25, 130, "grid", "g,e,f")]
    public void WhatsMovedGoesWhereTheLineIs(string moved, float x, float y, string into, string names)
    {
        var map = Draw();
        var place = DropPlace.ForMove(document, map, x, y, IndexOf(document, moved))!;

        var (edited, element) = DesignEdits.MoveTo(document, IndexOf(document, moved), place, map);

        Assert.Null(edited.Problem);
        Assert.Equal(names.Split(','), NamesIn(edited, into));
        Assert.Equal(moved, edited.Xml!.Children[element]["name"]);
        Assert.Null(edited.Xml.Children[element]["x"]);
    }

    [Theory]
    [InlineData(45)]
    [InlineData(55)]
    public void LettingGoWhereItIsChangesNothing(float y)
    {
        var map = Draw();
        var a = IndexOf(document, "a");

        var (edited, element) = DesignEdits.MoveTo(document, a, DropPlace.ForMove(document, map, 60, y, a)!, map);

        Assert.Equal((document.Text, a), (edited.Text, element));
    }

    [Fact]
    public void NothingGoesInsideItself()
    {
        Assert.Null(DropPlace.ForMove(document, Draw(), 60, 60, IndexOf(document, "column")));
    }
}
