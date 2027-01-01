using Avalonia;
using Avalonia.Controls;
using Depot.Designer;
using Depot.Interface;
using Depot.Rendering;

namespace Depot.Tests;

/// <summary>Designing with stacks, boxes, forms, and scrolling pages: where things go, and what they say about it there.</summary>
public sealed class LayoutEditsTests : IDisposable
{
    private const string Settings = """
        <UIScript version="1">
          <Window width="300" height="200"/>
          <Button name="done" x="200" y="160" width="80" height="24" text="Done"/>
          <VStack name="rows" x="20" y="10" width="200" spacing="10">
            <Text name="title" height="20" text="Settings"/>
            <Button name="sound" height="30" text="Sound"/>
          </VStack>
          <Scroll name="page" x="20" y="100" width="150" height="60">
            <Button name="first" x="5" y="10" width="80" height="24"/>
            <VStack name="more" x="5" y="50" width="100">
              <Button name="second" height="24"/>
              <Button name="third" height="24"/>
            </VStack>
          </Scroll>
          <Form name="sign"/>
        </UIScript>
        """;

    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    private static int IndexOf(UIDocument document, string name) =>
        document.Xml!.Children.ToList().FindIndex(element => element["name"] == name);

    private static string? ParentOf(UIDocument document, int element) =>
        document.Xml!.Children[element].Parent is var parent && parent == UIDocument.Root ? null : document.Xml.Children[parent]["name"];

    // How a document would be drawn, by the stand-in, with something on its page revealed.
    private DesignMap Draw(UIDocument document, params string[] reveal)
    {
        RenderRequest request = new() { Document = document.Text, Output = System.IO.Path.Combine(folder.Path, "out.png"), Reveal = reveal };
        DesignMap? map = null;
        TestApp.Run(() => map = new DesignMap(document, new FakeRenderer().RenderAsync(request).Result.Frames!));
        return map!;
    }

    [Theory]
    [InlineData("rows", "Button", "rows", "sound")]
    [InlineData("title", "Button", "rows", "title")]
    [InlineData("page", "Button", "page", "third")]
    [InlineData("second", "Slider", "more", "second")]
    [InlineData("sign", "TextField", "sign", "sign")]
    [InlineData("done", "Button", null, "sign")]
    // A stack holds no pages or forms, so one goes in the nearest thing that does.
    [InlineData("title", "Scroll", null, "sign")]
    [InlineData("second", "Form", "page", "third")]
    [InlineData("second", "Scroll", null, "sign")]
    public void WhatsAddedGoesInOrBesideWhatsSelected(string selected, string added, string? parent, string after)
    {
        var document = UIDocument.Read(Settings);

        var (edited, element) = DesignEdits.Add(document, added, IndexOf(document, selected));

        Assert.Equal(added, edited.Xml!.Children[element].Name);
        Assert.Equal(parent, ParentOf(edited, element));
        Assert.Equal(after, edited.Xml.Children[element - 1]["name"]);
    }

    [Fact]
    public void EverythingInTheLibraryGoesInAColumnARowAPageAndAForm()
    {
        var empty = UIDocument.Read("""
            <UIScript version="1"><Window width="300" height="200"/>
            <VStack name="column" x="0" y="0" width="200"/><HStack name="row" x="0" y="0" width="200"/>
            <Scroll name="page" x="0" y="0" width="200" height="100"/><Form name="form"/></UIScript>
            """);
        foreach (var holder in (string[])["column", "row", "page", "form"])
        {
            foreach (var item in DesignEdits.Library.Concat(DesignEdits.Layout).Select(item => item.Element).Append("Visual"))
            {
                // Reading the result is what checks it: Add throws for what Hudini wouldn't read.
                var (edited, element) = DesignEdits.Add(empty, item, IndexOf(empty, holder));
                Assert.Equal(item, edited.Xml!.Children[element].Name);
            }
        }
    }

