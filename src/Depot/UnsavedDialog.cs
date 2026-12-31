using Avalonia.Controls;
using Avalonia.Layout;

namespace Depot;

/// <summary>What to do with changes that haven't been saved.</summary>
public enum UnsavedChoice
{
    /// <summary>Keep the document open, as if nothing was asked.</summary>
    Cancel,

    /// <summary>Save, then go on.</summary>
    Save,

    /// <summary>Let the changes go.</summary>
    DontSave,
}

/// <summary>Asks whether to save the changes to one document or several before they're closed.</summary>
public sealed class UnsavedDialog : Window
{
    public UnsavedDialog() : this([Words.Get(TextKeys.UnsavedThisDocument)]) { }

    public UnsavedDialog(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        Title = Words.Get(TextKeys.UnsavedTitle);
        Width = 400;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        Button save = new() { Content = Words.Get(TextKeys.UnsavedSave), IsDefault = true };
        Button dontSave = new() { Content = Words.Get(TextKeys.UnsavedDontSave) };
        Button cancel = new() { Content = Words.Get(TextKeys.UnsavedCancel), IsCancel = true };
        save.Click += (_, _) => Close(UnsavedChoice.Save);
        dontSave.Click += (_, _) => Close(UnsavedChoice.DontSave);
        cancel.Click += (_, _) => Close(UnsavedChoice.Cancel);

        Content = new StackPanel
        {
            Margin = new(20),
            Spacing = 16,
            Children =
            {
                new TextBlock { Text = names is [var name] ? Words.Get(TextKeys.UnsavedQuestion, name) : Words.Get(TextKeys.UnsavedQuestions, names.Count), FontWeight = Avalonia.Media.FontWeight.SemiBold, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                new TextBlock { Text = string.Join("\n", names), IsVisible = names.Count > 1, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis, MaxLines = 12 },
                new TextBlock { Text = Words.Get(TextKeys.UnsavedNote), Classes = { "secondary" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { dontSave, cancel, save },
                },
            },
        };
    }
}
