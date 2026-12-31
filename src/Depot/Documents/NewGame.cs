using System.Globalization;
using Depot.Interface.Xml;

namespace Depot.Documents;

/// <summary>Makes a game to start from: a folder with a screen, its script, and an appearance, which plays as it is.</summary>
/// <remarks>What it writes into the files stays in code, as <see cref="BlankDocument"/>'s text does.</remarks>
public static class NewGame
{
    private const string Document = "main.uix";
    private const string Appearance = "appearance.xml";

    private const string GameText = $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <Game version="1" name="" id="" start="{Document}" appearance="{Appearance}"/>

        """;

    private const string AppearanceText = """
        <?xml version="1.0" encoding="UTF-8"?>
        <!-- The colours, fonts, and styles every document in the game shares. -->
        <Appearance version="1">
          <Style name="background" backgroundColor="panel"/>
        </Appearance>

        """;

    private const string ScriptText = """
        -- What happens in main.uix.

        function on_press(it)
          if it.name == "hello" then
            ui.set_text("title", "Hello!")
          end
        end

        """;

    /// <summary>The sizes a game's first screen can be, the usual one first.</summary>
    public static IReadOnlyList<(int Width, int Height)> Sizes { get; } = [(1280, 720), (1920, 1080), (1024, 768), (800, 600)];

    /// <summary>
    /// Makes a game in a folder of its own, named after it, in <paramref name="parent"/>. The folder appears only once
    /// everything in it is written, so a failure leaves nothing behind.
    /// </summary>
    /// <returns>The game, opened.</returns>
    /// <exception cref="DocumentException">The name or the folder can't be used, or something couldn't be written.</exception>
    public static GameFile Make(string name, string parent, int width, int height)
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
            File.WriteAllText(Path.Combine(making, GameFile.FileName), With(With(GameText, FlatXmlEditor.Root, "name", name), FlatXmlEditor.Root, "id", id));
            File.WriteAllText(Path.Combine(making, Document), DocumentText(name, width, height));
            File.WriteAllText(Path.Combine(making, Path.ChangeExtension(Document, ".lua")), ScriptText);
            File.WriteAllText(Path.Combine(making, Appearance), AppearanceText);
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

    // Held to the middle, so it stays there whatever size the window is.
    private static string DocumentText(string name, int width, int height)
    {
        var text = string.Create(CultureInfo.InvariantCulture, $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <UIScript version="1">
              <Shell width="{width}" height="{height}" style="background"/>
              <Style name="big" font="title" fontSize="36"/>
              <Text name="title" x="{(width - 640) / 2}" y="{height / 2 - 64}" width="640" height="48" text="" alignment="center" style="big" centerOffsetX="0" centerOffsetY="-40"/>
              <Button name="hello" x="{(width - 160) / 2}" y="{height / 2 + 12}" width="160" height="40" text="Say Hello" style="primary" centerOffsetX="0" centerOffsetY="32"/>
            </UIScript>

            """);
        return With(text, 2, "text", name);
    }

    // Through the editor, which writes a name with a quote or an ampersand in it as XML does.
    private static string With(string text, int element, string attribute, string value) =>
        FlatXmlEditor.SetAttribute(text, FlatXml.Parse(text), element, attribute, value);
}