    [Fact]
    public void ABoxAddedToAStackGoesAroundIt()
    {
        var document = UIDocument.Read(Settings);

        // The box is written before the outermost stack, since a stack can't hold one, and follows the one selected.
        var (edited, element) = DesignEdits.Add(document, "Box", IndexOf(document, "more"));

        var box = edited.Xml!.Children[element];
        Assert.Equal(("more", "page"), (box["around"], ParentOf(edited, element)));
        Assert.Equal("more", edited.Xml.Children[element + 1]["name"]);
        Assert.Null(box["x"]);
    }

    [Fact]
    public void MovingOutOfAStackKeepsTheDrawnPlace()
    {
        var document = UIDocument.Read(Settings);

        var (edited, element) = DesignEdits.MoveOut(document, IndexOf(document, "sound"), Draw(document));

        // Under the title: 10 + 20 + 10 down, and as wide as the stack.
        var sound = edited.Xml!.Children[element];
        Assert.Null(ParentOf(edited, element));
        Assert.Equal(("20", "40", "200", "30"), (sound["x"], sound["y"], sound["width"], sound["height"]));
        Assert.Equal(Draw(document).BoundsOf(IndexOf(document, "sound")), Draw(edited).BoundsOf(element));
    }

    [Fact]
    public void MovingOutOfAStackOnAScrolledPageKeepsItsPlaceOnThePage()
    {
        var document = UIDocument.Read(Settings);

        var (edited, element) = DesignEdits.MoveOut(document, IndexOf(document, "third"), Draw(document, "third"));

        // 50 + 24 + 8 down the page, however far it's scrolled.
        var third = edited.Xml!.Children[element];
        Assert.Equal(("page", "5", "82"), (ParentOf(edited, element), third["x"], third["y"]));
    }

    [Fact]
    public void MovingOutOfAPageKeepsTheDrawnPlace()
    {
        var document = UIDocument.Read(Settings);

        var (edited, element) = DesignEdits.MoveOut(document, IndexOf(document, "first"), Draw(document));

        var first = edited.Xml!.Children[element];
        Assert.Equal((null, "25", "110"), (ParentOf(edited, element), first["x"], first["y"]));
    }

    [Fact]
    public void WhatHasntBeenDrawnGoesUnderWhatsInTheMiddle()
    {
        var document = UIDocument.Read(Settings);

        var (edited, element) = DesignEdits.MoveOut(document, IndexOf(document, "sound"), map: null);

        Assert.Equal(("110", "168"), (edited.Xml!.Children[element]["x"], edited.Xml.Children[element]["y"]));
    }

    [Fact]
    public void MovingInGivesUpThePlaceAndUndoingItIsMovingOut()
    {
        var document = UIDocument.Read(Settings);
        var done = IndexOf(document, "done");
        // Nothing before it holds anything, so it's the nearest after.
        Assert.Equal(IndexOf(document, "rows"), DesignEdits.HolderBeside(document, done));

        var (edited, element) = DesignEdits.MoveIn(document, done, Draw(document));

        var moved = edited.Xml!.Children[element];
        Assert.Equal(("rows", null, null, "80", "24"), (ParentOf(edited, element), moved["x"], moved["y"], moved["width"], moved["height"]));
        Assert.True(DesignEdits.CanMoveOut(edited, element));
        Assert.False(DesignEdits.CanMoveOut(document, done));
    }

    [Fact]
    public void WhatLeavesAGridForItsStackSaysHowTallItIs()
    {
        // A stack doesn't give a button a height, and its cell did.
        var document = UIDocument.Read("""
            <UIScript version="1"><Window width="300" height="200"/><VStack name="s" x="0" y="0" width="200">
            <Grid name="g" cellWidth="40" cellHeight="30"><Button name="b"/></Grid></VStack></UIScript>
            """);

        // The stand-in gives the grid its cells' size.
        var (edited, element) = DesignEdits.MoveOut(document, IndexOf(document, "b"), Draw(document));

        Assert.Equal(("s", "30", null), (ParentOf(edited, element), edited.Xml!.Children[element]["height"], edited.Xml.Children[element]["x"]));
    }

