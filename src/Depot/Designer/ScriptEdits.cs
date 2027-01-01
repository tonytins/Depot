using Depot.Interface.Xml;

namespace Depot.Designer;

/// <summary>
/// Finds where a script answers a control, and adds a place for it to. book/src/reference/events.md says which function hears what.
/// </summary>
public static class ScriptEdits
{
    /// <summary>What a script for others to use starts as: a table it gives them.</summary>
    public const string Shared = "local shared = {}\n\nreturn shared\n";

    /// <summary>
    /// The functions that hear an element, as the player calls them, or none for one that's only looked at. A field or a
    /// list in a form leaves submitting to the form.
    /// </summary>
    public static IReadOnlyList<string> HeardBy(FlatXmlDocument document, int element)
    {
        ArgumentNullException.ThrowIfNull(document);
        var isInForm = false;
        for (var around = document.Children[element].Parent; around != FlatXmlDocument.RootIndex; around = document.Children[around].Parent)
            isInForm |= document.Children[around].Name == "Form";
        return document.Children[element].Name switch
        {
            "Button" or "ToolbarItem" => ["on_press"],
            "Checkbox" or "Slider" or "Popup" => ["on_change"],
            "List" => isInForm ? ["on_change"] : ["on_change", "on_submit"],
            "TextField" or "TitleField" when !isInForm => ["on_submit"],
            "Form" => ["on_submit"],
            _ => [],
        };
    }

    /// <summary>The line of <paramref name="function"/> that asks whether it was <paramref name="name"/>, from 1, or <see langword="null"/>.</summary>
    public static int? LineFor(string script, string function, string name)
    {
        ArgumentNullException.ThrowIfNull(script);
        var tokens = LuaTokens.Read(script);
        if (Find(tokens, function) is not { } found)
            return null;
        var written = Escaped(name);
        for (var at = found.Body; at < found.End; at++)
        {
            if (tokens[at].Kind == LuaTokenKind.String && tokens[at].Text == written && (IsEquals(tokens, at - 1) || IsEquals(tokens, at + 1)))
                return LineAt(script, tokens[at].Start);
        }

        return null;
    }

    /// <summary>
    /// Adds <c>if it.name == "name" then … end</c> at the top of <paramref name="function"/>, or adds the function at the
    /// end of a script that doesn't have it.
    /// </summary>
    /// <returns>The script, and the offset of the empty line to write in.</returns>
    public static (string Script, int Caret) Answer(string script, string function, string name)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentException.ThrowIfNullOrEmpty(function);
        ArgumentException.ThrowIfNullOrEmpty(name);
        var line = script.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var indent = script.Contains("\n\t", StringComparison.Ordinal) ? "\t" : "  ";
        var tokens = LuaTokens.Read(script);
        if (Find(tokens, function) is not { } found)
        {
            var before = script.Length == 0 ? "" : script.EndsWith('\n') ? script + line : script + line + line;
            var opened = $"{before}function {function}(it){line}{Asking("it")}";
            return ($"{opened}{line}{indent}end{line}end{line}", opened.Length);
        }

        // The function may call what it's given something else, or not name it at all.
        var (open, close) = (tokens[found.Open], tokens[found.Close]);
        var named = tokens[found.Open + 1];
        var given = named.Kind == LuaTokenKind.Word ? named.Text : "it";
        var start = script[..close.Start] + (named.Kind == LuaTokenKind.Word || found.Close > found.Open + 1 ? "" : given) + close.Text;
        var top = $"{start}{line}{Asking(given)}";
        var rest = script[close.End..];
        // What follows on the same line goes on to one of its own.
        var gap = rest.AsSpan().TrimStart(" \t") is var after && (after.Length == 0 || after[0] is '\r' or '\n') ? "" : line;
        return ($"{top}{line}{indent}end{gap}{rest}", top.Length);

        string Asking(string given) => $"{indent}if {given}.name == \"{Escaped(name)}\" then{line}{indent}{indent}";
    }

    // A function of a name: where its parentheses are, and what's inside it, as places among the tokens.
    private static (int Open, int Close, int Body, int End)? Find(List<LuaToken> tokens, string function)
    {
        for (var at = 0; at < tokens.Count; at++)
        {
            // function on_press(…), or on_press = function(…).
            var isNamed = Is(tokens, at, "function") && Is(tokens, at + 1, function) && Is(tokens, at + 2, "(");
            var isGiven = Is(tokens, at, function) && Is(tokens, at + 1, "=") && Is(tokens, at + 2, "function") && Is(tokens, at + 3, "(");
            if (!isNamed && !isGiven)
                continue;
            var open = at + (isNamed ? 2 : 3);
            var close = tokens.FindIndex(open, each => each is { Kind: LuaTokenKind.Symbol, Text: ")" });
            if (close < 0)
                return null;
            return (open, close, close + 1, EndOf(tokens, close + 1));
        }

        return null;
    }

    // Where what was opened before a token is closed, or the script's end if it never is.
    private static int EndOf(List<LuaToken> tokens, int from)
    {
        var depth = 1;
        for (var at = from; at < tokens.Count; at++)
        {
            if (tokens[at].Kind != LuaTokenKind.Word)
                continue;
            // A for or a while is closed by the end of its do.
            depth += tokens[at].Text switch
            {
                "function" or "if" or "do" or "repeat" => 1,
                "end" or "until" => -1,
                _ => 0,
            };
            if (depth == 0)
                return at;
        }

        return tokens.Count;
    }

    private static bool Is(List<LuaToken> tokens, int at, string text) =>
        at < tokens.Count && tokens[at].Kind != LuaTokenKind.String && tokens[at].Text == text;

    private static bool IsEquals(List<LuaToken> tokens, int at) => at >= 0 && Is(tokens, at, "==");

    private static int LineAt(string script, int offset) => script.AsSpan(0, offset).Count('\n') + 1;

    private static string Escaped(string name) => name.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}
