using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Depot;

/// <summary>
/// Asks which changes to go on with when a file was changed here and by another program. Closes with whether it's the
/// other program's; either way, nothing is written until it's saved.
/// </summary>
public sealed class ChangedDialog : Window
{
    public ChangedDialog() : this(Words.Get(TextKeys.UnsavedThisDocument)) { }

    public ChangedDialog(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Title = Words.Get(TextKeys.ChangedTitle);
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        Button theirs = new() { Content = Words.Get(TextKeys.ChangedUseTheirs) };
        Button mine = new() { Content = Words.Get(TextKeys.ChangedKeepMine), IsDefault = true, IsCancel = true };
        theirs.Click += (_, _) => Close(true);
        mine.Click += (_, _) => Close(false);
        Content = new StackPanel
        {
            Margin = new(20),
            Spacing = 16,
            Children =
            {
                new TextBlock { Text = Words.Get(TextKeys.ChangedQuestion, name), FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = Words.Get(TextKeys.ChangedNote), Classes = { "secondary" }, TextWrapping = TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { theirs, mine },
                },
            },
        };
    }
}
