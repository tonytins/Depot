using System.Collections.Concurrent;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Depot.Documents;

namespace Depot.Parts;

/// <summary>A row of the Files pane: the game, a group that folds, or a file.</summary>
/// <param name="Kind">Which picture it has, or <see langword="null"/> for a group, which has an arrow.</param>
/// <param name="Note">What else there is to say: where the game starts, how many a group has, or which folder it's in.</param>
public sealed record FileRow(string? Kind, string Name, string? Note, int Depth)
{
    private const double Indent = 13;
    private const int ThumbnailWidth = 32;

    // By file and when it was changed, so a picture that's drawn again is shown again.
    private static readonly ConcurrentDictionary<(string Path, DateTime Changed), Bitmap?> Thumbnails = new();

    /// <summary>The file, or <see langword="null"/> for the game or a group.</summary>
    public GameEntry? File { get; init; }

    /// <summary>The game's own icon, or <see langword="null"/>.</summary>
    public string? Icon { get; init; }

    /// <summary>When a picture was last changed, so its row is made again when it is.</summary>
    public DateTime Changed { get; init; }

    /// <summary>Whether a group is unfolded.</summary>
    public bool IsOpen { get; init; }

    /// <summary>Whether the file has changes that aren't saved.</summary>
    public bool IsUnsaved { get; init; }

    /// <summary>What went wrong in it when the game was played, or <see langword="null"/>.</summary>
    public string? Mistake { get; init; }

    /// <summary>What a screen reader says for the row.</summary>
    public override string ToString()
    {
        var name = IsUnsaved ? Words.Get(TextKeys.TitleDocumentEdited, Name) : Name;
        return string.Join(", ", new[] { name, Note, Mistake }.OfType<string>());
    }

    /// <summary>Draws a row.</summary>
    public static IDataTemplate Template { get; } = new FuncDataTemplate<FileRow>((row, _) => row?.View());

    private DockPanel View()
    {
        TextBlock note = new() { Text = Note, Classes = { "secondary", "caption", "note" }, Margin = new(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(note, Dock.Right);
        var picture = Kind is null ? Arrow() : Picture();
        picture.Margin = new(Depth * Indent, 0, 6, 0);
        picture.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(picture, Dock.Left);
        DockPanel view = new() { Background = Brushes.Transparent, Children = { note, picture } };
        if (Mistake is not null)
            view.Children.Add(Marked(new TextBlock { Text = "!", Classes = { "problem" }, FontWeight = FontWeight.Bold }));
        if (IsUnsaved)
            view.Children.Add(Marked(new Ellipse { Classes = { "unsaved" } }));
        TextBlock name = new() { Text = Name, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        if (Kind is null)
            name.Classes.Add("secondary");
        view.Children.Add(name);
        if ((Mistake ?? File?.Path) is { } tip)
            ToolTip.SetTip(view, tip);
        return view;
    }

    private static Control Marked(Control mark)
    {
        mark.Margin = new(6, 0, 0, 0);
        mark.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(mark, Dock.Right);
        return mark;
    }

    private Control Arrow() => new TextBlock { Text = IsOpen ? "▾" : "▸", Classes = { "secondary" }, Width = 10 };

    // A picture shows itself, once it's been read, and the plain picture of one until then or if it can't be.
    private Control Picture()
    {
        PartPicture drawn = new() { Kind = Kind };
        if ((Icon ?? (File is { Kind: GameFileKind.Picture } shown ? shown.Path : null)) is not { } path)
            return drawn;
        ContentControl holder = new() { Width = PartPicture.DrawnSize, Height = PartPicture.DrawnSize, Content = drawn };
        var key = (path, Changed);
        if (Thumbnails.TryGetValue(key, out var known))
        {
            Put(known);
            return holder;
        }

        Task.Run(() =>
        {
            var read = Thumbnails[key] = Read(path);
            Dispatcher.UIThread.Post(() => Put(read));
        });
        return holder;

        void Put(Bitmap? thumbnail)
        {
            if (thumbnail is not null)
                holder.Content = new Image { Source = thumbnail, Stretch = Stretch.Uniform };
        }
    }

    private static Bitmap? Read(string path)
    {
        try
        {
            using var stream = System.IO.File.OpenRead(path);
            return Bitmap.DecodeToWidth(stream, ThumbnailWidth);
        }
        catch (Exception)
        {
            // Skia throws whatever it likes for a file that isn't the picture its name says. It's only a thumbnail.
            return null;
        }
    }
}
