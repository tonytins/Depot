using System.Globalization;
using Depot.Interface.Xml;

namespace Depot.Documents;

/// <summary>Something wrong with a <c>game.xml</c>.</summary>
/// <param name="Attribute">The attribute it's about, or <see langword="null"/> when the file can't be read as a game at all.</param>
/// <param name="Line">The line it's on.</param>
/// <param name="Message">What to say, with the file and the line.</param>
/// <param name="Reason">What to say beside the setting it's about.</param>
/// <param name="StopsTheGame">Whether the game can't be played until it's put right.</param>
public sealed record GameProblem(string? Attribute, int Line, string Message, string Reason, bool StopsTheGame = true);

/// <summary>
/// What a <c>game.xml</c>'s text says, right or wrong, so it can be shown and put right. A <see cref="GameFile"/> is one
/// with nothing wrong that would stop the game. depot-core's <c>Game</c> reads it by the same rules.
/// </summary>
public sealed class GameText
{
    private const int LongestId = 100;
    private const string PngExtension = ".png";

    private readonly string folder;
    private readonly FlatXmlDocument? xml;
    private readonly List<GameProblem> problems = [];

    private GameText(string text, string folder)
    {
        (Text, this.folder) = (text, folder);
        try
        {
            // What's inside is for a newer Depot, however deep it goes.
            xml = FlatXml.Parse(text, allowNesting: true);
        }
        catch (FlatXmlException exception)
        {
            problems.Add(Problem(null, exception.Line, exception.Reason.TrimEnd('.')));
            return;
        }

        Check(xml.Root);
    }

    /// <summary>The text that was read.</summary>
    public string Text { get; }

    /// <summary>What's wrong, in the order it's found.</summary>
    public IReadOnlyList<GameProblem> Problems => problems;

    /// <summary>The first thing that stops the game from being played, or <see langword="null"/>.</summary>
    public GameProblem? Stopping => problems.Find(each => each.StopsTheGame);

    /// <summary>Whether it's a game of a version Depot knows, so what it says can be changed, even if some of that is wrong.</summary>
    public bool CanChange => xml is not null && !problems.Exists(each => each.Attribute is null);

    /// <summary>The game's name, or nothing.</summary>
    public string Name => this["name"]?.Trim() ?? "";

    /// <summary>What its memory is kept under, which comes from its name when it isn't written.</summary>
    public string Id => this["id"] ?? GameFile.IdFrom(Name);

    /// <summary>An attribute as it's written, or <see langword="null"/>.</summary>
    public string? this[string attribute] => xml?.Root[attribute];

    /// <summary>Reads the <c>game.xml</c> of the game in <paramref name="folder"/>.</summary>
    public static GameText Read(string text, string folder)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        return new GameText(text, folder);
    }

    /// <summary>The file an attribute names, as a full path, or <see langword="null"/> when it names none that can be used.</summary>
    public string? FileOf(string attribute) =>
        this[attribute] is { } written && !problems.Exists(each => each.Attribute == attribute) ? PathOf(written) : null;

    /// <summary>
    /// Sets an attribute, or removes it for <see langword="null"/>, changing nothing else, so comments and anything a newer
    /// Depot put there stay. A game that's renamed keeps the id it had, or it would forget what it remembers.
    /// </summary>
    /// <returns>The text as it is then.</returns>
    /// <exception cref="InvalidOperationException">It can't be changed as it is.</exception>
    /// <exception cref="DocumentException">The attribute can't be that.</exception>
    public GameText Set(string attribute, string? value)
    {
        if (!CanChange)
            throw new InvalidOperationException("A game.xml that can't be read can't be changed but as text.");
        if (attribute == "name" && string.IsNullOrWhiteSpace(value))
            throw new DocumentException(Words.Get(TextKeys.GameNeedsName));

        var start = attribute == "name" && this["id"] is null && IsId(Id) ? With("id", Id) : this;
        var changed = start.With(attribute, value);
        return changed.problems.Find(each => each.Attribute == attribute) is { } wrong ? throw new DocumentException(wrong.Reason) : changed;
    }

    private GameText With(string attribute, string? value) => new(
        value is null
            ? FlatXmlEditor.RemoveAttribute(Text, xml!, FlatXmlEditor.Root, attribute)
            : FlatXmlEditor.SetAttribute(Text, xml!, FlatXmlEditor.Root, attribute, value),
        folder);

    private void Check(FlatXmlElement root)
    {
        void Wrong(string? attribute, string reason) => problems.Add(Problem(attribute, root.Line, reason));

        if (root.Name != "Game")
        {
            Wrong(null, Words.Get(TextKeys.GameRoot, root.Name));
            return;
        }

        if (!int.TryParse(root["version"], NumberStyles.None, CultureInfo.InvariantCulture, out var version) || version < 1)
        {
            Wrong(null, Words.Get(TextKeys.GameVersion));
            return;
        }

        if (version > GameFile.SupportedVersion)
        {
            var tooNew = Words.Get(TextKeys.GameTooNew, version, GameFile.SupportedVersion);
            problems.Add(new GameProblem(null, root.Line, tooNew, tooNew));
            return;
        }

        if (Name.Length == 0)
            Wrong("name", Words.Get(TextKeys.GameName));
        if (root["start"] is null)
            Wrong("start", Words.Get(TextKeys.GameStart));
        // Without a name, there's nothing to make one from, and the name is what's missing.
        if (!IsId(Id) && (root["id"] is not null || Name.Length > 0))
            Wrong("id", Words.Get(TextKeys.GameId));
        if (root["mode"] is { } mode and not ("light" or "dark"))
            Wrong("mode", Words.Get(TextKeys.GameMode, mode));
        foreach (var attribute in new[] { "start", "appearance" })
        {
            if (root[attribute] is { } written && WhyNotAFile(attribute, written) is { } reason)
                Wrong(attribute, reason);
        }

        // A game plays as well without one.
        if (root["icon"] is { } icon)
        {
            var reason = WhyNotAFile("icon", icon)
                ?? (icon.EndsWith(PngExtension, StringComparison.OrdinalIgnoreCase) ? null : Words.Get(TextKeys.GameIconNotPng, icon));
            if (reason is not null)
                problems.Add(Problem("icon", root.Line, reason) with { StopsTheGame = false });
        }
    }

    private string? WhyNotAFile(string attribute, string written)
    {
        if (written.Length == 0 || written.StartsWith('/') || written.Split('/').Contains(".."))
            return Words.Get(TextKeys.GameOutside, attribute, written);
        return File.Exists(PathOf(written)) ? null : Words.Get(TextKeys.GameMissing, attribute, written);
    }

    private string PathOf(string written) => Path.GetFullPath(Path.Combine(folder, written));

    private static bool IsId(string id) =>
        id.Length is > 0 and <= LongestId && char.IsAsciiLetterOrDigit(id[0]) && id.All(each => char.IsAsciiLetterOrDigit(each) || each is '.' or '_' or '-');

    private static GameProblem Problem(string? attribute, int line, string reason) =>
        new(attribute, line, Words.Get(TextKeys.GameUnreadable, line, reason + "."), reason + ".");
}
