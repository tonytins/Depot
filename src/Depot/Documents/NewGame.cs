using System.Globalization;
using Depot.Interface.Xml;

namespace Depot.Documents;

/// <summary>What's in a new game.</summary>
public enum GameStart
{
    /// <summary>The game in <c>Starter/</c>, a lemonade stand that already plays.</summary>
    LemonadeStand,

    /// <summary>One screen with nothing on it, and the appearance the lemonade stand has.</summary>
    EmptyScreen,
}

/// <summary>Makes a game to start from, under a name of its own.</summary>
public static class NewGame
{
    private const string Starter = "Starter/";
    private const string Document = "main.uix";

    // What an empty screen takes from the starter.
    private static readonly string[] Shared = [GameFile.FileName, "appearance.xml"];

    // It has a background, since a shell without one shows nothing behind it, and dark words on that can't be read.
    private const string Empty = """
        <?xml version="1.0" encoding="UTF-8"?>
        <UIScript version="1">
          <Shell width="1280" height="720" style="sky"/>
        </UIScript>

        """;

    /// <summary>The sizes a game's first screen can be, the usual one first.</summary>
    public static IReadOnlyList<(int Width, int Height)> Sizes { get; } = [(1280, 720), (1920, 1080), (1024, 768), (800, 600)];

    /// <summary>
    /// Makes a game in a folder of its own, named after it, in <paramref name="parent"/>. The folder appears only once
    /// everything in it is written, so a failure leaves nothing behind.
    /// </summary>
    /// <returns>The game, opened.</returns>
    /// <exception cref="DocumentException">The name or the folder can't be used, or something couldn't be written.</exception>
    public static GameFile Make(string name, string parent, int width, int height, GameStart start = GameStart.LemonadeStand)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(parent);
        // XML can't hold the invisible characters a pasted name can bring along.
        name = string.Concat(name.Select(each => char.IsControl(each) ? ' ' : each)).Trim();
        if (name.Length == 0)
            throw new DocumentException(Words.Get(TextKeys.GameNeedsName));
        var id = GameFile.IdFrom(name);
        if (id.Length == 0)
            throw new DocumentException(Words.Get(TextKeys.NewGameNeedsLetter));
        if (!Path.IsPathFullyQualified(parent) || !Directory.Exists(parent))
            throw new DocumentException(Words.Get(TextKeys.NewGameNoFolder, parent));
        var folder = Path.Combine(parent, id);
        if (Path.Exists(folder))
            throw new DocumentException(Words.Get(TextKeys.NewGameTaken, id));

        var making = Path.Combine(parent, $".{id}.{Guid.NewGuid():N}.making");
        try
        {
            Directory.CreateDirectory(making);
            foreach (var resource in typeof(NewGame).Assembly.GetManifestResourceNames().Where(each => each.StartsWith(Starter, StringComparison.Ordinal)))
            {
                // A build on Windows names what's in a folder with a backslash.
                var itsPath = resource[Starter.Length..].Replace('\\', '/');
                if (start == GameStart.EmptyScreen && !Shared.Contains(itsPath))
                    continue;
                var file = Path.Combine(making, itsPath);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                using var from = typeof(NewGame).Assembly.GetManifestResourceStream(resource)!;
                using var to = File.Create(file);
                from.CopyTo(to);
            }

            if (start == GameStart.EmptyScreen)
                File.WriteAllText(Path.Combine(making, Document), Empty);
            Change(Path.Combine(making, GameFile.FileName), text => With(With(text, FlatXmlEditor.Root, "name", name), FlatXmlEditor.Root, "id", id));
            Change(Path.Combine(making, Document), text => Sized(text, width, height));
            GameFile.Open(making);
            Directory.Move(making, folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DocumentException)
        {
            try
            {
                if (Directory.Exists(making))
                    Directory.Delete(making, recursive: true);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                // Making it already failed and says so; a stray hidden folder is the lesser problem.
            }

            throw new DocumentException(Words.Get(TextKeys.NewGameFailed, exception.Message), exception);
        }

        return GameFile.Open(folder);
    }

    private static void Change(string file, Func<string, string> change) => File.WriteAllText(file, change(File.ReadAllText(file)));

    // What's held to an edge is written where that puts it, since that's what the text says and what the canvas starts from.
    private static string Sized(string text, int width, int height)
    {
        var all = FlatXml.Parse(text).Children;
        for (var each = 0; each < all.Count; each++)
        {
            var element = all[each];
            if (element.Name == "Shell")
            {
                text = With(With(text, each, "width", Written(width)), each, "height", Written(height));
                continue;
            }

            text = Held(text, each, element, width, "x", "width", "edgeOffsetLeft", "edgeOffsetRight");
            text = Held(text, each, element, height, "y", "height", "edgeOffsetTop", "edgeOffsetBottom");
        }

        return text;
    }

    private static string Held(string text, int at, FlatXmlElement element, int whole, string start, string size, string near, string far) =>
        element[far] is null ? text
        : element[near] is null ? With(text, at, start, Written(whole - Number(element, size) - Number(element, far)))
        : With(text, at, size, Written(whole - Number(element, near) - Number(element, far)));

    private static int Number(FlatXmlElement element, string attribute) => int.Parse(element[attribute]!, CultureInfo.InvariantCulture);

    private static string Written(int number) => number.ToString(CultureInfo.InvariantCulture);

    // Through the editor, which writes a name with a quote or an ampersand in it as XML does.
    private static string With(string text, int element, string attribute, string value) =>
        FlatXmlEditor.SetAttribute(text, FlatXml.Parse(text), element, attribute, value);
}
