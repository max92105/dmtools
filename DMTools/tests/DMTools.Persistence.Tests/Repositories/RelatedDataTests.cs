using DMTools.Domain.Classes;
using DMTools.Domain.Encounters;
using DMTools.Domain.HouseRules;
using DMTools.Domain.Loot;
using DMTools.Domain.Races;
using DMTools.Persistence.Repositories;

namespace DMTools.Persistence.Tests.Repositories;

/// <summary>The rules that keep related data together: what is deleted, renamed or kept with what.</summary>
public sealed class RelatedDataTests : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CreateEmpty();

    [Fact]
    public void Deleting_a_class_deletes_its_subclasses()
    {
        var repository = new CharacterClassRepository(_database.Connection);
        var fighter = new CharacterClass { Name = "Fighter" };
        repository.SaveClass(fighter);
        repository.SaveSubclass(new Subclass { ClassId = fighter.Id, Name = "Champion" });

        repository.DeleteClass(fighter.Id);

        Assert.Empty(repository.GetSubclasses());
    }

    [Fact]
    public void Deleting_a_race_deletes_its_traits_but_not_the_common_ones()
    {
        var repository = new RaceRepository(_database.Connection);
        var elf = new Race { Name = "Elf" };
        repository.SaveRace(elf);
        repository.SaveTrait(new RaceTrait { RaceId = elf.Id, Name = "Trance" });
        repository.SaveTrait(new RaceTrait { Name = "Darkvision" });

        repository.DeleteRace(elf.Id);

        Assert.Equal("Darkvision", Assert.Single(repository.GetTraits()).Name);
    }

    [Fact]
    public void Renaming_an_item_renames_its_loot_table_lines()
    {
        var items = new ItemRepository(_database.Connection);
        var tables = new LootTableRepository(_database.Connection);
        var (item, table) = ItemInATable(items, tables);

        item.Name = "Coin of Fortune";
        items.Save(item);

        Assert.Equal("Coin of Fortune", Assert.Single(tables.GetEntries(table.Id)).Name);
    }

    [Fact]
    public void Deleting_an_item_keeps_its_loot_table_lines_as_names()
    {
        var items = new ItemRepository(_database.Connection);
        var tables = new LootTableRepository(_database.Connection);
        var (item, table) = ItemInATable(items, tables);

        items.Delete(item.Id);

        LootTableEntry line = Assert.Single(tables.GetEntries(table.Id));
        Assert.False(line.HasItem());
        Assert.Equal("Lucky Coin", line.Name);
    }

    [Fact]
    public void Deleting_a_loot_table_deletes_its_lines()
    {
        var items = new ItemRepository(_database.Connection);
        var tables = new LootTableRepository(_database.Connection);
        var (_, table) = ItemInATable(items, tables);

        tables.DeleteTable(table.Id);

        Assert.Empty(tables.GetEntries(table.Id));
    }

    [Fact]
    public void The_users_own_loot_tables_come_first()
    {
        var tables = new LootTableRepository(_database.Connection);
        tables.SaveTable(new LootTable { Name = "A table from the book", Source = LootTable.DungeonMastersGuideSource });
        tables.SaveTable(new LootTable { Name = "Z my table" });

        Assert.Equal(["Z my table", "A table from the book"], tables.GetTables().Select(table => table.Name));
    }

    [Fact]
    public void Saving_an_encounter_replaces_its_monsters()
    {
        var repository = new EncounterRepository(_database.Connection);
        var encounter = new Encounter { Name = "Ambush" };
        repository.Save(encounter, [new EncounterEntry { EncounterId = encounter.Id, MonsterName = "Goblin", Quantity = 4 }]);

        repository.Save(encounter, [new EncounterEntry { EncounterId = encounter.Id, MonsterName = "Wolf", Quantity = 2 }]);

        Assert.Equal("Wolf", Assert.Single(repository.GetEntries(encounter.Id)).MonsterName);
    }

    [Fact]
    public void Deleting_an_encounter_deletes_its_monsters()
    {
        var repository = new EncounterRepository(_database.Connection);
        var encounter = new Encounter { Name = "Ambush" };
        repository.Save(encounter, [new EncounterEntry { EncounterId = encounter.Id, MonsterName = "Goblin" }]);

        repository.Delete(encounter.Id);

        Assert.Empty(repository.GetAll());
        Assert.Empty(repository.GetEntries(encounter.Id));
    }

    [Fact]
    public void An_entry_of_another_encounter_is_refused()
    {
        var repository = new EncounterRepository(_database.Connection);

        Assert.Throws<ArgumentException>(() => repository.Save(new Encounter(), [new EncounterEntry { EncounterId = Guid.NewGuid() }]));
    }

    [Fact]
    public void The_order_of_house_rules_is_their_position_in_the_list()
    {
        var repository = new HouseRuleRepository(_database.Connection);
        var first = new HouseRule { Title = "First" };
        var second = new HouseRule { Title = "Second" };
        repository.Save(first);
        repository.Save(second);

        repository.SaveOrder([second, first]);

        Assert.Equal(["Second", "First"], repository.GetAll().Select(rule => rule.Title));
    }

    public void Dispose() => _database.Dispose();

    private static (Item Item, LootTable Table) ItemInATable(ItemRepository items, LootTableRepository tables)
    {
        var item = new Item { Name = "Lucky Coin" };
        var table = new LootTable { Name = "Pockets" };
        items.Save(item);
        tables.SaveTable(table);
        tables.SaveEntry(new LootTableEntry { LootTableId = table.Id, ItemId = item.Id, Name = item.Name });
        return (item, table);
    }
}
