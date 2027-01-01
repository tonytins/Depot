using Depot.Interface.Xml;

namespace Depot.Documents;

/// <summary>
/// A game's <c>game.xml</c>, which makes the folder it's in a game. Read by the same rules as depot-core's <c>Game</c>,
/// so Depot opens what depot-player plays; book/src/reference/game-xml.md has them.
/// </summary>
public sealed class GameFile
{
    /// <summary>The name of the file that makes a folder a game.</summary>
    public const string FileName = "game.xml";

    /// <summary>The newest version of the game file read.</summary>
    public const int SupportedVersion = 1;

    private const int LongestId = 100;

    private GameFile(string folder, string name, string id, string start, string? appearance, bool isLight)
    {
        Folder = folder;
        Name = name;
        Id = id;
        Start = start;
        Appearance = appearance;
        IsLight = isLight;
    }

    /// <summary>The game's folder, as a full path.</summary>
    public string Folder { get; }

    /// <summary>The game file itself, as a full path.</summary>
    public string Path => System.IO.Path.Combine(Folder, FileName);

    /// <summary>What the game is called.</summary>
    public string Name { get; }

    /// <summary>What its memory is kept under.</summary>
    public string Id { get; }

    /// <summary>The document it starts with, as a full path.</summary>
    public string Start { get; }

    /// <summary>The appearance its documents share, as a full path, or <see langword="null"/> for none.</summary>
    public string? Appearance { get; }

    /// <summary>Whether it's light, which picks the look under its appearance.</summary>
    public bool IsLight { get; }

    /// <summary>Whether <paramref name="path"/> is meant as a game: a folder, or a file called <c>game.xml</c>.</summary>
    public static bool IsGame(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Directory.Exists(path) || System.IO.Path.GetFileName(path) == FileName;
    }

    /// <summary>Reads a game from its folder, or from its <c>game.xml</c>.</summary>
    /// <exception cref="DocumentException">It isn't a game depot-player would play.</exception>
    public static GameFile Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var full = System.IO.Path.GetFullPath(path);
        if (Directory.Exists(full))
        {
            var file = System.IO.Path.Combine(full, FileName);
            if (!File.Exists(file))
                throw new DocumentException(Words.Get(TextKeys.GameNotAGame, full));
            full = file;
        }

