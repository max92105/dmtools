using Data.Constants;
using DMTools.Core;
using DMTools.Helpers;
using DMTools.Infrastructure;
using DMTools.Infrastructure.Logging;
using DMTools.Migrations;
using DMTools.Persistence;
using DMTools.Persistence.Initialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Windows;

namespace DMTools
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private ServiceProvider _services;
        private ILogger<App> _logger;

        /// <summary>
        /// The services of DM Tools (database, repositories, migrations, PDF printing), built at start-up. The WPF screens predate
        /// dependency injection, so the few places that need a service ask here; the Avalonia app replaces this.
        /// </summary>
        public static IServiceProvider Services { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            // Keep every window inside the visible area of its screen, whatever the resolution / scaling.
            WindowScreenHelper.RegisterGlobalHandlers();

            DatabaseLocation location = DatabaseLocation.ForCurrentUser(AppContext.BaseDirectory);
            _services = new ServiceCollection()
                .AddLogging(logging => logging.AddDebug().AddLogFile(UserFolders.ForCurrentUser().Logs))
                .AddPersistence(location)
                .AddMigrations()
                .AddInfrastructure()
                .BuildServiceProvider();
            Services = _services;
            _logger = _services.GetRequiredService<ILogger<App>>();
            LogStarted(_logger, typeof(App).Assembly.GetName().Version?.ToString() ?? "", location.DatabasePath, null);

            // Logged only: the screens still show their own messages, as before.
            DispatcherUnhandledException += (sender, args) => LogUnhandledException(_logger, args.Exception);

            // The WPF data code (legacy/Controllers) works on the same database.
            DatabaseInfo.DatabasePath = location.DatabasePath;
            DatabaseStartup.Prepare(_services.GetRequiredService<DatabaseInitializer>(), location);
            base.OnStartup(e);
        }

        private static readonly Action<ILogger, string, string, Exception> LogStarted =
            LoggerMessage.Define<string, string>(LogLevel.Information, new EventId(2, "Started"), "DM Tools {Version} started, database {DatabasePath}");

        private static readonly Action<ILogger, Exception> LogUnhandled =
            LoggerMessage.Define(LogLevel.Error, new EventId(1, "Unhandled"), "An error reached the screen");

        private static void LogUnhandledException(ILogger logger, Exception exception) => LogUnhandled(logger, exception);

        protected override void OnExit(ExitEventArgs e)
        {
            _services?.Dispose();
            base.OnExit(e);
        }
    }
}
