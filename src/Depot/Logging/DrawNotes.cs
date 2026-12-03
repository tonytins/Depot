using Depot.Rendering;
using NLog;

namespace Depot.Logging;

/// <summary>
/// What a picture's frame map says Hudini left out or couldn't find, as lines for the log: the attributes it ignored,
/// the images and strings it couldn't find, and what it couldn't show of a <c>.uis</c> file.
/// </summary>
public static class DrawNotes
{
    /// <summary>
    /// The notes <paramref name="current"/> has that <paramref name="previous"/>, the picture before it of the same
    /// document, didn't, so a note is logged when it appears rather than at every redraw while it lasts. With no
    /// previous picture, every note is new.
    /// </summary>
    public static IReadOnlyList<(LogLevel Level, string Message)> New(FrameMap? previous, FrameMap current, string document)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(document);

        List<(LogLevel, string)> notes = [];
        void Add(IReadOnlyList<string> now, IReadOnlyList<string>? before, LogLevel level, string key)
        {
            foreach (var note in now.Distinct().Except(before ?? []))
                notes.Add((level, Words.Get(key, document, note)));
        }

        Add(current.IgnoredAttributes, previous?.IgnoredAttributes, LogLevel.Warn, TextKeys.LogIgnored);
        Add(current.MissingImages, previous?.MissingImages, LogLevel.Warn, TextKeys.LogMissingImage);
        Add(current.MissingStrings, previous?.MissingStrings, LogLevel.Warn, TextKeys.LogMissingString);
        Add(current.Notes, previous?.Notes, LogLevel.Info, TextKeys.LogUisNote);
        return notes;
    }
}
