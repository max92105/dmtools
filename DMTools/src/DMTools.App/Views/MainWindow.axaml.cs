using Avalonia.Controls;
using DMTools.App.Services;
using DMTools.Presentation.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Views;

/// <summary>The main window: the shell around the pages. Closing it asks the page shown first (unsaved changes).</summary>
internal sealed partial class MainWindow : Window
{
    private bool _mayClose;

    public MainWindow() => InitializeComponent();

    /// <summary>The main window on the main menu, with the services' dialogs opening over it.</summary>
    public static MainWindow Create(IServiceProvider services)
    {
        ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
        var window = new MainWindow { DataContext = shell };
        services.GetRequiredService<AppWindows>().Main = window;
        shell.Start();
        return window;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_mayClose || DataContext is not ShellViewModel shell)
        {
            return;
        }

        // Closing can only be cancelled now: the page is asked (maybe through a dialog), then the window closes again
        // if it may.
        e.Cancel = true;
        _ = CloseIfAllowedAsync(shell);
    }

    private async Task CloseIfAllowedAsync(ShellViewModel shell)
    {
        if (await shell.CanCloseAsync())
        {
            _mayClose = true;
            Close();
        }
    }
}
