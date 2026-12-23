using DMTools.Domain.Monsters;
using DMTools.Persistence.Repositories;
using DMTools.TestKit;

namespace DMTools.Persistence.Tests.Repositories;

/// <summary>The repositories read the whole shipped database.</summary>
public sealed class ShippedDatabaseReadTests : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CopyOf(ShippedDatabase.CreateCopy());

    [Fact]
    public void Every_list_reads_all_its_documents()
    {
        DatabaseConnection connection = _database.Connection;

        Assert.Equal(1911, new MonsterRepository(connection).GetAll().Count);
        Assert.Equal(224, new FeatRepository(connection).GetAll().Count);
        Assert.Equal(21, new CharacterClassRepository(connection).GetClasses().Count);
        Assert.Equal(224, new CharacterClassRepository(connection).GetSubclasses().Count);
        Assert.Equal(9, new RaceRepository(connection).GetRaces().Count);
        Assert.Equal(324, new RaceRepository(connection).GetTraits().Count);
        Assert.Equal(6707, new ItemRepository(connection).GetAll().Count);
        Assert.Equal(20, new LootTableRepository(connection).GetTables().Count);
        Assert.Equal(522, new SpellRepository(connection).GetAll().Count);
        Assert.Equal(8, new TreasureTableRepository(connection).GetAll().Count);
        Assert.Equal(4, new HouseRuleRepository(connection).GetAll().Count);
        Assert.Equal(14, new MonsterTypeRepository(connection).GetTypes().Count);
        Assert.Equal(92, new MonsterTypeRepository(connection).GetSubtypes().Count);
    }

    [Fact]
    public void A_monster_of_the_books_reads_with_its_whole_stat_block()
    {
        var repository = new MonsterRepository(_database.Connection);
        Monster lich = repository.GetAll().First(monster => monster.Name == "Lich");

        MonsterStatBlock statBlock = repository.FindStatBlock(lich.Id)!;

        Assert.Equal(Abilities.All.Select(ability => ability.Id), statBlock.AbilityScores.Select(score => score.AbilityId));
        Assert.Contains(statBlock.Actions, action => action.IsLegendary);
        Assert.Contains(statBlock.Traits, trait => trait.Name.StartsWith("Spellcasting", StringComparison.Ordinal));
        Assert.Equal(statBlock.ArmorClasses[0].Value, statBlock.Monster.ArmorClass);
    }

    public void Dispose() => _database.Dispose();
}
