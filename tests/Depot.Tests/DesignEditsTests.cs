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
        Assert.Equal(HudiniSubset.Controls, DesignEdits.Library.Select(control => control.Element));
        Assert.DoesNotContain(DesignEdits.Parts, part => HudiniSubset.ElementsOutside.Contains(part.Element));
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
    public void ASecondIsSetOffAndNumbered()
    {
        var (once, _) = DesignEdits.Add(Window(), "Button");
        var (twice, element) = DesignEdits.Add(once, "Button");

        var added = twice.Xml!.Children[element];
        Assert.Equal(("button2", "68", "46"), (added["name"], added["x"], added["y"]));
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
    public void AGridStartsWithPlaceholderItems()
    {
        var (document, element) = DesignEdits.Add(Window(), "Grid");

        var xml = document.Xml!;
        var grid = xml.Children[element];
        Assert.Equal(("grid", "64", "32"), (grid["name"], grid["itemWidth"], grid["itemHeight"]));
        Assert.Equal(
            [("item", "Item 1"), ("item2", "Item 2"), ("item3", "Item 3")],
            xml.ChildrenOf(element).Select(item => (xml.Children[item]["name"], xml.Children[item]["title"])));
        Assert.Equal(DesignEdits.NewGridItems, document.Script!.Controls.Single(control => control.Name == "grid").Grid!.Items.Count);
    }

    private const string Tools = """
        <Grid name="tools" x="0" y="0" width="100" height="40" itemWidth="20" itemHeight="20">
          <Item name="road" title="Road"/>
          <Item title="Park"/>
        </Grid>
        """;

    [Fact]
    public void AnItemIsAddedAfterTheSelectedItemOrAtTheGridsEnd()
    {
        // The window is 0, the grid 1, road 2, and the unnamed item 3.
        var (afterRoad, added) = DesignEdits.AddItem(Window(Tools), 2);
        Assert.Equal(3, added);
        Assert.Equal(("item", "Item 3"), (afterRoad.Xml!.Children[added]["name"], afterRoad.Xml.Children[added]["title"]));
        Assert.Equal([2, 3, 4], afterRoad.Xml.ChildrenOf(1));

        var (atEnd, last) = DesignEdits.AddItem(Window(Tools), 1);
        Assert.Equal(4, last);
        Assert.Equal("item", atEnd.Xml!.Children[last]["name"]);
    }

    [Fact]
    public void OnlyAGridOrItsItemTakesAnItem() =>
        Assert.Throws<ArgumentException>(() => DesignEdits.AddItem(Window(Tools), 0));

    [Fact]
    public void AnItemWithoutANameIsCopiedAsItIs()
    {
        var (copied, element) = DesignEdits.Duplicate(Window(Tools), 3);

        var copy = copied.Xml!.Children[element];
        Assert.Equal((4, "Item", (string?)null, "Park"), (element, copy.Name, copy["name"], copy["title"]));
        Assert.Equal(1, copy.Parent);
    }

    [Fact]
    public void AnItemMovesAmongItsGridsItems()
    {
        var (later, element) = DesignEdits.BringForward(Window(Tools), 2);
        Assert.Equal(3, element);
        Assert.Equal(["Park", "Road"], later.Script!.Controls[0].Grid!.Items.Select(item => item.Title!.Value));

        // The last item stays last, rather than leaving its grid.
        var (unmoved, same) = DesignEdits.BringForward(later, 3);
        Assert.Equal((later.Text, 3), (unmoved.Text, same));

        var (earlier, back) = DesignEdits.SendBackward(later, 3);
        Assert.Equal(2, back);
        Assert.Equal(["Road", "Park"], earlier.Script!.Controls[0].Grid!.Items.Select(item => item.Title!.Value));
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
