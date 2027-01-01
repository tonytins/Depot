namespace Depot.Documents;

/// <summary>The text a new document starts from: a window, as Roundhouse's New Interface makes, a panel, a drawer, a shell, or a scene.</summary>
/// <remarks>It's text Depot writes into documents, so it stays in code rather than the words table.</remarks>
public static class BlankDocument
{
    /// <summary>A window, Roundhouse's blank interface.</summary>
    public const string Window = """
        <?xml version="1.0" encoding="UTF-8"?>
        <UIScript version="1">
          <Window width="320" height="240"/>
        </UIScript>

        """;

    /// <summary>A panel along the screen's bottom edge, at the size of Hudini's example panels.</summary>
    public const string Panel = """
        <?xml version="1.0" encoding="UTF-8"?>
        <UIScript version="1">
          <Panel width="1024" height="160" edge="bottom"/>
        </UIScript>

        """;

    /// <summary>A drawer from the screen's left edge, at the size City Limits' are.</summary>
    public const string Drawer = """
        <?xml version="1.0" encoding="UTF-8"?>
        <UIScript version="1">
          <Drawer width="300" height="500" edge="left"/>
        </UIScript>

        """;

    /// <summary>A shell, which covers the game's window, at a common size for one.</summary>
    public const string Shell = """
        <?xml version="1.0" encoding="UTF-8"?>
        <UIScript version="1">
          <Shell width="1280" height="720"/>
        </UIScript>

        """;

    /// <summary>A scene, which other documents place, at the size of a small card.</summary>
    public const string Scene = """
        <?xml version="1.0" encoding="UTF-8"?>
        <UIScript version="1">
          <Scene width="160" height="120"/>
        </UIScript>

        """;
}
