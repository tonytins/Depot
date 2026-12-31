using Depot.Interface;

namespace Depot.Interface.Tests.Interface;

/// <summary>Hudini's example documents, each read as its demo reads it: with the appearance beside it, if there's one.</summary>
internal static class Examples
{
    /// <summary>The appearance in a document's own folder, or <see langword="null"/>.</summary>
    public static HudiniAppearance? AppearanceFor(string path)
    {
        var beside = Path.Combine(Path.GetDirectoryName(path)!, "appearance.xml");
        return File.Exists(beside) ? HudiniAppearance.Load(beside) : null;
    }

    /// <summary>Reads an example, by its path from the tests' folder.</summary>
    public static UIDocument Load(string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, file);
        return UIDocument.Load(path, AppearanceFor(path));
    }
}
