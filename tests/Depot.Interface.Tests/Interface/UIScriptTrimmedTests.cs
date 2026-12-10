using Depot.Interface;

namespace Depot.Interface.Tests.Interface;

/// <summary>
/// What the spec dropped on 2026-12-10, when it came back to Hudini trimmed to what Hudini reads. Attributes are
/// skipped and listed, as any unknown attribute is, so older documents still open; elements are refused.
/// </summary>
public sealed class UIScriptTrimmedTests
{
    [Theory]
    [InlineData("""<Window width="300" height="200" subtitle="Hi"/>""", "Window", "subtitle")]
    [InlineData("""<Window width="300" height="200"/><ToolbarItem name="t" title="T" placement="start"/>""", "ToolbarItem", "placement")]
    [InlineData("""<Window width="300" height="200"/><Image name="i" path="i.png"/><ToolbarItem name="t" title="T" image="i"/>""", "ToolbarItem", "image")]
    [InlineData("""<Image name="i" path="i.png"/><StatusItem name="s" title="S" width="200" height="100"/>""", "StatusItem", "width")]
    public void ADroppedAttributeIsSkippedAndListed(string body, string element, string attribute)
    {
        var script = UIScript.Parse($"<UIScript>{body}</UIScript>");

        Assert.Contains(script.IgnoredAttributes, ignored => (ignored.Element, ignored.Attribute) == (element, attribute));
        Assert.Null(UIScriptSchema.Find(element, attribute));
    }

    [Theory]
    [InlineData("""<Button name="b" x="0" y="0" width="10" height="10"/>""")]
    [InlineData("""<Image name="i" path="i.png"/><Visual name="v" image="i" x="0" y="0" width="10" height="10"/>""")]
    [InlineData("""<Menu name="m" title="M"/>""")]
    public void AStatusItemIsAButtonThatHoldsNothing(string content)
    {
        var problem = Assert.Throws<UIScriptException>(() => UIScript.Parse($"""<UIScript><StatusItem name="s" title="S"/>{content}</UIScript>"""));

        Assert.Contains("is a button", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AStatusItemOnItsOwnReads()
    {
        var script = UIScript.Parse("""<UIScript><StatusItem name="s" title="S"/></UIScript>""");

        Assert.Equal("s", script.StatusItem!.Name);
    }

    [Theory]
    [InlineData("""<Window width="300" height="200"/><Menu name="m" title="M"/>""")]
    [InlineData("""<StatusItem name="s" title="S"/>""")]
    public void MenusAndStatusItemsAreEditedOnlyAsText(string body)
    {
        var document = UIDocument.Read($"<UIScript>{body}</UIScript>");

        Assert.False(document.IsEditable);
        Assert.Contains("doesn't design", document.Problem!.Message, StringComparison.Ordinal);
    }
}
