using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DMTools.App.Dialogs;
using DMTools.App.Hosting;
using DMTools.Core;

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

    /// <summary>"About DM Tools" (the macOS app menu): the version, which a friend gives when something fails.</summary>
    private void OnAboutClicked(object? sender, EventArgs e) => _ = ShowAboutAsync();

    private async Task ShowAboutAsync()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } window })
        {
            string version = AppVersion.Of(typeof(App).Assembly);
            await DialogWindow.AskAsync(window, "About DM Tools", "DM Tools " + version, [new DialogButton("Close", DialogButton.Amber, IsDefault: true, IsCancel: true)]);
        }
    }
}
