using Depot.Designer;
using Depot.Interface;

namespace Depot.Tests;

/// <summary>Adding, copying, and restacking, inside Hudini's subset.</summary>
public sealed class DesignEditsTests
{
    private static UIDocument Window(string body = "") =>
        UIDocument.Read($"""<UIScript version="1"><Window width="200" height="100"/>{body}</UIScript>""");

    [Fact]
    public void TheLibraryOffersOnlyWhatHudiniDraws()
    {
        Assert.Equal(UIScriptSchema.Controls, DesignEdits.Library.Select(control => control.Element));
        Assert.Equal(UIScriptSchema.Layout, DesignEdits.Layout.Select(item => item.Element));
        Assert.DoesNotContain(DesignEdits.Parts, part => UIScriptSchema.NotDesigned.Contains(part.Element));
    }

    [Fact]
    public void AControlIsAddedCentredAndNamedAfterItsKind()
    {
        var (document, element) = DesignEdits.Add(Window(), "Button");

        var added = document.Xml!.Children[element];
        Assert.Equal(("Button", "button", "60", "38"), (added.Name, added["name"], added["x"], added["y"]));
        Assert.Equal("Button", added["text"]);
    }

    [Fact]
    public void ASecondGoesUnderTheFirstAndIsNumbered()
    {
        var (once, _) = DesignEdits.Add(Window(), "Button");
        var (twice, element) = DesignEdits.Add(once, "Button");

        var added = twice.Xml!.Children[element];
        Assert.Equal(("button2", "60", "70"), (added["name"], added["x"], added["y"]));
    }

    [Fact]
    public void WhatsAddedCoversNothingWhileTheresRoom()
    {
        var document = UIDocument.Read("""<UIScript version="1"><Window width="320" height="240"/></UIScript>""");
        List<(float Top, float Bottom)> rows = [];
        foreach (var element in (string[])["Text", "VStack", "Button", "Slider", "Checkbox", "Button"])
        {
            (document, var added) = DesignEdits.Add(document, element);
            var control = document.Xml!.Children[added];
            var top = float.Parse(control["y"]!, System.Globalization.CultureInfo.InvariantCulture);
            // An empty stack has no height to say.
            rows.Add((top, top + float.Parse(control["height"] ?? "24", System.Globalization.CultureInfo.InvariantCulture)));
        }

        rows.Sort();
        Assert.InRange(rows[0].Top, 0, 240);
        Assert.InRange(rows[^1].Bottom, 0, 240);
        Assert.All(rows.Zip(rows.Skip(1)), pair => Assert.True(pair.First.Bottom < pair.Second.Top));
    }

    [Theory]
    // On a backdrop it's in the middle, and what's in another tab isn't in its way.
    [InlineData("""<Box name="card" x="50" y="30" width="100" height="34"/>""", null, "60", "38")]
    [InlineData("""<ToolbarItem name="i" title="A" tab="a"/><ToolbarItem name="j" title="C" tab="c"/><Tab name="a"><Button name="b" x="60" y="38" width="80" height="24" text="B"/></Tab><Tab name="c"/>""", "c", "60", "38")]
    // With no room under or over what's there, it's set off.
    [InlineData("""<List name="list" x="60" y="38" width="80" height="60"/><Text name="top" x="0" y="0" width="200" height="30" text="T"/>""", null, "68", "46")]
    public void WhatsAddedGoesByWhatsInTheWay(string body, string? selected, string x, string y)
    {
        var document = Window(body);
        int? holder = selected is null ? null : document.Xml!.Children.ToList().FindIndex(each => each["name"] == selected);

        var (edited, element) = DesignEdits.Add(document, "Button", holder);

        Assert.Equal((x, y), (edited.Xml!.Children[element]["x"], edited.Xml.Children[element]["y"]));
    }

    [Fact]
    public void APictureAddsItsImageAmongTheResources()
    {
        var (document, element) = DesignEdits.Add(Window("""<Style name="s"/><Button name="b" x="0" y="0" width="1" height="1"/>"""), "Visual");

        var names = document.Xml!.Children.Select(child => child.Name).ToArray();
        Assert.Equal(["Window", "Style", "Image", "Button", "Visual"], names);
        Assert.Equal("picture", document.Xml.Children[element]["image"]);
    }

    [Fact]
    public void ASecondTitleFieldIsRefusedWithHudinisReason()
    {
        var (once, _) = DesignEdits.Add(Window(), "TitleField");

        Assert.Throws<UIScriptException>(() => DesignEdits.Add(once, "TitleField"));
    }

    [Fact]
    public void WhatTheLibraryDoesntHaveIsRefused() =>
        Assert.Throws<ArgumentException>(() => DesignEdits.Add(Window(), "Shelf"));

