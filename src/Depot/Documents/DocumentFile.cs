using System.Text;

namespace Depot.Documents;

/// <summary>
/// A document open in Depot: a UIScript file it edits, a Maxis <c>.uis</c> file it only shows, or an untitled
/// document, which has no file until Save As gives it one. Saving writes the text exactly as edited, with the
/// byte-order mark the file had, if any.
/// </summary>
public sealed class DocumentFile
{
    /// <summary>The largest document Depot opens, the same as depot-render draws.</summary>
    public const int MaximumSize = 4 * 1024 * 1024;

    private static readonly byte[] ByteOrderMark = [0xEF, 0xBB, 0xBF];
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private DocumentFile(string? path, string text, bool hasByteOrderMark)
    {
        Path = path;
        Text = text;
        HasByteOrderMark = hasByteOrderMark;
    }

    /// <summary>The file, as a full path, or <see langword="null"/> for an untitled document.</summary>
    public string? Path { get; }

    /// <summary>Whether the file is still to be made, by the first save.</summary>
    public bool IsToCome { get; private set; }

    /// <summary>Whether it's an untitled document, which has no file yet.</summary>
    public bool IsUntitled => Path is null;

    /// <summary>The text as it was opened or last saved, or an untitled document's text as it began, without a byte-order mark.</summary>
    public string Text { get; private set; }

    /// <summary>Whether the file starts with a byte-order mark, which saving keeps.</summary>
    public bool HasByteOrderMark { get; }

    /// <summary>Whether it's a <c>.uis</c> file, which Depot shows and never writes.</summary>
    public bool IsUis => Path is not null && IsUisPath(Path);

    /// <summary>Whether Depot can save it.</summary>
    public bool IsReadOnly => IsUis;

    /// <summary>The file's name, or the name an untitled document goes by, for titles and messages.</summary>
    public string Name => Path is null ? Words.Get(TextKeys.DocumentUntitled) : System.IO.Path.GetFileName(Path);

    /// <summary>An untitled document starting from <paramref name="text"/>, such as one of <see cref="BlankDocument"/>'s.</summary>
    public static DocumentFile Untitled(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new DocumentFile(null, text, hasByteOrderMark: false);
    }

    /// <summary>
    /// An empty file that's made at <paramref name="path"/> when it's first saved, such as the script of a document that
    /// has none. If something else has made one there by then, the save is refused.
    /// </summary>
    public static DocumentFile ToCome(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return new DocumentFile(System.IO.Path.GetFullPath(path), "", hasByteOrderMark: false) { IsToCome = true };
    }

    /// <summary>Opens a document.</summary>
    /// <exception cref="DocumentException">It can't be read, is too large, or a UIScript file isn't UTF-8.</exception>
    public static DocumentFile Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var full = System.IO.Path.GetFullPath(path);
        byte[] bytes;
        try
        {
            FileInfo file = new(full);
            if (!file.Exists)
                throw new DocumentException(Words.Get(TextKeys.DocumentMissing, full));
            if (file.Length > MaximumSize)
                throw new DocumentException(Words.Get(TextKeys.DocumentTooLarge, file.Name, $"{file.Length:N0}", $"{MaximumSize:N0}"));
            bytes = File.ReadAllBytes(full);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new DocumentException(Words.Get(TextKeys.DocumentUnreadable, full, exception.Message), exception);
        }

        var hasMark = bytes.AsSpan().StartsWith(ByteOrderMark);
        var body = hasMark ? bytes.AsSpan(ByteOrderMark.Length) : bytes.AsSpan();
        string text;
        try
        {
            text = StrictUtf8.GetString(body);
        }
        catch (DecoderFallbackException exception)
        {
            // UIScript is UTF-8, so text that isn't is refused rather than garbled. A .uis file is only shown, and
            // depot-render reads it from disk, so its text is shown as well as it can be.
            if (!IsUisPath(full))
                throw new DocumentException(Words.Get(TextKeys.DocumentNotUtf8, System.IO.Path.GetFileName(full)), exception);
            text = Encoding.Latin1.GetString(body);
        }

