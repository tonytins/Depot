using System.Text.Json;

namespace Depot.Documents;

/// <summary>A document opened or saved before.</summary>
/// <param name="Path">Its file, as a full path.</param>
/// <param name="Opened">When it was last opened or saved.</param>
/// <param name="Kind">What it is, such as <c>Window</c> or <c>Shell</c>, or <see langword="null"/> when that couldn't be read.</param>
/// <param name="Appearance">The appearance it was read with, which a game's documents often can't be read without.</param>
public sealed record RecentDocument(string Path, DateTimeOffset Opened, string? Kind = null, string? Appearance = null);

/// <summary>
/// The documents opened lately, newest first, kept in a small JSON file of Depot's own, so the welcome window can offer
/// them again. Losing the list loses no work, so a file that can't be read starts a new one, and one that can't be
/// written says why without getting in the way.
/// </summary>
/// <param name="file">Where the list is kept.</param>
public sealed class RecentDocuments(string file)
{
    /// <summary>How many are kept.</summary>
    public const int Most = 20;

    // Far more than the list comes to, so something else's file isn't read whole.
    private const int MaximumSize = 256 * 1024;

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    // Two names for a file are told apart as the system's own files are.
    private static readonly StringComparer Paths = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    /// <summary>The list in the folder the system gives a program for its own data.</summary>
    public static RecentDocuments ForThisUser() =>
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Depot", "recent.json"));

    /// <summary>The list as it is now, newest first. What another Depot added is there too.</summary>
    public IReadOnlyList<RecentDocument> Read()
    {
        try
        {
            FileInfo info = new(file);
            if (!info.Exists || info.Length > MaximumSize)
                return [];
            var read = JsonSerializer.Deserialize<List<RecentDocument?>>(File.ReadAllText(file), Json) ?? [];
            // It can be edited by hand, so each is checked.
            return [.. read.OfType<RecentDocument>().Where(each => Path.IsPathFullyQualified(each.Path ?? "")).DistinctBy(each => each.Path, Paths).Take(Most)];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return [];
        }
    }

    /// <summary>Puts a document at the top of the list.</summary>
    /// <returns>Why it couldn't be kept, or <see langword="null"/>.</returns>
    public string? Add(RecentDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Write([document, .. Read().Where(each => !Paths.Equals(each.Path, document.Path)).Take(Most - 1)]);
    }

    /// <summary>Takes a document off the list. Its file stays where it is.</summary>
    /// <returns>Why the list couldn't be changed, or <see langword="null"/>.</returns>
    public string? Remove(string path) => Write([.. Read().Where(each => !Paths.Equals(each.Path, path))]);

    // Through a file beside it, so quitting halfway leaves the old list.
    private string? Write(List<RecentDocument> documents)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var temporary = $"{file}.{Environment.ProcessId}";
            File.WriteAllText(temporary, JsonSerializer.Serialize(documents, Json));
            File.Move(temporary, file, overwrite: true);
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return exception.Message;
        }
    }
}
