using Depot.Interface;

namespace Depot.Interface.Tests.Interface;

/// <summary>Grids, which hold controls in cells of one size, as Hudini reads them since 2026-12-10.</summary>
public sealed class UIScriptGridTests
{
    private const string Box = """x="0" y="0" width="10" height="10" """;

    // Two columns of 42 with 4 between, and two rows of 30: four cells.
    private const string Open = """<Grid name="tools" x="8" y="26" width="88" height="64" cellWidth="42" cellHeight="30" spacing="4">""";

    private static string Document(string body) => $"""
        <UIScript>
          <Window width="300" height="200"/>
        {body}
        </UIScript>
        """;

    [Fact]
    public void AGridHoldsControlsThatFillItsCells()
    {
        var script = UIScript.Parse(Document($"""{Open}<Button name="road" text="Road"/><Text name="park" text="Park"/></Grid>"""));

        var grid = script.Control("tools")!.Grid!;
        Assert.Equal(["road", "park"], grid.Contents);
        Assert.Equal((42f, 30f, 4f), (grid.CellWidth, grid.CellHeight, grid.Spacing));
        Assert.Equal(new UIFrame(0, 0, 42, 30, null), script.Control("road")!.Frame);
        Assert.Equal("tools", script.Control("park")!.InGrid);
        Assert.Null(script.Control("tools")!.InGrid);
        // The grid comes before its controls, so they're drawn over it.
        Assert.Equal(["tools", "road", "park"], script.Controls.Select(control => control.Name));
    }

    [Fact]
    public void SpacingDefaultsToEight()
    {
        var script = UIScript.Parse(Document("""<Grid name="g" x="0" y="0" width="100" height="40" cellWidth="20" cellHeight="20"/>"""));

        Assert.Equal(UIGridLayout.DefaultSpacing, script.Control("g")!.Grid!.Spacing);
    }

    [Fact]
    public void AGridsControlsAreInItsTab()
    {
        var script = UIScript.Parse(Document($"""
              <ToolbarItem name="cityTab" title="City" tab="city"/>
              <Tab name="city">{Open}<Button name="road" text="Road"/></Grid></Tab>
            """));

        Assert.Equal("city", script.Control("road")!.Tab);
    }

    [Theory]
    [InlineData("x")]
    [InlineData("width")]
    [InlineData("edgeOffsetRight")]
    public void AControlInAGridHasNoPlaceOfItsOwn(string attribute)
    {
        var problem = Assert.Throws<UIScriptException>(
            () => UIScript.Parse(Document($"""{Open}<Button name="road" {attribute}="4"/></Grid>""")));

        Assert.Contains(attribute, problem.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData($"""<Visual name="v" image="img" {Box}/>""")]
    [InlineData("""<Grid name="inner" cellWidth="4" cellHeight="4"/>""")]
    public void AGridHoldsOnlyControlsOtherThanGrids(string inside)
    {
        Assert.Throws<UIScriptException>(
            () => UIScript.Parse(Document($"""<Image name="img" path="i.png"/>{Open}{inside}</Grid>""")));
    }

    [Fact]
    public void AControlInAGridNamesNoPane()
    {
        Assert.Throws<UIScriptException>(() => UIScript.Parse(Document($"""
              <Sidebar name="side" width="80"/><Pane name="p" title="P"/>
              {Open}<Button name="road" pane="p"/></Grid>
            """)));
    }

    [Fact]
    public void AGridHoldsNoMoreControlsThanItsCellsFit()
    {
        var five = string.Concat(Enumerable.Range(1, 5).Select(number => $"""<Button name="b{number}"/>"""));

        var problem = Assert.Throws<UIScriptException>(() => UIScript.Parse(Document($"{Open}{five}</Grid>")));

        Assert.Contains("fit 4", problem.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""<Grid name="g" x="0" y="0" width="100" height="40" cellWidth="20" cellHeight="20"><Item title="Old"/></Grid>""")]
    [InlineData("""<Item title="Old"/>""")]
    public void AnItemSaysItWasRemoved(string body)
    {
        var problem = Assert.Throws<UIScriptException>(() => UIScript.Parse(Document(body)));

        Assert.Contains(UIScript.RetiredOn, problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ItemSizesAreNoLongerRead()
    {
        Assert.Throws<UIScriptException>(
            () => UIScript.Parse(Document("""<Grid name="g" x="0" y="0" width="100" height="40" itemWidth="20" itemHeight="20"/>""")));
    }

    [Theory]
    [InlineData(88, 64, 4)]
    [InlineData(87, 64, 2)]
    [InlineData(41, 64, 0)]
    [InlineData(88, 29, 0)]
    public void CapacityCountsWholeCells(float width, float height, int cells)
    {
        Assert.Equal(cells, new UIGridLayout(42, 30, 4, []).Capacity(width, height));
    }
}
