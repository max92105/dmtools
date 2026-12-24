using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DMTools.App.Hosting;

namespace DMTools.App;

/// <summary>The Avalonia application: its theme (App.axaml) and, on a desktop, the start of DM Tools.</summary>
public sealed partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // Without a desktop (the UI tests' headless platform), the tests build their own window and services.
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var startup = new DesktopStartup();
            desktop.MainWindow = startup.CreateMainWindow(desktop);
            desktop.Exit += (_, _) => startup.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
