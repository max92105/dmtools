using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using DMTools.App.Dialogs;
using DMTools.App.Views;
using DMTools.Core;
using DMTools.Persistence;
using DMTools.Persistence.Initialization;
using DMTools.Presentation.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DMTools.App.Hosting;

/// <summary>
/// Starts DM Tools on a desktop: the services, the database (first launch, backup, migrations) before the main window,
/// and the reporting of errors. Disposing it stops the services and flushes the log.
/// </summary>
internal sealed class DesktopStartup : IDisposable
{
    private const string LogCategory = "DMTools.App";

    private IHost? _host;

    /// <summary>The main window, or a window saying why DM Tools could not start.</summary>
    /// <param name="desktop">The desktop app (its command line may ask for a CI smoke run).</param>
    public Window CreateMainWindow(IClassicDesktopStyleApplicationLifetime desktop)
    {
        UserFolders folders = PreviewFolders.ForCurrentUser();
        try
        {
            _host = AppHost.Build(folders);
            MainWindow window = Start(_host.Services, folders);
            if (SmokeRun.IsRequested(desktop.Args))
            {
                IServiceProvider services = _host.Services;
                window.Opened += (_, _) => _ = SmokeRun.RunAsync(window, services, desktop);
            }

            return window;
        }
        catch (Exception exception) // The start-up boundary: whatever failed, the user is told and the log keeps it.
        {
            if (_host is not null)
            {
                AppLog.StartFailed(Logger(_host.Services), exception);
            }

            return DialogWindow.ForStartupError(exception.Message, folders.Logs);
        }
    }

    public void Dispose() => _host?.Dispose();

    private static MainWindow Start(IServiceProvider services, UserFolders folders)
    {
        ILogger logger = Logger(services);
        DatabaseLocation location = services.GetRequiredService<DatabaseLocation>();
        string version = AppVersion.Of(typeof(DesktopStartup).Assembly);
        AppLog.Started(logger, version, location.DatabasePath);

        DatabaseInitializationResult database = services.GetRequiredService<DatabaseInitializer>().Initialize();
        IDialogService dialogs = services.GetRequiredService<IDialogService>();
        ReportUnhandledExceptions(logger, dialogs, folders);

        MainWindow window = MainWindow.Create(services);
        if (database.Creation == DatabaseCreation.StartedEmpty)
        {
            window.Opened += (_, _) => _ = dialogs.ShowMessageAsync("DM Tools", ShippedDatabaseMissing(location));
        }

        return window;
    }

    private static void ReportUnhandledExceptions(ILogger logger, IDialogService dialogs, UserFolders folders)
    {
        Dispatcher.UIThread.UnhandledException += (_, error) =>
        {
            AppLog.UnhandledOnScreen(logger, error.Exception);
            error.Handled = true;
            _ = dialogs.ShowMessageAsync("DM Tools", "Something went wrong: " + error.Exception.Message
                + "\n\nThe log has the details, in " + folders.Logs);
        };
        TaskScheduler.UnobservedTaskException += (_, error) => AppLog.UnobservedTask(logger, error.Exception);
    }

    private static string ShippedDatabaseMissing(DatabaseLocation location) =>
        "The database installed with DM Tools is missing:\n" + location.ShippedDatabasePath
        + "\n\nDM Tools started with an empty database:\n" + location.DatabasePath;

    private static ILogger Logger(IServiceProvider services) =>
        services.GetRequiredService<ILoggerFactory>().CreateLogger(LogCategory);
}
