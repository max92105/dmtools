using DMTools.Core.Loot;
using DMTools.Core.Monsters;
using DMTools.Presentation.Books;
using DMTools.Presentation.Encounters;
using DMTools.Presentation.Loot;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Shell;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation;

public static class PresentationServiceCollectionExtensions
{
    /// <summary>
    /// Navigation, notices and the shell. Pages are not registered: <see cref="NavigationService"/> creates them anew each
    /// time they are opened, with these services. The app gives the services that need its user interface
    /// (<see cref="Dialogs.IDialogService"/>...).
    /// </summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<NoticeBoard>();
        services.AddSingleton<INoticeService>(provider => provider.GetRequiredService<NoticeBoard>());
        services.AddSingleton<ShellViewModel>();
        services.AddTransient<MonsterArchive>();
        services.AddTransient<BookPdfExport>();
        services.AddSingleton<LootSession>();
        services.AddSingleton<EncounterSession>();
        services.AddSingleton<IDiceRoller, RandomDiceRoller>();
        return services;
    }
}
