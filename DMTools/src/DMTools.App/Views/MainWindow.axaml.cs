using System.Runtime.ExceptionServices;
using Avalonia.Controls;
using Avalonia.Threading;
using DMTools.App.Services;
using DMTools.Presentation.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Views;

/// <summary>The main window: the shell around the pages. Closing it asks the open pages first (unsaved changes).</summary>
internal sealed partial class MainWindow : Window
{
    private bool _mayClose;
    private bool _isAskingToClose;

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

        // Closing can only be cancelled now: the pages are asked (maybe through a dialog), then the window closes again if
        // it may. A second close while they are asked waits for the same answer.
        e.Cancel = true;
        if (!_isAskingToClose)
        {
            _ = CloseIfAllowedAsync(shell);
        }
    }

    private async Task CloseIfAllowedAsync(ShellViewModel shell)
    {
        _isAskingToClose = true;
        try
        {
            if (await shell.CanCloseAsync())
            {
                _mayClose = true;
                Close();
            }
        }
        catch (Exception exception) // A failed save on the way out is reported like any error that reaches the screen.
        {
            Dispatcher.UIThread.Post(() => ExceptionDispatchInfo.Throw(exception));
        }
        finally
        {
            _isAskingToClose = false;
        }
    }
}
