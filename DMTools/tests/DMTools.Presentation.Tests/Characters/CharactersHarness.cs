using DMTools.Core.Persistence;
using DMTools.Domain.Characters;
using DMTools.Presentation.Characters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Tests.Characters;

/// <summary>The PC Manager and editor with real navigation on in-memory characters and scripted dialogs.</summary>
internal sealed class CharactersHarness : IDisposable
{
    private readonly ServiceProvider _services;

    public CharactersHarness(params PlayerCharacter[] characters)
    {
        foreach (PlayerCharacter character in characters)
        {
            Characters.Save(character);
        }

        _services = new ServiceCollection()
            .AddSingleton<IPlayerCharacterRepository>(Characters)
            .AddSingleton<IDialogService>(Dialogs)
            .AddSingleton<INoticeService>(Notices)
            .AddSingleton<INavigationService, NavigationService>()
            .BuildServiceProvider();
        Navigation.ShowStartPage<PcListViewModel>();
    }

    public InMemoryPlayerCharacterRepository Characters { get; } = new();

    public ScriptedDialogs Dialogs { get; } = new();

    public RecordedNotices Notices { get; } = new();

    public INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    public PcListViewModel List => (PcListViewModel)Navigation.CurrentPage!;

    public static PlayerCharacter Aria() =>
        new() { Name = "Aria", Level = 5, ArmorClass = 16, InitiativeBonus = 3, PassivePerception = 14, MaxHp = 38 };

    public static PlayerCharacter Brom() =>
        new() { Name = "Brom", Level = 3, ArmorClass = 18, InitiativeBonus = -1, PassivePerception = 11, MaxHp = 31 };

    public void Dispose() => _services.Dispose();
}
