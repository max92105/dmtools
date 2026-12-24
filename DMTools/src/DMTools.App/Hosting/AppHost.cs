using DMTools.Core;
using DMTools.Infrastructure;
using DMTools.Infrastructure.Logging;
using DMTools.Migrations;
using DMTools.Persistence;
using DMTools.Presentation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DMTools.App.Hosting;

/// <summary>The composition root: every service of the app, wired once.</summary>
internal static class AppHost
{
    private const string ApplicationName = "DM Tools";

    /// <param name="folders">The user's DM Tools folder (the log), the same as the Windows app's.</param>
    public static IHost Build(UserFolders folders)
    {
        // Empty: a desktop app has no settings files to watch, and its current folder can be anything (the home
        // folder on Linux, "/" on macOS).
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = ApplicationName,
            ContentRootPath = AppContext.BaseDirectory,
        });
        builder.Logging.AddDebug().AddLogFile(folders.Logs);
        builder.Services
            .AddSingleton(folders)
            .AddPersistence(DatabaseLocation.ForCurrentUser(AppContext.BaseDirectory))
            .AddMigrations()
            .AddInfrastructure()
            .AddPresentation()
            .AddAppServices();
        return builder.Build();
    }
}