        return Parse(DocumentFile.Open(full).Text, System.IO.Path.GetDirectoryName(full)!);
    }

    /// <summary>
    /// The game a file belongs to, from the nearest folder above it that's one, or <see langword="null"/> for none. A
    /// <c>game.xml</c> that can't be read may be some other program's, so it's passed over.
    /// </summary>
    public static GameFile? Around(string file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(file);
        for (var folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(file)); folder is not null; folder = System.IO.Path.GetDirectoryName(folder))
        {
            if (!File.Exists(System.IO.Path.Combine(folder, FileName)))
                continue;
            try
            {
                return Open(folder);
            }
            catch (DocumentException)
            {
                // Passed over, as above.
            }
        }

        return null;
    }

    /// <summary>Reads a game file's text, for the game in <paramref name="folder"/>.</summary>
    /// <exception cref="DocumentException">It isn't a game depot-player would play.</exception>
    public static GameFile Parse(string text, string folder)
    {
        FlatXmlElement root;
        try
        {
            // What's inside is for a newer Depot, however deep it goes.
            root = FlatXml.Parse(text, allowNesting: true).Root;
        }
        catch (FlatXmlException exception)
        {
            throw Refused(exception.Line, exception.Reason.TrimEnd('.'));
        }

        if (root.Name != "Game")
            throw Refused(root.Line, Words.Get(TextKeys.GameRoot, root.Name));
        if (!int.TryParse(root["version"], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var version) || version < 1)
            throw Refused(root.Line, Words.Get(TextKeys.GameVersion));
        if (version > SupportedVersion)
            throw new DocumentException(Words.Get(TextKeys.GameTooNew, version, SupportedVersion));
        var name = root["name"]?.Trim();
        if (string.IsNullOrEmpty(name))
            throw Refused(root.Line, Words.Get(TextKeys.GameName));
        var start = root["start"] ?? throw Refused(root.Line, Words.Get(TextKeys.GameStart));
        var id = root["id"] ?? IdFrom(name);
        if (!IsId(id))
            throw Refused(root.Line, Words.Get(TextKeys.GameId));
        var mode = root["mode"] ?? "dark";
        if (mode is not ("light" or "dark"))
            throw Refused(root.Line, Words.Get(TextKeys.GameMode, mode));

        string Find(string attribute, string written)
        {
            if (written.Length == 0 || written.StartsWith('/') || written.Split('/').Contains(".."))
                throw Refused(root.Line, Words.Get(TextKeys.GameOutside, attribute, written));
            var file = System.IO.Path.GetFullPath(System.IO.Path.Combine(folder, written));
            return File.Exists(file) ? file : throw Refused(root.Line, Words.Get(TextKeys.GameMissing, attribute, written));
        }

        return new GameFile(folder, name, id, Find("start", start), root["appearance"] is { } appearance ? Find("appearance", appearance) : null, mode == "light");
    }

    /// <summary>
    /// Writes what the game says about itself into its file, changing only that, so comments and anything a newer Depot
    /// put there stay. A game that's renamed keeps the id it had, or it would forget what it remembers.
    /// </summary>
    /// <param name="start">The document it starts with, from the game's folder.</param>
    /// <param name="appearance">The appearance, from the game's folder, or <see langword="null"/> for none.</param>
    /// <returns>The game as it is now.</returns>
    /// <exception cref="DocumentException">It wouldn't be a game anymore, or couldn't be written; it's left as it was.</exception>
    public GameFile Change(string name, string start, string? appearance, bool isLight)
    {
        var file = DocumentFile.Open(Path);
        // It may have been changed since it was opened.
        Parse(file.Text, Folder);
        var text = file.Text;
        void Set(string attribute, string? value)
        {
            var xml = FlatXml.Parse(text, allowNesting: true);
            text = value is null
                ? FlatXmlEditor.RemoveAttribute(text, xml, FlatXmlEditor.Root, attribute)
                : FlatXmlEditor.SetAttribute(text, xml, FlatXmlEditor.Root, attribute, value);
        }

        if (name != Name)
            Set("id", Id);
        Set("name", name);
        Set("start", start);
        Set("appearance", appearance);
        // Dark is what a game is unless it says.
        if (isLight != IsLight)
            Set("mode", isLight ? "light" : "dark");
        var changed = Parse(text, Folder);
        file.Save(text);
        return changed;
    }

    /// <summary><c>Dress Up Zack!</c> as <c>dress-up-zack</c>, or nothing for a name with nothing in it an id can have.</summary>
    public static string IdFrom(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var words = string.Concat(name.ToLowerInvariant().Select(each => char.IsAsciiLetterOrDigit(each) ? each : ' '))
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var id = string.Join('-', words);
        return id[..Math.Min(id.Length, LongestId)];
    }

    /// <summary>Whether a file is in the game's folder, or in a folder in it.</summary>
    public bool Holds(string? path) =>
        path is not null && path.StartsWith(Folder + System.IO.Path.DirectorySeparatorChar, FilePaths.Comparison);

    private static bool IsId(string id) =>
        id.Length is > 0 and <= LongestId && char.IsAsciiLetterOrDigit(id[0]) && id.All(each => char.IsAsciiLetterOrDigit(each) || each is '.' or '_' or '-');

    private static DocumentException Refused(int line, string reason) => new(Words.Get(TextKeys.GameUnreadable, line, reason + "."));
}

/// <summary>How two names for a file are told apart: as the system's own files are.</summary>
public static class FilePaths
{
    /// <summary>For comparing two paths.</summary>
    public static readonly StringComparison Comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <summary>For keeping paths in a set or a dictionary.</summary>
    public static readonly StringComparer Comparer = StringComparer.FromComparison(Comparison);
}
