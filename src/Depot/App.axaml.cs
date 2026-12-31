using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Depot.Documents;

namespace Depot;

/// <summary>Depot's application: its look, and the window it starts with.</summary>
public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var (document, appearance) = StartupArguments.Read(desktop.Args ?? []);
            desktop.MainWindow = document is null ? Welcome(desktop, appearance) : Open(document, appearance);
        }

        base.OnFrameworkInitializationCompleted();
    }

    // Depot [--appearance appearance.xml] document.uix, or a game's folder: reads with the appearance, and opens the document. One that can't
    // be opened says why over an untitled window.
    private static MainWindow Open(string document, string? appearance)
    {
        MainWindow window = new() { Recent = RecentDocuments.ForThisUser() };
        if (appearance is not null)
            window.UseAppearance(appearance);
        window.New(BlankDocument.Window);
        // Nothing in the untitled window is lost, so nothing's asked.
        _ = window.OpenAnyAsync(document);
        return window;
    }

    // Without a document, the welcome window stands in for the main one until something's chosen in it.
    private static WelcomeWindow Welcome(IClassicDesktopStyleApplicationLifetime desktop, string? appearance)
    {
        var recent = RecentDocuments.ForThisUser();
        WelcomeWindow welcome = new(recent);
        welcome.Chosen += choice =>
        {
            MainWindow window = new() { Recent = recent };
            // The one Depot was started with wins, since it was asked for now.
            if ((appearance ?? choice.Appearance) is { } chosen)
                window.UseAppearance(chosen);
            desktop.MainWindow = window;
            // Shown first, since Depot quits once its last window closes.
            window.Show();
            if (choice.Game is { } game)
                window.Show(game);
            else
                window.Show(choice.Document!);
            welcome.Close();
        };
        return welcome;
    }
}
