using DMTools.Core.Loot;
using DMTools.Core.Persistence;
using DMTools.Domain.Characters;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Combat;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Encounters;
using DMTools.Presentation.MainMenu;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Combat;

/// <summary>The Initiative Manager (and the Encounter Builder that runs into it) on in-memory data, scripted dice and dialogs.</summary>
internal sealed class InitiativeHarness : IDisposable
{
    private readonly ServiceProvider _services;

    /// <param name="rolls">The d20s, in order.</param>
    public InitiativeHarness(params int[] rolls)
    {
        Goblin = SaveMonster("Goblin", dexterity: 14, hitPoints: 7, armorClass: 15, immunities: "");
        Ogre = SaveMonster("Ogre", dexterity: 9, hitPoints: 59, armorClass: 11, immunities: "poisoned");
        Characters.Save(Aria);
        _services = new ServiceCollection()
            .AddSingleton<IInitiativeRepository>(Fight)
            .AddSingleton<IMonsterRepository>(Monsters)
            .AddSingleton<IPlayerCharacterRepository>(Characters)
            .AddSingleton<IEncounterRepository>(Encounters)
            .AddSingleton<IDialogService>(Dialogs)
            .AddSingleton<INoticeService>(Notices)
            .AddSingleton<IDiceRoller>(new ScriptedDice(rolls))
            .AddSingleton<TimeProvider>(new FakeTimeProvider())
            .AddSingleton<EncounterSession>()
            .AddSingleton<INavigationService, NavigationService>()
            .BuildServiceProvider();
        Navigation.ShowStartPage<MainMenuViewModel>();
    }

    public InMemoryInitiativeRepository Fight { get; } = new();

    public InMemoryMonsterRepository Monsters { get; } = new();

    public InMemoryPlayerCharacterRepository Characters { get; } = new();

    public InMemoryEncounterRepository Encounters { get; } = new();

    public ScriptedDialogs Dialogs { get; } = new();

    public RecordedNotices Notices { get; } = new();

    public Monster Goblin { get; }

    public Monster Ogre { get; }

    public PlayerCharacter Aria { get; } = new() { Name = "Aria", Level = 5, ArmorClass = 16, InitiativeBonus = 3, MaxHp = 38, PassivePerception = 14 };

    public INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    public InitiativeManagerViewModel Page => (InitiativeManagerViewModel)Navigation.CurrentPage!;

    public async Task<InitiativeManagerViewModel> OpenAsync()
    {
        await Navigation.NavigateToAsync<InitiativeManagerViewModel>();
        return Page;
    }

    public static void Choose(InitiativeManagerViewModel page, Monster monster) =>
        page.Picker.Selected = page.Picker.Monsters.Single(choice => choice.Id == monster.Id);

    public IReadOnlyList<string> Names() => [.. Page.Combatants.Select(row => row.Name)];

    public void Dispose() => _services.Dispose();

    private Monster SaveMonster(string name, int dexterity, int hitPoints, int armorClass, string immunities)
    {
        var monster = new Monster { Name = name, HitPoints = hitPoints, ArmorClass = armorClass, ConditionImmunities = immunities };
        Monsters.Save(new MonsterStatBlock(monster)
        {
            AbilityScores = [new AbilityScore { MonsterId = monster.Id, AbilityId = Abilities.Dexterity.Id, Score = dexterity }],
        });
        return monster;
    }
}