    [Fact]
    public void AGridStartsWithPlaceholderButtons()
    {
        var (document, element) = DesignEdits.Add(Window(), "Grid");

        var xml = document.Xml!;
        var grid = xml.Children[element];
        Assert.Equal(("grid", "64", "32"), (grid["name"], grid["cellWidth"], grid["cellHeight"]));
        Assert.Equal(
            [("Button", "button", "Button 1"), ("Button", "button2", "Button 2"), ("Button", "button3", "Button 3")],
            xml.ChildrenOf(element).Select(child => (xml.Children[child].Name, xml.Children[child]["name"], xml.Children[child]["text"])));
        Assert.Equal(DesignEdits.NewGridControls, document.Script!.Control("grid")!.Grid!.Contents.Count);
    }

    private const string Tools = """
        <Grid name="tools" x="0" y="0" width="100" height="40" cellWidth="20" cellHeight="20" spacing="0">
          <Button name="road" text="Road"/>
          <Button name="park" text="Park"/>
        </Grid>
        """;

    [Fact]
    public void AButtonIsAddedAfterTheSelectedControlOrAtTheGridsEnd()
    {
        // The window is 0, the grid 1, road 2, and park 3.
        var (afterRoad, added) = DesignEdits.Add(Window(Tools), "Button", 2);
        Assert.Equal(3, added);
        Assert.Equal(("button", "Button 3"), (afterRoad.Xml!.Children[added]["name"], afterRoad.Xml.Children[added]["text"]));
        Assert.Equal([2, 3, 4], afterRoad.Xml.ChildrenOf(1));
        Assert.Equal("tools", afterRoad.Script!.Control("button")!.InGrid);

        var (atEnd, last) = DesignEdits.Add(Window(Tools), "Button", 1);
        Assert.Equal(4, last);
        Assert.Equal("button", atEnd.Xml!.Children[last]["name"]);
    }

    [Fact]
    public void WhatAGridCantHoldGoesBesideIt()
    {
        var (document, element) = DesignEdits.Add(Window(Tools), "Grid", 2);

        Assert.Equal(UIDocument.Root, document.Xml!.Children[element].Parent);
        Assert.NotNull(document.Xml.Children[element]["x"]);
    }

    [Fact]
    public void AFullGridTakesNoMore()
    {
        // Five cells across and two down; it holds two, so eight more fill it.
        var document = Window(Tools);
        for (var more = 0; more < 8; more++)
            (document, _) = DesignEdits.Add(document, "Button", 1);

        Assert.Throws<UIScriptException>(() => DesignEdits.Add(document, "Button", 1));
    }

    [Fact]
    public void AControlInAGridIsCopiedIntoTheNextCell()
    {
        var (copied, element) = DesignEdits.Duplicate(Window(Tools), 3);

        var copy = copied.Xml!.Children[element];
        Assert.Equal((4, "park2", "Park"), (element, copy["name"], copy["text"]));
        Assert.Equal(1, copy.Parent);
        Assert.Null(copy["x"]);
    }

    [Fact]
    public void AControlMovesAmongItsGridsCells()
    {
        var (later, element) = DesignEdits.BringForward(Window(Tools), 2);
        Assert.Equal(3, element);
        Assert.Equal(["park", "road"], later.Script!.Control("tools")!.Grid!.Contents);

        // The last control stays last, rather than leaving its grid.
        var (unmoved, same) = DesignEdits.BringForward(later, 3);
        Assert.Equal((later.Text, 3), (unmoved.Text, same));

        var (earlier, back) = DesignEdits.SendBackward(later, 3);
        Assert.Equal(2, back);
        Assert.Equal(["road", "park"], earlier.Script!.Control("tools")!.Grid!.Contents);
    }

    [Fact]
    public void ACopyIsSetOffWithANewName()
    {
        var document = Window("""<Button name="ok2" x="10" y="10" width="40" height="20" text="OK"/>""");

        var (copied, element) = DesignEdits.Duplicate(document, 1);

        var copy = copied.Xml!.Children[element];
        Assert.Equal(("ok", "18", "18", "OK"), (copy["name"], copy["x"], copy["y"], copy["text"]));
        Assert.Throws<ArgumentException>(() => DesignEdits.Duplicate(document, 0));
    }

    [Fact]
    public void RestackingPassesOverWhatIsntDrawn()
    {
        var document = Window("""<Button name="a" x="0" y="0" width="1" height="1"/><Style name="s"/><Button name="b" x="0" y="0" width="1" height="1"/>""");

        var (forward, element) = DesignEdits.BringForward(document, 1);

        Assert.Equal(["Window", "Style", "Button", "Button"], forward.Xml!.Children.Select(child => child.Name));
        Assert.Equal("a", forward.Xml.Children[element]["name"]);
        Assert.Same(forward, DesignEdits.BringForward(forward, element).Document);
    }
}