    [Fact]
    public void InAStackForwardIsLaterWhateverTheKinds()
    {
        var document = UIDocument.Read("""
            <UIScript version="1"><Window width="300" height="200"/><Image name="i" path="i.png"/>
            <VStack name="s" x="0" y="0" width="200"><Visual name="v" image="i"/><Button name="b" height="20"/><HStack name="h"/></VStack></UIScript>
            """);

        var (edited, element) = DesignEdits.BringForward(document, IndexOf(document, "v"));

        Assert.Equal(["b", "v", "h"], edited.Xml!.ChildrenOf(2).Select(child => edited.Xml.Children[child]["name"]));
        Assert.Equal("v", edited.Xml.Children[element]["name"]);
    }

    [Fact]
    public void ACopyHasEverythingInItUnderNewNames()
    {
        var document = UIDocument.Read("""
            <UIScript version="1"><Window width="300" height="200"/>
            <Form name="sign" submit="ok"><VStack name="fields" x="10" y="10" width="200">
            <TextField name="who" height="24"/><Button name="ok" height="24"/></VStack><Box name="back" around="fields"/></Form></UIScript>
            """);

        var (edited, copy) = DesignEdits.Duplicate(document, 1);

        var copied = edited.Xml!.Children.Skip(copy).ToArray();
        Assert.Equal(["sign2", "fields2", "who2", "ok2", "back2"], copied.Select(child => child["name"]));
        Assert.Equal(("ok2", "fields2"), (copied[0]["submit"], copied[4]["around"]));
        Assert.Equal("ok", edited.Xml.Children[1]["submit"]);

        var (stacks, second) = DesignEdits.Duplicate(document, 2);
        Assert.Equal(("18", "18"), (stacks.Xml!.Children[second]["x"], stacks.Xml.Children[second]["y"]));
        Assert.Equal(2, stacks.Xml.ChildrenOf(second).Length);
    }

    [Fact]
    public void ABoxGoesAroundAStackAndBackInOneChange()
    {
        var document = UIDocument.Read(Settings.Replace("""<Form name="sign"/>""", """<Box name="back" x="1" y="2" width="30" height="40"/>""", StringComparison.Ordinal));
        var box = IndexOf(document, "back");

        var around = DesignEdits.SetAttribute(document, box, "around", "rows", map: null);
        Assert.Equal(("rows", null, null), (around.Xml!.Children[box]["around"], around.Xml.Children[box]["x"], around.Xml.Children[box]["height"]));

        // It keeps the place it was drawn at, around the stack.
        var back = DesignEdits.SetAttribute(around, box, "around", null, Draw(around)).Xml!.Children[box];
        Assert.Equal((null, "20", "10", "200", "60"), (back["around"], back["x"], back["y"], back["width"], back["height"]));
    }

    [Fact]
    public void WhatNamesAnElementFollowsItsName()
    {
        var (document, _) = DesignEdits.Add(UIDocument.Read(Settings), "Box", 2);

        var renamed = DesignEdits.SetAttribute(document, IndexOf(document, "rows"), "name", "column", map: null);

        Assert.Equal("column", renamed.Xml!.Children[IndexOf(renamed, "box")]["around"]);
        Assert.Throws<UIScriptException>(() => DesignEdits.SetAttribute(document, IndexOf(document, "rows"), "name", "more", map: null));
    }

    [Fact]
    public void WhatsScrolledAwayIsBroughtIntoViewOnce()
    {
        var document = UIDocument.Read(Settings);
        PageScroll scroll = new();
        var map = Draw(document);
        var third = IndexOf(document, "third");
        Assert.Null(map.BoundsOf(third));

        Assert.False(scroll.Reveal(document, IndexOf(document, "first"), map));
        Assert.False(scroll.Reveal(document, IndexOf(document, "rows"), map));
        Assert.Null(scroll.In(document));

        Assert.True(scroll.Reveal(document, third, map));
        Assert.False(scroll.Reveal(document, third, map));
        Assert.Equal(["third"], scroll.In(document)!);
        Assert.True(Draw(document, "third").IsWhole(third));

        // Once it's gone, depot-render would refuse to reveal it.
        Assert.Null(scroll.In(document.RemoveElement(third)));
    }

