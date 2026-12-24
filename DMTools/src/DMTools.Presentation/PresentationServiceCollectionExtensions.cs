using DMTools.Core.Monsters;
using DMTools.Presentation.MainMenu;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation;

public static class PresentationServiceCollectionExtensions
{
    /// <summary>
    /// The view models, navigation and notices. Pages are created anew each time they are opened; the app gives the
    /// services that need its user interface (<see cref="Dialogs.IDialogService"/>...).
    /// </summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<NoticeBoard>();
        services.AddSingleton<INoticeService>(provider => provider.GetRequiredService<NoticeBoard>());
        services.AddSingleton<ShellViewModel>();
        services.AddTransient<MonsterArchive>();
        services.AddTransient<MainMenuViewModel>();
        services.AddTransient<MonsterListViewModel>();
        services.AddTransient<MonsterEditorViewModel>();
        return services;
    }
}
