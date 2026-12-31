namespace Depot.Designer;

/// <summary>What a piece of Lua is.</summary>
public enum LuaTokenKind
{
    /// <summary>A name or a keyword.</summary>
    Word,

    /// <summary>A string, in quotes or long brackets.</summary>
    String,

    /// <summary>Anything else, a character at a time, but for <c>==</c>.</summary>
    Symbol,
}

/// <summary>A piece of Lua.</summary>
/// <param name="Text">The word or the symbol, or what's between a string's quotes, as it's written.</param>
/// <param name="Start">Where it starts.</param>
/// <param name="End">Just past it.</param>
public readonly record struct LuaToken(LuaTokenKind Kind, string Text, int Start, int End);

/// <summary>
/// Splits a script into words, strings, and symbols, leaving out its comments, so Depot can find a function in one. It's
/// no more than that takes: whether a script is right is for Lua to say.
/// </summary>
public static class LuaTokens
{
    /// <summary>Splits a script. One with a mistake in it, such as a string that's never closed, is split as well as it can be.</summary>
    public static List<LuaToken> Read(string script)
    {
        ArgumentNullException.ThrowIfNull(script);
        List<LuaToken> tokens = [];
        var at = 0;
        while (at < script.Length)
        {
            var start = at;
            var letter = script[at];
            if (char.IsWhiteSpace(letter))
            {
                at++;
            }
            else if (letter == '-' && Next(script, at) == '-')
            {
                at = LongEnd(script, at + 2)?.End ?? LineEnd(script, at);
            }
            else if (letter == '[' && LongEnd(script, at) is { } text)
            {
                at = text.End;
                tokens.Add(new(LuaTokenKind.String, script[text.From..text.To], start, at));
            }
            else if (letter is '"' or '\'')
            {
                at++;
                while (at < script.Length && script[at] != letter && script[at] != '\n')
                    at += script[at] == '\\' ? 2 : 1;
                at = Math.Min(at, script.Length);
                var inside = script[(start + 1)..at];
                if (at < script.Length && script[at] == letter)
                    at++;
                tokens.Add(new(LuaTokenKind.String, inside, start, at));
            }
            else if (char.IsLetterOrDigit(letter) || letter == '_')
            {
                while (at < script.Length && (char.IsLetterOrDigit(script[at]) || script[at] == '_'))
                    at++;
                tokens.Add(new(LuaTokenKind.Word, script[start..at], start, at));
            }
            else
            {
                at += letter == '=' && Next(script, at) == '=' ? 2 : 1;
                tokens.Add(new(LuaTokenKind.Symbol, script[start..at], start, at));
            }
        }

        return tokens;
    }

    private static char Next(string script, int at) => at + 1 < script.Length ? script[at + 1] : '\0';

    private static int LineEnd(string script, int at) => script.IndexOf('\n', at) is var end and >= 0 ? end : script.Length;

    // What's in long brackets, [[ ]] or [==[ ]==], and where they end, or null when there are none here.
    private static (int From, int To, int End)? LongEnd(string script, int at)
    {
        if (at >= script.Length || script[at] != '[')
            return null;
        var from = at + 1;
        while (from < script.Length && script[from] == '=')
            from++;
        if (from >= script.Length || script[from] != '[')
            return null;
        var close = $"]{new string('=', from - at - 1)}]";
        from++;
        var to = script.IndexOf(close, from, StringComparison.Ordinal);
        return to < 0 ? (from, script.Length, script.Length) : (from, to, to + close.Length);
    }
}
