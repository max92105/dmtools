using DMTools.App.Dialogs;
using DMTools.App.Services;
using DMTools.Presentation.Configuration;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Files;
using DMTools.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.App.Hosting;

internal static class AppServiceCollectionExtensions
{
    /// <summary>The Avalonia side of the services the view models use.</summary>
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddSingleton<AppWindows>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IFilePickerService, FilePickerService>();
        services.AddSingleton<ILauncherService, LauncherService>();
        services.AddSingleton<IClipboardService, ClipboardService>();
        services.AddSingleton<ISystemFacts, SystemFacts>();
        return services;
    }
}
