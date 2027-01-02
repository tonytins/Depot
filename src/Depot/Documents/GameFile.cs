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

    private GameFile(string folder, string name, string id, string start, string? appearance, string? icon, bool isLight)
    {
        Folder = folder;
        Name = name;
        Id = id;
        Start = start;
        Appearance = appearance;
        Icon = icon;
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

    /// <summary>The picture it's known by, as a full path, or <see langword="null"/> for none, or for one that can't be used.</summary>
    public string? Icon { get; }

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
        var read = GameText.Read(text, folder);
        if (read.Stopping is { } problem)
            throw new DocumentException(problem.Message);
        return new GameFile(folder, read.Name, read.Id, read.FileOf("start")!, read.FileOf("appearance"), read.FileOf("icon"), read["mode"] == "light");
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
}

/// <summary>How two names for a file are told apart: as the system's own files are.</summary>
public static class FilePaths
{
    /// <summary>For comparing two paths.</summary>
    public static readonly StringComparison Comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <summary>For keeping paths in a set or a dictionary.</summary>
    public static readonly StringComparer Comparer = StringComparer.FromComparison(Comparison);
}
