using DMTools.App.Dialogs;
using DMTools.App.Services;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Files;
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
        return services;
    }
}
