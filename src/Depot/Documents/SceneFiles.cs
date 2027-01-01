using Depot.Designer;
using Depot.Interface;

namespace Depot.Documents;

/// <summary>Something a scene lets whatever places it change, with what it changes found.</summary>
/// <param name="Default">What it is when nothing sets it, for words and numbers the scene writes, or <see langword="null"/>.</param>
public sealed record SceneProperty(string Name, UIPropertyKind Kind, string? Default);

/// <summary>A scene on disk, as what places it needs to know it.</summary>
public sealed record SceneFile(UISize Size, IReadOnlyList<SceneProperty> Properties);

/// <summary>
/// The scenes documents place, read from disk as they were last saved, which is how the canvas draws them. Hudini says
/// what's wrong with one, so one that can't be read is only missing here, as a <c>.uis</c> file is, which doesn't say what it lets
/// others change.
/// </summary>
public sealed class SceneFiles
{
    // As deep as Hudini goes, which also ends a scene that's inside itself.
    private const int Deepest = 16;

    private readonly Dictionary<string, (DateTime Changed, HudiniAppearance? Appearance, UIDocument? Document)> read = new(FilePaths.Comparer);

    /// <summary>
    /// The file a document means by a scene's path, or <see langword="null"/> for one outside the game, or outside the
    /// document's own folder when it isn't in one. The file may not be there.
    /// </summary>
    public static string? Find(string document, string scene, GameFile? game)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(document))!;
        var path = Path.GetFullPath(Path.Combine(folder, scene));
        return IsInReach(document, path, game) ? path : null;
    }

    /// <summary>Whether a document can place a file, by where the two are.</summary>
    public static bool IsInReach(string document, string file, GameFile? game)
    {
        if (game?.Holds(document) == true)
            return game.Holds(file);
        var folder = Path.TrimEndingDirectorySeparator(Path.GetDirectoryName(Path.GetFullPath(document))!);
        return file.StartsWith(folder + Path.DirectorySeparatorChar, FilePaths.Comparison);
    }

    /// <summary>A file's path as a document writes it: from the document, with <c>/</c> between folders.</summary>
    public static string PathFrom(string document, string file) =>
        Path.GetRelativePath(Path.GetDirectoryName(Path.GetFullPath(document))!, file).Replace(Path.DirectorySeparatorChar, '/');

    /// <summary>The scene in a file, or <see langword="null"/> for a file that isn't one, or can't be read.</summary>
    public SceneFile? Read(string path, GameFile? game, HudiniAppearance? appearance)
    {
        if (Document(path, appearance) is not { Script: { Window.Role: UIWindowRole.Scene } script } document)
            return null;
        List<SceneProperty> properties = [];
        foreach (var property in script.Properties)
        {
            // One inside a scene that can't be read isn't known.
            if (Resolve(document, path, property.Sets, game, appearance, 1) is var (kind, value))
                properties.Add(new SceneProperty(property.Name, kind, value));
        }

        return new SceneFile(script.Window.Size, properties);
    }

    /// <summary>Whether a document is another, or places it, however deep.</summary>
    public bool Places(string path, string other, GameFile? game, HudiniAppearance? appearance)
    {
        HashSet<string> seen = new(FilePaths.Comparer);
        Stack<string> left = new([path]);
        while (left.TryPop(out var at))
        {
            if (string.Equals(at, other, FilePaths.Comparison))
                return true;
            if (!seen.Add(at) || Document(at, appearance)?.Script is not { } script)
                continue;
            foreach (var placed in script.Instances)
            {
                if (Find(at, placed.Scene, game) is { } inside)
                    left.Push(inside);
            }
        }

        return false;
    }

    // What a property takes, and what the scene has there, such as for caption.text, or badge.title in a placed scene.
    private (UIPropertyKind Kind, string? Default)? Resolve(
        UIDocument document, string path, string sets, GameFile? game, HudiniAppearance? appearance, int depth)
    {
        var script = document.Script!;
        if (script.OwnerOf(sets) is not { } owner)
            return null;
        var part = sets[(owner.Length + 1)..];
        if (script.Instances.FirstOrDefault(each => each.Name == owner) is not { } placed)
        {
            var element = document.Xml!.Children.First(each => each["name"] == owner && (FrameEdit.IsFramed(each.Name) || each.Name == "Form"));
            return UIScript.KindOf(part) is { } kind ? (kind, kind is UIPropertyKind.Words or UIPropertyKind.Number ? element[part] : null) : null;
        }

        if (script.PartsOf(owner).Contains(part))
            return (UIScript.KindOf(part)!.Value, null);
        if (depth == Deepest || Find(path, placed.Scene, game) is not { } inside
            || Document(inside, appearance) is not { Script: { } inner } innerDocument
            || inner.Properties.FirstOrDefault(each => each.Name == part) is not { } property
            || Resolve(innerDocument, inside, property.Sets, game, appearance, depth + 1) is not var (found, value))
        {
            return null;
        }

        var given = placed.Values.FirstOrDefault(each => each.Property == part)?.Value;
        return (found, found is UIPropertyKind.Words or UIPropertyKind.Number && given is not null ? given.IsReference ? null : given.Value : value);
    }

    private UIDocument? Document(string path, HudiniAppearance? appearance)
    {
        var changed = File.GetLastWriteTimeUtc(path);
        if (read.TryGetValue(path, out var known) && known.Changed == changed && ReferenceEquals(known.Appearance, appearance))
            return known.Document;
        UIDocument? document = null;
        try
        {
            document = UIDocument.Read(DocumentFile.Open(path).Text, appearance);
        }
        catch (DocumentException)
        {
            // The canvas says what's wrong with it.
        }

        read[path] = (changed, appearance, document);
        return document;
    }
}
