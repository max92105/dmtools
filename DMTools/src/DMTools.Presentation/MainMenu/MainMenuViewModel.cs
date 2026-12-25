using CommunityToolkit.Mvvm.Input;
using DMTools.Core;
using DMTools.Presentation.Characters;
using DMTools.Presentation.Classes;
using DMTools.Presentation.Combat;
using DMTools.Presentation.Configuration;
using DMTools.Presentation.Encounters;
using DMTools.Presentation.Feats;
using DMTools.Presentation.HouseRules;
using DMTools.Presentation.Loot;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Races;

namespace DMTools.Presentation.MainMenu;

/// <summary>The first page: the screens of DM Tools, in the order of the Windows app's menu.</summary>
public sealed class MainMenuViewModel(INavigationService navigation) : PageViewModel
{
    public override string Title => "Main Menu";

    /// <summary>"v1.2.0 preview": the version, which a friend gives when something fails.</summary>
    public string Version { get; } = "v" + AppVersion.Of(typeof(MainMenuViewModel).Assembly) + " preview";

    public IReadOnlyList<MainMenuEntry> Entries { get; } =
    [
        new("Monster Manager", new AsyncRelayCommand(() => navigation.NavigateToAsync<MonsterListViewModel>())),
        new("Initiative Manager", new AsyncRelayCommand(() => navigation.NavigateToAsync<InitiativeManagerViewModel>())),
        new("PC Manager", new AsyncRelayCommand(() => navigation.NavigateToAsync<PcListViewModel>())),
        new("Encounter Builder", new AsyncRelayCommand(() => navigation.NavigateToAsync<EncounterBuilderViewModel>())),
        new("Loot Generator", new AsyncRelayCommand(() => navigation.NavigateToAsync<LootGeneratorViewModel>())),
        new("Races", new AsyncRelayCommand(() => navigation.NavigateToAsync<RacesViewModel>())),
        new("Classes", new AsyncRelayCommand(() => navigation.NavigateToAsync<ClassesViewModel>())),
        new("Feats", new AsyncRelayCommand(() => navigation.NavigateToAsync<FeatListViewModel>())),
        new("House Rules", new AsyncRelayCommand(() => navigation.NavigateToAsync<HouseRulesViewModel>())),
        new("Configuration", new AsyncRelayCommand(() => navigation.NavigateToAsync<ConfigurationViewModel>())),
    ];
}
