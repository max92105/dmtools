using DMTools.Core.Loot;
using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Domain.Spells;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Loot;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Loot;

/// <summary>The Loot Generator with real navigation on in-memory items, tables, spells and treasure, and scripted dice.</summary>
internal sealed class LootHarness : IDisposable
{
    private readonly ServiceProvider _services;

    /// <param name="dice">The dice of the rolls (sort keys counting up by default: random picks keep the list's order).</param>
    /// <param name="treasureTables">The DMG treasure tables of the test.</param>
    public LootHarness(ScriptedDice? dice = null, IReadOnlyList<TreasureTable>? treasureTables = null)
    {
        foreach (Item item in new[] { Healing, Holding, Elvenkind, Longsword, Fireballs })
        {
            Store.Save(item);
        }

        var reference = new FixedReferenceData([Shield, MagicMissile], treasureTables);
        _services = new ServiceCollection()
            .AddSingleton<IItemRepository>(Store)
            .AddSingleton<ILootTableRepository>(Store)
            .AddSingleton<ISpellRepository>(reference)
            .AddSingleton<ITreasureTableRepository>(reference)
            .AddSingleton(Session)
            .AddSingleton<IDiceRoller>(dice ?? new ScriptedDice())
            .AddSingleton<IDialogService>(Dialogs)
            .AddSingleton<INoticeService>(Notices)
            .AddSingleton<IClipboardService>(Outside)
            .AddSingleton<TimeProvider>(Time)
            .AddSingleton<INavigationService, NavigationService>()
            .BuildServiceProvider();
        Navigation.ShowStartPage<LootGeneratorViewModel>();
    }

    public static Item Healing { get; } = new() { Name = "Potion of Healing", Category = "Potion", Rarity = "Common", IsMagic = true, Source = "DMG", ValueGp = 50 };

    public static Item Holding { get; } = new() { Name = "Bag of Holding", Category = "Wondrous Item", Rarity = "Uncommon", IsMagic = true, Source = "DMG", ValueGp = 500, Weight = 15 };

    public static Item Elvenkind { get; } = new() { Name = "Cloak of Elvenkind", Category = "Wondrous Item", Rarity = "Uncommon", IsMagic = true, RequiresAttunement = true, Source = "DMG" };

    public static Item Longsword { get; } = new() { Name = "Longsword", Category = "Weapon", Rarity = "Mundane", Source = "PHB", ValueGp = 15, Weight = 3, Properties = "1d8 slashing" };

    public static Item Fireballs { get; } = new()
    {
        Name = "Wand of Fireballs",
        Category = "Wand",
        Rarity = "Rare",
        IsMagic = true,
        RequiresAttunement = true,
        AttunementNote = "by a spellcaster",
        Source = "DMG",
        Description = "This wand casts fireball.",
    };

    public static Spell Shield { get; } = new() { Name = "Shield", Level = 1, School = "Abjuration", Classes = "Sorcerer, Wizard", Source = "PHB", Description = "An invisible barrier." };

    public static Spell MagicMissile { get; } = new() { Name = "Magic Missile", Level = 1, School = "Evocation", Classes = "Sorcerer, Wizard", Source = "PHB" };

    public InMemoryLootStore Store { get; } = new();

    public LootSession Session { get; } = new();

    public ScriptedDialogs Dialogs { get; } = new();

    public RecordedNotices Notices { get; } = new();

    public RecordedOutside Outside { get; } = new();

    public FakeTimeProvider Time { get; } = new();

    public INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    public LootGeneratorViewModel Page => (LootGeneratorViewModel)Navigation.CurrentPage!;

    public ItemEditorViewModel Editor => (ItemEditorViewModel)Navigation.CurrentPage!;

    /// <summary>The names the item list shows, once a search has paused.</summary>
    public IReadOnlyList<string> ListedItems()
    {
        Time.Advance(ItemListPanel.SearchPause);
        return [.. Page.ItemList.Items.Select(row => row.Name)];
    }

    public void ChooseItem(string name) => Page.ItemList.SelectedItem = Page.ItemList.Items.Single(row => row.Name == name);

    public void Dispose() => _services.Dispose();
}
