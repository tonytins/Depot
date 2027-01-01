namespace Depot.Documents;

/// <summary>What a file in a game is.</summary>
public enum GameFileKind
{
    /// <summary>A document, <c>.uix</c> or <c>.uis</c>.</summary>
    Document,

    /// <summary>A script, <c>.lua</c>.</summary>
    Script,

    /// <summary>A picture.</summary>
    Picture,

    /// <summary>A font.</summary>
    Font,

    /// <summary>The appearance the game's documents share.</summary>
    Appearance,

    /// <summary>A data file scripts read, <c>.json</c>.</summary>
    Data,
}

/// <summary>A file in a game's folder.</summary>
/// <param name="Path">The file, as a full path.</param>
/// <param name="Folder">The folder it's in, from the game's, with <c>/</c> between folders, or empty for the game's own.</param>
public sealed record GameEntry(GameFileKind Kind, string Path, string Folder)
{
    /// <summary>The file's name.</summary>
    public string Name => System.IO.Path.GetFileName(Path);

    /// <summary>The script a document has, or would have: beside it, with its name.</summary>
    public string ScriptPath => System.IO.Path.ChangeExtension(Path, ".lua");
}

/// <summary>Finds what's in a game's folder.</summary>
public static class GameFiles
{
    /// <summary>The most files listed, so a <c>game.xml</c> in the wrong folder doesn't list a whole drive.</summary>
    public const int Most = 2000;

    /// <summary>The kinds of picture raylib reads as it's built for Hudini, by extension. It leaves JPEG out.</summary>
    public static IReadOnlyList<string> PictureExtensions { get; } = [".png", ".bmp", ".gif", ".qoi"];

    private static readonly EnumerationOptions Everywhere = new()
    {
        RecurseSubdirectories = true,
        MaxRecursionDepth = 8,
        IgnoreInaccessible = true,
        // Hidden ones include Depot's own half-written saves, and a link could lead anywhere.
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint,
    };

    /// <summary>What's in the game, by folder and name. Files a game has no use for, such as a README, aren't listed.</summary>
    /// <exception cref="IOException">The folder can't be read.</exception>
    public static IReadOnlyList<GameEntry> List(GameFile game)
    {
        ArgumentNullException.ThrowIfNull(game);
        List<GameEntry> found = [];
        foreach (var path in Directory.EnumerateFiles(game.Folder, "*", Everywhere))
        {
            if (KindOf(path, game) is not { } kind)
                continue;
            var folder = Path.GetRelativePath(game.Folder, Path.GetDirectoryName(path)!).Replace(Path.DirectorySeparatorChar, '/');
            found.Add(new GameEntry(kind, path, folder == "." ? "" : folder));
            if (found.Count == Most)
                break;
        }

        return [.. found.OrderBy(each => each.Folder, StringComparer.OrdinalIgnoreCase).ThenBy(each => each.Name, StringComparer.OrdinalIgnoreCase)];
    }

    private static GameFileKind? KindOf(string path, GameFile game) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".uix" or ".uis" => GameFileKind.Document,
        ".lua" => GameFileKind.Script,
        ".json" => GameFileKind.Data,
        ".ttf" or ".otf" => GameFileKind.Font,
        var extension when PictureExtensions.Contains(extension) => GameFileKind.Picture,
        _ when string.Equals(path, game.Appearance, FilePaths.Comparison) => GameFileKind.Appearance,
        _ => null,
    };

    /// <summary>
    /// Copies pictures into the game's <c>art</c> folder. One already in the game stays where it is, and one whose name
    /// is taken gets another, so nothing there is replaced.
    /// </summary>
    /// <returns>The files as they are in the game.</returns>
    /// <exception cref="IOException">One couldn't be copied. Those before it were.</exception>
    /// <exception cref="UnauthorizedAccessException">One couldn't be copied. Those before it were.</exception>
    public static IReadOnlyList<string> AddPictures(GameFile game, IReadOnlyList<string> pictures)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(pictures);
        List<string> added = [];
        foreach (var picture in pictures.Select(Path.GetFullPath))
        {
            if (game.Holds(picture))
            {
                added.Add(picture);
                continue;
            }

            var art = Directory.CreateDirectory(Path.Combine(game.Folder, "art")).FullName;
            var (name, extension) = (Path.GetFileNameWithoutExtension(picture), Path.GetExtension(picture));
            var into = Path.Combine(art, name + extension);
            for (var number = 2; File.Exists(into); number++)
                into = Path.Combine(art, $"{name}-{number}{extension}");
            File.Copy(picture, into);
            added.Add(into);
        }

        return added;
    }
}
