using Avalonia.Controls;
using Depot.Designer;
using Depot.Interface;
using Depot.Parts;

namespace Depot.Tests;

/// <summary>The pictures of elements, the outline's rows, and what the inspector offers for them.</summary>
public sealed class PartsTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose() => folder.Dispose();

    [Fact]
    public void EverythingThatCanBeAddedOrStartedHasAPicture() => TestApp.Run(() =>
    {
        string[] offered =
        [
            .. DesignEdits.Library.Select(each => each.Element), .. DesignEdits.Layout.Select(each => each.Element),
            .. DesignEdits.Parts.Select(each => each.Element), .. UIScriptSchema.Roots,
        ];

        Assert.Equal([], offered.Except(PartPicture.Kinds));
        Assert.Equal([], AddTray.Elements.Except(offered));
    });

    [Fact]
    public void AnEmptyStackInAStackIsListedAsTheRoomItTakes()
    {
        var xml = UIDocument.Read("""
            <UIScript version="1">
              <Window width="300" height="200"/>
              <HStack name="row" x="0" y="0" width="100">
                <HStack name="gap"/>
                <VStack name="full"><Button name="ok" height="20"/></VStack>
              </HStack>
              <VStack name="empty" x="0" y="50" width="100"/>
            </UIScript>
            """).Xml!;

        Assert.Equal(["Window", "HStack", PartPicture.Space, "VStack", "Button", "VStack"],
            Enumerable.Range(0, xml.Children.Count).Select(element => OutlineRow.KindOf(xml, element)));
        Assert.Equal(("gap", 1), (OutlineRow.For(xml, 2).Name, OutlineRow.For(xml, 2).Depth));
        Assert.Null(OutlineRow.For(xml, 0).Note);
    }

    [Theory]
    [InlineData("edgeOffsetLeft", "Edge offset left")]
    [InlineData("x", "X")]
    [InlineData("text", "Text")]
    public void AnAttributesLabelIsItsNameInWords(string attribute, string label) => Assert.Equal(label, InspectorPanel.LabelFor(attribute));

    [Fact]
    public void TheInspectorMovesWhatAStackPlaces() => TestApp.Run(() =>
    {
        MainWindow window = new(new FakeRenderer().RenderAsync);
        window.Open(folder.File("stack.uix", """
            <UIScript version="1">
              <Window width="300" height="200"/>
              <VStack name="column" x="0" y="0" width="100">
                <Button name="a" height="20"/>
                <Button name="b" height="20"/>
              </VStack>
            </UIScript>
            """));
        window.Select(2);
        Assert.Equal((false, true), (window.Inspector.EarlierButton.IsEnabled, window.Inspector.LaterButton.IsEnabled));

        window.Inspector.LaterButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));

        Assert.Equal(3, window.Selection);
        Assert.Equal("a", window.Design!.Xml!.Children[3]["name"]);
        Assert.Equal((true, false), (window.Inspector.EarlierButton.IsEnabled, window.Inspector.LaterButton.IsEnabled));
    });

    [Fact]
    public void AReferenceIsChosenFromWhatTheDocumentHas() => TestApp.Run(() =>
    {
        MainWindow window = new(new FakeRenderer().RenderAsync);
        window.Open(folder.File("words.uix", """
            <UIScript version="1">
              <Window width="300" height="200"/>
              <String name="yes" table="1" index="1"/>
              <String name="no" table="1" index="2"/>
              <Button name="answer" x="0" y="0" width="60" height="20" string="yes"/>
            </UIScript>
            """));
        window.Select(3);

        var strings = Assert.IsType<ComboBox>(window.Inspector.Fields["string"].Editor);
        strings.SelectedItem = strings.Items.Single(item => $"{(item as ContentControl)?.Content ?? item}" == "no");

        Assert.Contains("string=\"no\"", window.Text);
    });

    [Fact]
    public void AStyleHudiniHasReadyIsOfferedAndShown() => TestApp.Run(() =>
    {
        MainWindow window = new(new FakeRenderer().RenderAsync);
        window.Open(folder.File("styles.uix", """
            <UIScript version="1">
              <Window width="300" height="200"/>
              <Style name="mine" textColor="text"/>
              <Button name="ok" x="0" y="0" width="60" height="20" style="primary"/>
            </UIScript>
            """));
        window.Select(2);

        var styles = Assert.IsType<ComboBox>(window.Inspector.Fields["style"].Editor);
        Assert.Equal("primary", styles.SelectedItem);
        Assert.Equal(["mine", .. Interface.UIScript.ReadyMadeStyles], styles.Items.Skip(1));
    });

    [Fact]
    public void ASmallestWidthComesAndGoesWithASmallestHeight()
    {
        // Hudini takes both or neither, so setting one alone could never work.
        var document = UIDocument.Read("<UIScript version=\"1\"><Shell width=\"800\" height=\"450\"/></UIScript>");

        var set = DesignEdits.SetAttribute(document, 0, "minWidth", "640", map: null);
        Assert.Equal(("640", "450"), (set.Xml!.Children[0]["minWidth"], set.Xml.Children[0]["minHeight"]));

        var both = DesignEdits.SetAttribute(set, 0, "minHeight", "360", map: null);
        Assert.Equal(("640", "360"), (both.Xml!.Children[0]["minWidth"], both.Xml.Children[0]["minHeight"]));
        Assert.Equal(document.Text, DesignEdits.SetAttribute(both, 0, "minHeight", null, map: null).Text);
    }

    [Fact]
    public void UndoingADesignEditKeepsTheTextWhereItWas() => TestApp.Run(() =>
    {
        // The caret stays at the top, since designing doesn't move it, and undoing would scroll there.
        MainWindow window = new(new FakeRenderer().RenderAsync);
        var buttons = string.Join('\n', Enumerable.Range(1, 80).Select(n => $"  <Button name=\"b{n}\" x=\"0\" y=\"0\" width=\"60\" height=\"20\"/>"));
        window.Open(folder.File("long.uix", $"<UIScript version=\"1\">\n  <Window width=\"300\" height=\"200\"/>\n{buttons}\n</UIScript>\n"));
        window.Show();
        var editor = window.Get<AvaloniaEdit.TextEditor>("Editor");
        window.Select(70);
        window.Apply(DesignEdits.SetAttribute(UIDocument.Read(window.Text), 70, "x", "9", map: null));
        window.UpdateLayout();
        var before = editor.VerticalOffset;
        Assert.True(before > 0);

        window.Undo();
        window.UpdateLayout();
        Assert.Equal(before, editor.VerticalOffset);

        window.Redo();
        window.UpdateLayout();
        Assert.Equal(before, editor.VerticalOffset);
        window.Close();
    });
}
