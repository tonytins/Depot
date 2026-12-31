namespace Depot.Rendering;

/// <summary>Finds depot-render, as <see cref="ProgramLocation"/> finds any program.</summary>
public static class RendererLocation
{
    /// <summary>The environment variable that names depot-render, ahead of anywhere Depot looks.</summary>
    public const string Variable = "DEPOT_RENDER";

    private const string Program = "depot-render";

    /// <summary>The program's file name on this system.</summary>
    public static string FileName => ProgramLocation.FileName(Program);

    /// <summary>Where depot-render is, or <see langword="null"/> when it's nowhere.</summary>
    public static string? Find(string? named, string baseDirectory, string? searchPath) =>
        ProgramLocation.Find(Program, named, baseDirectory, searchPath);

    /// <summary>Where depot-render is for this process, from its environment.</summary>
    public static string? Find() => ProgramLocation.Find(Program, Variable);
}
