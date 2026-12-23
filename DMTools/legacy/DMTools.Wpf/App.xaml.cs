using Data.Constants;
using DMTools.Helpers;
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

        /// <summary>
        /// The services of DM Tools (database, repositories, migrations), built at start-up. The WPF screens predate
        /// dependency injection, so the few places that need a service ask here; the Avalonia app replaces this.
        /// </summary>
        public static IServiceProvider Services { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            // Keep every window inside the visible area of its screen, whatever the resolution / scaling.
            WindowScreenHelper.RegisterGlobalHandlers();

            DatabaseLocation location = DatabaseLocation.ForCurrentUser(AppContext.BaseDirectory);
            _services = new ServiceCollection()
                .AddLogging(logging => logging.AddDebug())
                .AddPersistence(location)
                .AddMigrations()
                .BuildServiceProvider();
            Services = _services;

            // The WPF data code (legacy/Controllers) works on the same database.
            DatabaseInfo.DatabasePath = location.DatabasePath;
            DatabaseStartup.Prepare(_services.GetRequiredService<DatabaseInitializer>(), location);
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _services?.Dispose();
            base.OnExit(e);
        }
    }
}