    [Fact]
    public void TheWheelScrollsAPageToItsEndsAndNoFurther() => TestApp.Run(() =>
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        window.Open(folder.File("settings.uix", Settings));
        // The page's room is from 130 to 190 on the canvas, and what's on it is 106 tall, or 46 more than that.
        Point onPage = new(40, 150);
        var second = IndexOf(window.Design!, "second");

        Assert.False(window.ScrollPageAt(new Point(250, 60), 20));
        Assert.False(window.ScrollPageAt(onPage, -20));
        Assert.True(window.ScrollPageAt(onPage, 20));
        Assert.Equal(20, renderer.Requests[^1].Scroll!["page"]);
        Assert.Equal(160, window.Map!.BoundsOf(second)!.Y);

        Assert.True(window.ScrollPageAt(onPage, 500));
        Assert.Equal(46, renderer.Requests[^1].Scroll!["page"]);
        Assert.False(window.ScrollPageAt(onPage, 20));

        // It stays there through an edit, and when the page is given another name.
        window.Select(second);
        Assert.True(window.Nudge(0, 1));
        Assert.Equal(46, renderer.Requests[^1].Scroll!["page"]);
        window.Select(IndexOf(window.Design!, "page"));
        Assert.Null(window.Inspector.Commit!("name", "rows2"));
        Assert.Equal(46, renderer.Requests[^1].Scroll!["rows2"]);

        // Choosing what's scrolled away goes to it from there, and the wheel goes on from where that left it.
        window.Select(IndexOf(window.Design!, "first"));
        Assert.Equal(["first"], renderer.Requests[^1].Reveal!);
        Assert.True(window.ScrollPageAt(onPage, 5));
        Assert.Null(renderer.Requests[^1].Reveal);
        Assert.Equal(15, renderer.Requests[^1].Scroll!["rows2"]);
    });

    [Fact]
    public void PressingWhatAPageCutsOffLeavesThePageWhereItIs() => TestApp.Run(() =>
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        window.Open(folder.File("settings.uix", Settings));
        var drawn = renderer.Requests.Count;

        window.PressCanvas(new Point(40, 185));
        window.ReleaseCanvas();

        Assert.Equal(IndexOf(window.Design!, "second"), window.Selection);
        Assert.Equal(drawn, renderer.Requests.Count);
    });

    [Fact]
    public void PageKeysScrollThePageTheSelectionIsOn() => TestApp.Run(() =>
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        window.Open(folder.File("settings.uix", Settings));

        window.Select(IndexOf(window.Design!, "title"));
        Assert.False(window.ScrollSelectedPage(1));
        window.Select(IndexOf(window.Design!, "first"));
        Assert.True(window.ScrollSelectedPage(1));
        Assert.Equal(46, renderer.Requests[^1].Scroll!["page"]);
        window.Select(IndexOf(window.Design!, "page"));
        Assert.True(window.ScrollSelectedPage(-1));
        Assert.Equal(0, renderer.Requests[^1].Scroll!["page"]);
    });

    [Fact]
    public void APageStaysWhereItIsWhileSomethingIsDraggedOrTheTextHasAMistake() => TestApp.Run(() =>
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        window.Open(folder.File("settings.uix", Settings));
        Point onPage = new(40, 150);

        window.PressCanvas(new Point(40, 145));
        Assert.False(window.ScrollPageAt(onPage, 20));
        window.ReleaseCanvas();
        Assert.True(window.ScrollPageAt(onPage, 20));

        // Once the page is taken out, depot-render would refuse to scroll it.
        window.Select(IndexOf(window.Design!, "page"));
        Assert.True(window.DeleteSelection());
        Assert.Null(renderer.Requests[^1].Scroll);
        Assert.False(window.ScrollPageAt(onPage, 20));
    });

    [Fact]
    public void SeveralTurnsOfTheWheelAddUpBeforeAPictureIsDrawn()
    {
        var document = UIDocument.Read(Settings);
        PageScroll scroll = new();
        var page = Draw(document).PageNamed("page")!;

        Assert.True(scroll.By(document, page, 10));
        Assert.True(scroll.By(document, page, 10));

        Assert.Equal(20, scroll.OffsetsIn(document)!["page"]);
        // A depot-render from before pages said how far they go.
        Assert.False(scroll.By(document, page with { Scrolled = null, Scrollable = null }, 10));
    }

    [Fact]
    public void WhatAPageCutsOffIsClickedOnlyWhereItShows()
    {
        var document = UIDocument.Read(Settings);
        var map = Draw(document);
        var second = IndexOf(document, "second");

        // The page's room is from 130 to 190 on the canvas, and the button from 180 to 204.
        Assert.Equal(second, map.ElementAt(40, 185));
        Assert.Equal(map.Window, map.ElementAt(120, 195));
        Assert.Equal(new FrameRect(25, 180, 100, 24), map.BoundsOf(second));
        Assert.False(map.IsWhole(second));
    }

    [Fact]
    public void TheWindowScrollsToWhatsSelectedAndArrowsReorder() => TestApp.Run(() =>
    {
        FakeRenderer renderer = new();
        MainWindow window = new(renderer.RenderAsync);
        Assert.True(window.Open(folder.File("settings.uix", Settings)));
        var third = IndexOf(window.Design!, "third");

        window.Select(third);

        Assert.Equal(["third"], renderer.Requests[^1].Reveal!);
        Assert.NotNull(window.Map!.BoundsOf(third));

        // Sideways means nothing in a column.
        Assert.False(window.Nudge(1, 0));
        Assert.True(window.Nudge(0, -1));
        Assert.Equal(third - 1, window.Selection);
        Assert.Equal("third", window.Design!.Xml!.Children[third - 1]["name"]);

        // A new name doesn't let its page go back to the top.
        Assert.Null(window.Inspector.Commit!("name", "last"));
        Assert.Equal(["last"], renderer.Requests[^1].Reveal!);

        window.PressCanvas(new Point(30, 45));
        window.ReleaseCanvas();
        Assert.Equal("title", window.Design!.Xml!.Children[window.Selection!.Value]["name"]);
    });

    [Fact]
    public void TheOutlineKeepsTheKeyboardThroughSelectingAndEditing() => TestApp.Run(() =>
    {
        MainWindow window = new(new FakeRenderer().RenderAsync);
        window.Open(folder.File("settings.uix", Settings));
        window.Show();
        var outline = window.Get<ListBox>("Outline");
        window.Select(IndexOf(window.Design!, "second"));
        window.UpdateLayout();
        outline.ContainerFromIndex(outline.SelectedIndex)!.Focus();

        window.Select(window.Selection + 1);
        Assert.True(outline.IsKeyboardFocusWithin);

        Assert.True(window.SendBackward());
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.True(outline.ContainerFromIndex(outline.SelectedIndex)!.IsKeyboardFocusWithin);
        // Nothing unsaved, so closing doesn't ask.
        window.Undo();
        window.Close();
    });

    [Fact]
    public void ADrawerAndAShellAreDesignedAsAWindowIs() => TestApp.Run(() =>
    {
        foreach (var root in (string[])["<Drawer width=\"200\" height=\"100\" edge=\"left\"/>", "<Shell width=\"200\" height=\"100\"/>"])
        {
            MainWindow window = new(new FakeRenderer().RenderAsync);
            window.Open(folder.File("root.uix", $"<UIScript version=\"1\">{root}</UIScript>"));
            window.PressCanvas(new Point(200, 50));
            window.ReleaseCanvas();
            window.Select(0);
            window.PressCanvas(new Point(200, 50));
            window.DragCanvas(new Point(220, 50));
            window.ReleaseCanvas();

            Assert.Contains("width=\"220\"", window.Text);
            Assert.True(window.Add("Visual"));
        }
    });

    [Fact]
    public void DeletingInTheTextWithItSelectedIsFine() => TestApp.Run(() =>
    {
        MainWindow window = new(new FakeRenderer().RenderAsync);
        window.Open(folder.File("settings.uix", Settings));
        window.Select(IndexOf(window.Design!, "sign"));

        var editor = window.Get<AvaloniaEdit.TextEditor>("Editor");
        editor.Document.Text = Settings.Replace("""<Form name="sign"/>""", "", StringComparison.Ordinal);

        // The redraw waits for typing to pause, and the menus don't.
        Assert.DoesNotContain("sign", window.Text);
    });
}
