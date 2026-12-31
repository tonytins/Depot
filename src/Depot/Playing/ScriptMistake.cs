using System.Globalization;
using System.Text.RegularExpressions;

namespace Depot.Playing;

/// <summary>Something depot-player said went wrong at a line of a script.</summary>
/// <param name="File">The script, from the game's folder.</param>
/// <param name="Line">The line, from 1.</param>
/// <param name="What">What went wrong.</param>
public sealed partial record ScriptMistake(string File, int Line, string What)
{
    /// <summary>Reads what depot-player says, such as <c>closet.lua:4: …</c>, or gives <see langword="null"/> for anything else.</summary>
    public static ScriptMistake? Read(string said)
    {
        ArgumentNullException.ThrowIfNull(said);
        var match = Shape().Match(said);
        return match.Success && int.TryParse(match.Groups["line"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var line) && line > 0
            ? new ScriptMistake(match.Groups["file"].Value, line, match.Groups["what"].Value)
            : null;
    }

    [GeneratedRegex(@"^(?<file>[^:]+\.lua):(?<line>\d+): (?<what>.+)$")]
    private static partial Regex Shape();
}
