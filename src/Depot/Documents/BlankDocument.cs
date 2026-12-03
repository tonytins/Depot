namespace Depot.Documents;

/// <summary>The text a new document starts from: a window, as Roundhouse's New Interface makes, or a panel.</summary>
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
}