        return new DocumentFile(full, text, hasMark);
    }

    /// <summary>
    /// The document as its file is now, if another program has changed it since it was opened or saved here, or made one
    /// that was still to come. <see langword="null"/> if it's the same, or gone, since saving only makes it again.
    /// </summary>
    /// <exception cref="DocumentException">It can't be read now.</exception>
    public DocumentFile? ChangedOutside()
    {
        if (Path is null || !File.Exists(Path))
            return null;
        var now = Open(Path);
        return IsToCome || now.Text != Text ? now : null;
    }

    /// <summary>
    /// Writes <paramref name="text"/> to the file, replacing it only once all of it is written, and never when another
    /// program has changed it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The document is read-only, or untitled, which Save As saves.</exception>
    /// <exception cref="DocumentException">The file couldn't be written; it's left as it was.</exception>
    public void Save(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (IsReadOnly)
            throw new InvalidOperationException($"{Name} is a .uis file, which Depot doesn't change.");
        if (Path is null)
            throw new InvalidOperationException("An untitled document has no file to save to; save it with SaveAs.");

        var changed = ChangedOutside();
        if (changed is not null && changed.Text != text)
            throw new DocumentException(Words.Get(TextKeys.DocumentChangedOutside, Name));
        // Changed to the same thing, there's nothing to write.
        if (changed is null)
            Write(Path, text, HasByteOrderMark, replaces: !IsToCome);
        (Text, IsToCome) = (text, false);
    }

    /// <summary>
    /// Writes <paramref name="text"/> to <paramref name="path"/>, replacing a file already there only once all of it
    /// is written, and returns the document there, which is the one to edit from now on. The byte-order mark comes
    /// along if this document had one. Replacing a file is the caller's to confirm, as a save dialog does.
    /// </summary>
    /// <exception cref="InvalidOperationException">The document is read-only.</exception>
    /// <exception cref="DocumentException">The path is a <c>.uis</c> file, which Depot never writes, or the file couldn't be written; any file there is left as it was.</exception>
    public DocumentFile SaveAs(string path, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(text);
        if (IsReadOnly)
            throw new InvalidOperationException($"{Name} is a .uis file, which Depot doesn't change.");

        var full = System.IO.Path.GetFullPath(path);
        if (IsUisPath(full))
            throw new DocumentException(Words.Get(TextKeys.DocumentNotUis, System.IO.Path.GetFileName(full)));

        Write(full, text, HasByteOrderMark, replaces: true);
        return new DocumentFile(full, text, HasByteOrderMark);
    }

    /// <summary>
    /// The file a Save As goes to when someone names <paramref name="path"/>: as named, or with <c>.uix</c> added when
    /// the name has no extension, since a UIScript document is a <c>.uix</c> file.
    /// </summary>
    public static string WithUixExtension(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return System.IO.Path.HasExtension(path) ? path : path + ".uix";
    }

    private static bool IsUisPath(string path) =>
        string.Equals(System.IO.Path.GetExtension(path), ".uis", StringComparison.OrdinalIgnoreCase);

    // Writes through a temporary file beside the target, so a failed write leaves whatever was there as it was.
    private static void Write(string path, string text, bool byteOrderMark, bool replaces)
    {
        var name = System.IO.Path.GetFileName(path);
        var folder = System.IO.Path.GetDirectoryName(path)!;
        var temporary = System.IO.Path.Combine(folder, $".{name}.{Guid.NewGuid():N}.saving");
        try
        {
            using (var stream = File.Create(temporary))
            {
                if (byteOrderMark)
                    stream.Write(ByteOrderMark);
                stream.Write(StrictUtf8.GetBytes(text));
            }

            File.Move(temporary, path, overwrite: replaces);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or EncoderFallbackException)
        {
            try
            {
                File.Delete(temporary);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                // The save already failed and says so; a stray temporary file is the lesser problem.
            }

            throw new DocumentException(Words.Get(TextKeys.DocumentUnsaved, name, exception.Message), exception);
        }
    }
}

/// <summary>A document couldn't be opened or saved.</summary>
public sealed class DocumentException : Exception
{
    public DocumentException(string message) : base(message) { }

    public DocumentException(string message, Exception inner) : base(message, inner) { }
}
