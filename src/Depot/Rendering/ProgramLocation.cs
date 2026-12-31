namespace Depot.Rendering;

/// <summary>Finds the Swift programs Depot runs, depot-render and depot-player.</summary>
public static class ProgramLocation
{
    /// <summary>A program's file name on this system.</summary>
    public static string FileName(string program) => OperatingSystem.IsWindows() ? $"{program}.exe" : program;

    // How far up from Depot's own folder a development build is looked for: src/Depot/bin/Debug/net10.0 is five.
    private const int FoldersUp = 8;

    /// <summary>
    /// Where a program is: where its environment variable names, when it's set; beside Depot, as a package puts it; a build in a
    /// Depot checkout Depot runs from, the newer of its release and debug builds; or on the <c>PATH</c>.
    /// </summary>
    /// <param name="program">Its name, which its folder in the checkout has too.</param>
    /// <param name="named">What its environment variable says.</param>
    /// <returns>The path, or <see langword="null"/> when it's nowhere.</returns>
    public static string? Find(string program, string? named, string baseDirectory, string? searchPath)
    {
        if (!string.IsNullOrWhiteSpace(named))
            return named;

        var beside = Path.Combine(baseDirectory, FileName(program));
        if (File.Exists(beside))
            return beside;

        var folder = new DirectoryInfo(baseDirectory);
        for (var up = 0; folder is not null && up < FoldersUp; up++, folder = folder.Parent)
        {
            var built = new[] { "release", "debug" }
                .Select(configuration => new FileInfo(Path.Combine(folder.FullName, program, ".build", configuration, FileName(program))))
                .Where(file => file.Exists)
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .FirstOrDefault();
            if (built is not null)
                return built.FullName;
        }

        foreach (var entry in (searchPath ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var onPath = Path.Combine(entry, FileName(program));
            if (File.Exists(onPath))
                return onPath;
        }

        return null;
    }

    /// <summary>Where a program is for this process, from its environment.</summary>
    public static string? Find(string program, string variable) =>
        Find(program, Environment.GetEnvironmentVariable(variable), AppContext.BaseDirectory, Environment.GetEnvironmentVariable("PATH"));
}
