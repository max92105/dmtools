using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using DMTools.App.Dialogs;
using DMTools.App.Views;
using DMTools.Core;
using DMTools.Infrastructure.Processes;
using DMTools.Persistence;
using DMTools.Persistence.Initialization;
using DMTools.Presentation.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DMTools.App.Hosting;

/// <summary>
/// Starts DM Tools on a desktop: the services, the database (first launch, backup, migrations) before the main window,
/// and the reporting of errors, once it holds the lock of the one DM Tools running. Disposing it stops reporting, stops
/// the services, flushes the log and releases the lock.
/// </summary>
internal sealed class DesktopStartup : IDisposable
{
    private const string LogCategory = "DMTools.App";

    private const string AlreadyOpen =
        "Another DM Tools is already open: both work on your data, so only one runs at a time.\n\nClose it, then start DM Tools again.";

    private SingleInstanceLock? _oneAtATime;
    private IHost? _host;
    private ErrorReporting? _errorReporting;

    /// <summary>The main window, or a window saying why DM Tools could not start.</summary>
    /// <param name="desktop">The desktop app (its command line may ask for a CI smoke run).</param>
    public Window CreateMainWindow(IClassicDesktopStyleApplicationLifetime desktop)
    {
        bool isSmokeRun = SmokeRun.IsRequested(desktop.Args);
        UserFolders? folders = null;
        try
        {
            folders = UserFolders.ForCurrentUser();
            _oneAtATime = SingleInstanceLock.IsOlderWindowsAppRunning() ? null : SingleInstanceLock.TryTake(folders.Root);
            if (_oneAtATime is null)
            {
                return AlreadyOpenWindow(desktop, isSmokeRun);
            }

            _host = AppHost.Build(folders);
            MainWindow window = Start(_host.Services, folders);
            if (isSmokeRun)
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

            if (isSmokeRun)
            {
                SmokeRun.FailAtStart(desktop, exception.Message);
            }

            return DialogWindow.ForStartupError(exception.Message, folders?.Logs);
        }
    }

    private static DialogWindow AlreadyOpenWindow(IClassicDesktopStyleApplicationLifetime desktop, bool isSmokeRun)
    {
        if (isSmokeRun)
        {
            SmokeRun.FailAtStart(desktop, AlreadyOpen);
        }

        return DialogWindow.ForMessageAtStart(AlreadyOpen);
    }

    public void Dispose()
    {
        _errorReporting?.Dispose();
        _host?.Dispose();
        _oneAtATime?.Dispose();
    }

    private MainWindow Start(IServiceProvider services, UserFolders folders)
    {
        ILogger logger = Logger(services);
        DatabaseLocation location = services.GetRequiredService<DatabaseLocation>();
        string version = AppVersion.Of(typeof(DesktopStartup).Assembly);
        AppLog.Started(logger, version, location.DatabasePath);

        DatabaseInitializationResult database = services.GetRequiredService<DatabaseInitializer>().Initialize();
        IDialogService dialogs = services.GetRequiredService<IDialogService>();
        _errorReporting = new ErrorReporting(logger, dialogs, folders);

        MainWindow window = MainWindow.Create(services);
        if (database.Creation == DatabaseCreation.StartedEmpty)
        {
            window.Opened += (_, _) => _ = dialogs.ShowMessageAsync("DM Tools", ShippedDatabaseMissing(location));
        }

        return window;
    }

    private static string ShippedDatabaseMissing(DatabaseLocation location) =>
        "The database installed with DM Tools is missing:\n" + location.ShippedDatabasePath
        + "\n\nDM Tools started with an empty database:\n" + location.DatabasePath;

    private static ILogger Logger(IServiceProvider services) =>
        services.GetRequiredService<ILoggerFactory>().CreateLogger(LogCategory);

    /// <summary>
    /// Errors nobody caught: those of the UI thread are logged and shown, those of background tasks and of the process are
    /// logged. Stops when disposed (the logger and the dialogs go with the services).
    /// </summary>
    private sealed class ErrorReporting : IDisposable
    {
        private readonly ILogger _logger;
        private readonly IDialogService _dialogs;
        private readonly UserFolders _folders;

        public ErrorReporting(ILogger logger, IDialogService dialogs, UserFolders folders)
        {
            _logger = logger;
            _dialogs = dialogs;
            _folders = folders;
            Dispatcher.UIThread.UnhandledException += OnUnhandledOnScreen;
            TaskScheduler.UnobservedTaskException += OnUnobservedTask;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledInProcess;
        }

        public void Dispose()
        {
            Dispatcher.UIThread.UnhandledException -= OnUnhandledOnScreen;
            TaskScheduler.UnobservedTaskException -= OnUnobservedTask;
            AppDomain.CurrentDomain.UnhandledException -= OnUnhandledInProcess;
        }

        private void OnUnhandledOnScreen(object? sender, DispatcherUnhandledExceptionEventArgs error)
        {
            AppLog.UnhandledOnScreen(_logger, error.Exception);
            error.Handled = true;
            _ = _dialogs.ShowMessageAsync("DM Tools", "Something went wrong: " + error.Exception.Message
                + "\n\nThe log has the details, in " + _folders.Logs);
        }

        private void OnUnobservedTask(object? sender, UnobservedTaskExceptionEventArgs error) =>
            AppLog.UnobservedTask(_logger, error.Exception);

        private void OnUnhandledInProcess(object? sender, UnhandledExceptionEventArgs error)
        {
            if (error.ExceptionObject is Exception exception)
            {
                AppLog.StoppedByError(_logger, exception);
            }
        }
    }
}
