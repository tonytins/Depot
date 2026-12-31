using Depot.Rendering;

namespace Depot.Playing;

/// <summary>Finds depot-player, as <see cref="ProgramLocation"/> finds any program.</summary>
public static class PlayerLocation
{
    /// <summary>The environment variable that names depot-player, ahead of anywhere Depot looks.</summary>
    public const string Variable = "DEPOT_PLAYER";

    /// <summary>Where depot-player is for this process, or <see langword="null"/> when it's nowhere.</summary>
    public static string? Find() => ProgramLocation.Find("depot-player", Variable);
}
