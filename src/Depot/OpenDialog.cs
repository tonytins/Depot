using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Depot.Documents;

namespace Depot;

/// <summary>The computer's own window for choosing a document to open.</summary>
public static class OpenDialog
{
    /// <summary>Asks for a document.</summary>
    /// <returns>Its file, or <see langword="null"/> when none was chosen.</returns>
    public static async Task<string?> AskAsync(Window owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Words.Get(TextKeys.ChooseDocument),
            AllowMultiple = false,
            FileTypeFilter =
            [
                // macOS picks files by their extension alone.
                new FilePickerFileType(Words.Get(TextKeys.FilesDepot)) { Patterns = [OperatingSystem.IsMacOS() ? "*.xml" : GameFile.FileName, "*.uix", "*.uis"] },
                new FilePickerFileType(Words.Get(TextKeys.FilesInterface)) { Patterns = ["*.uix", "*.uis"] },
                new FilePickerFileType(Words.Get(TextKeys.FilesUix)) { Patterns = ["*.uix"] },
                new FilePickerFileType(Words.Get(TextKeys.FilesUis)) { Patterns = ["*.uis"] },
            ],
        });
        return files is [var file] ? file.TryGetLocalPath() : null;
    }
}
