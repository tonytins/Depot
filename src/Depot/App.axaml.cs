using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Depot.Documents;

namespace Depot;

/// <summary>Depot's application: its look, and its main window.</summary>
public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainWindow window = new();
            desktop.MainWindow = window;
            // Depot [--appearance appearance.xml] [document.uix]: reads with the appearance, and opens the document, or
            // starts on an untitled window, as if New Window had been chosen. A document that can't be opened says why
            // over the untitled one.
            var (document, appearance) = StartupArguments.Read(desktop.Args ?? []);
            if (appearance is not null)
                window.UseAppearance(appearance);
            window.New(BlankDocument.Window);
            if (document is not null)
                window.Open(document);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
