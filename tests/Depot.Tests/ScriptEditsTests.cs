using Depot.Designer;
using Depot.Interface.Xml;

namespace Depot.Tests;

/// <summary>Finding where a script answers a control, and adding a place for it to.</summary>
public sealed class ScriptEditsTests
{
    private const string Closet = """
        -- function on_press(it) if it.name == "a" then end end
        local text = [[ function on_press(it) if it.name == "a" then end end ]]
        function on_change(it)
          if it.name == "a" then x() end
        end
        function on_press(it)
          for i = 1, 2 do
            while i do break end
            repeat i = i + 1 until i
          end
          ui.set_text("b", "pressed")
          if it.name == "a" or 'c' == it.name then
            wear(function() return 1 end)
          elseif it.name == "d" then
          end
        end
        function wear(it)
          if it.name == "e" then end
        end
        """;

    [Theory]
    [InlineData("on_press", "a", 12)]
    [InlineData("on_press", "c", 12)]
    [InlineData("on_press", "d", 14)]
    // Named, but not asked about.
    [InlineData("on_press", "b", null)]
    // Asked about after the function is over.
    [InlineData("on_press", "e", null)]
    [InlineData("on_change", "a", 4)]
    [InlineData("on_submit", "a", null)]
    public void TheLineThatAnswersAControlIsFound(string function, string name, int? line) =>
        Assert.Equal(line, ScriptEdits.LineFor(Closet, function, name));

    [Fact]
    public void AFunctionGivenToANameIsFoundToo() =>
        Assert.Equal(2, ScriptEdits.LineFor("on_press = function (it)\n  if it.name == \"a\" then end\nend", "on_press", "a"));

    [Theory]
    [InlineData("", "function on_press(it)\n  if it.name == \"go\" then\n    |\n  end\nend\n")]
    [InlineData("x = 1", "x = 1\n\nfunction on_press(it)\n  if it.name == \"go\" then\n    |\n  end\nend\n")]
    [InlineData("function on_press(it)\n  y()\nend\n", "function on_press(it)\n  if it.name == \"go\" then\n    |\n  end\n  y()\nend\n")]
    [InlineData("function on_press(what) y() end", "function on_press(what)\n  if what.name == \"go\" then\n    |\n  end\n y() end")]
    [InlineData("function on_press()\nend", "function on_press(it)\n  if it.name == \"go\" then\n    |\n  end\nend")]
    [InlineData("function on_press(it)\r\n\ty()\r\nend", "function on_press(it)\r\n\tif it.name == \"go\" then\r\n\t\t|\r\n\tend\r\n\ty()\r\nend")]
    public void APlaceToAnswerAControlIsAdded(string script, string expected)
    {
        var (added, caret) = ScriptEdits.Answer(script, "on_press", "go");
        Assert.Equal(expected, added.Insert(caret, "|"));
        Assert.NotNull(ScriptEdits.LineFor(added, "on_press", "go"));
    }

    [Fact]
    public void ANameWithAQuoteInItIsWrittenAsLuaReadsIt()
    {
        var (added, _) = ScriptEdits.Answer("", "on_press", "a\"b\\");
        Assert.Contains("== \"a\\\"b\\\\\" then", added, StringComparison.Ordinal);
        Assert.Equal(2, ScriptEdits.LineFor(added, "on_press", "a\"b\\"));
    }

    [Theory]
    [InlineData("function on_press(it")]
    [InlineData("function on_press(it) if it.name == \"a")]
    [InlineData("\"\\")]
    [InlineData("--[[ never closed")]
    [InlineData("[==[ never closed ]]")]
    public void AScriptWithAMistakeInItIsReadAsWellAsItCanBe(string script)
    {
        _ = ScriptEdits.LineFor(script, "on_press", "a");
        _ = ScriptEdits.Answer(script, "on_press", "b");
    }

    [Theory]
    [InlineData("<Button name=\"a\"/>", 0, "on_press")]
    [InlineData("<Text name=\"a\"/>", 0, "")]
    [InlineData("<List name=\"a\"/>", 0, "on_change on_submit")]
    [InlineData("<Form name=\"f\"><VStack><List name=\"a\"/><TextField name=\"b\"/></VStack></Form>", 0, "on_submit")]
    [InlineData("<Form name=\"f\"><VStack><List name=\"a\"/><TextField name=\"b\"/></VStack></Form>", 2, "on_change")]
    [InlineData("<Form name=\"f\"><VStack><List name=\"a\"/><TextField name=\"b\"/></VStack></Form>", 3, "")]
    public void AFormHearsForWhatsInIt(string elements, int element, string functions) =>
        Assert.Equal(functions, string.Join(' ', ScriptEdits.HeardBy(FlatXml.Parse($"<UIScript>{elements}</UIScript>", allowNesting: true), element)));
}
