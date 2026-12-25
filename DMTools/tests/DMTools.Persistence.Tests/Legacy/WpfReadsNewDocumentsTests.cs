using Controllers.Controllers;
using Controllers.Factories;
using Data.Constants;
using DMTools.Domain;
using DMTools.Domain.Characters;
using DMTools.Domain.Classes;
using DMTools.Domain.Combat;
using DMTools.Domain.Encounters;
using DMTools.Domain.Feats;
using DMTools.Domain.HouseRules;
using DMTools.Domain.Loot;
using DMTools.Domain.Monsters;
using DMTools.Domain.Races;
using DMTools.Persistence.Repositories;
using DMTools.TestKit;

namespace DMTools.Persistence.Tests.Legacy;

/// <summary>
/// Until its screens are replaced, the WPF app reads the same database with its own data code: what the new code
/// writes must read there as before.
/// </summary>
[Collection(UsesDmTools1UserDatabase.Name)]
public sealed class WpfReadsNewDocumentsTests : IDisposable
{
    private readonly TemporaryFile _file = ShippedDatabase.CreateCopy();
    private readonly DatabaseConnection _connection;

    public WpfReadsNewDocumentsTests()
    {
        _connection = new DatabaseConnection(_file.Path);
        DatabaseInfo.DatabasePath = _file.Path;
    }

    [Fact]
    public void A_stat_block_saved_by_the_new_code_opens_in_the_WPF_monster_editor()
    {
        var monster = new Monster { Name = "New Code Ogre", Size = "Large", Type = "Giant", ChallengeRating = 2, HitPoints = 59 };
        new MonsterRepository(_connection).Save(new MonsterStatBlock(monster)
        {
            AbilityScores = [.. Abilities.All.Select(ability => new AbilityScore { MonsterId = monster.Id, AbilityId = ability.Id, Score = 19, SavingThrowBonus = ability == Abilities.Strength ? 6 : 0 })],
            Skills = [new MonsterSkill { MonsterId = monster.Id, SkillId = Skills.Athletics.Id, Bonus = 6 }],
            Actions = [new MonsterAction { MonsterId = monster.Id, Name = "Greatclub", AttackBonus = 6, DamageDice = "2d8" }],
            ArmorClasses = [new ArmorClassEntry { MonsterId = monster.Id, Value = 11, Label = "hide armor" }],
            Speeds = [new MonsterSpeed { MonsterId = monster.Id, Value = 40 }],
        });

        var model = MonsterEditionPageDataController.LoadMonster(monster.Id);

        Assert.Equal(("New Code Ogre", (short)59, (short)11), (model.Monster.Name, model.Monster.HitPoints, model.Monster.ArmorClass));
        Assert.Equal((short)19, model.Strength.Score);
        Assert.Equal((short)6, model.Strength.Save);
        Assert.Equal((short)6, Assert.Single(model.DisplaySkills).Save);
        Assert.Equal("Greatclub", Assert.Single(model.Actions).Name);
        Assert.Equal("hide armor", Assert.Single(model.ArmorClassEntries).Label);
        Assert.Equal((short)40, Assert.Single(model.Speeds).Value);
    }

    [Fact]
    public void House_rules_saved_and_ordered_by_the_new_code_read_in_the_WPF_house_rules_in_that_order()
    {
        var repository = new HouseRuleRepository(_connection);
        var resting = new HouseRule { Title = "Test Resting", Content = "## Short rest\nOne hour." };
        var healing = new HouseRule { Title = "Test Healing", Content = "Potion | Dice\nHealing | 2d4 + 2" };
        repository.Save(resting);
        repository.Save(healing);
        repository.SaveOrder([healing, resting]);

        List<Data.Objects.HouseRule> rules = HouseRulesDataController.LoadRules();

        Assert.Equal(["Test Healing", "Test Resting"], rules.Where(rule => rule.Title is "Test Healing" or "Test Resting").Select(rule => rule.Title));
        Assert.Equal("## Short rest\nOne hour.", rules.Single(rule => rule.Title == "Test Resting").Content);
    }

    [Fact]
    public void Monster_types_added_by_the_new_code_read_in_the_WPF_configuration()
    {
        var types = new MonsterTypeRepository(_connection);
        types.SaveType(new LookupEntry { Name = "Swarm" });
        types.SaveSubtype(new LookupEntry { Name = "Hag" });

        Assert.Contains(ConfigurationPageDataController.LoadMonsterTypes(), type => type.Name == "Swarm");
        Assert.Contains(ConfigurationPageDataController.LoadMonsterSubtypes(), subtype => subtype.Name == "Hag");
    }

    [Fact]
    public void A_fight_saved_by_the_new_code_reads_in_the_WPF_initiative_tracker()
    {
        new InitiativeRepository(_connection).Save([new InitiativeEntry { Name = "Ogre", Initiative = 9, IsCurrentTurn = true, IsProne = true }]);

        var entry = Assert.Single(new InitiativeStateFactory().LoadState());

        Assert.True(entry.ItsTurn);
        Assert.True(entry.IsProne);
    }

    [Fact]
    public void A_player_character_saved_by_the_new_code_reads_in_the_WPF_pc_manager()
    {
        var character = new PlayerCharacter { Name = "Aria", Level = 5, ArmorClass = 16, InitiativeBonus = -2, PassivePerception = 14, MaxHp = 38 };
        new PlayerCharacterRepository(_connection).Save(character);

        Data.Objects.PlayerCharacter read = new PlayerCharacterFactory().GetObjects().Single(found => found.Id == character.Id);

        Assert.Equal(("Aria", 5, 16, -2, 14, 38), (read.Name, (int)read.Level, (int)read.ArmorClass, (int)read.InitiativeBonus, (int)read.PassivePerception, (int)read.MaxHp));
    }

    [Fact]
    public void An_encounter_saved_by_the_new_code_with_its_order_reads_in_the_WPF_encounter_builder()
    {
        var encounter = new Encounter { Name = "Test Ambush" };
        new EncounterRepository(_connection).Save(encounter,
        [
            new EncounterEntry { EncounterId = encounter.Id, MonsterId = Guid.NewGuid(), MonsterName = "Gone Goblin", Quantity = 3, SortOrder = 1 },
            new EncounterEntry { EncounterId = encounter.Id, MonsterId = Guid.NewGuid(), MonsterName = "Wolf", Quantity = 2, SortOrder = 0 },
        ]);

        Assert.Contains(EncounterBuilderPageDataController.LoadEncounters(), found => found.Id == encounter.Id && found.Name == "Test Ambush");
        List<Data.Objects.EncounterEntry> entries = EncounterBuilderPageDataController.LoadEncounterEntries(encounter.Id);
        Assert.Equal([("Gone Goblin", 3), ("Wolf", 2)], entries.Select(entry => (entry.MonsterName, entry.Quantity)).OrderBy(entry => entry.MonsterName));
    }

    [Fact]
    public void A_fight_at_the_16_bit_limits_with_a_character_and_no_turn_reads_in_the_WPF_initiative_tracker()
    {
        new InitiativeRepository(_connection).Save(
        [
            new InitiativeEntry { MonsterId = Guid.NewGuid(), Name = "1 - Tarrasque", Initiative = 40_000, HitPoints = 32_767, MaxHitPoints = 32_767, ArmorClass = -32_768, Wave = 2 },
            new InitiativeEntry { PlayerCharacterId = Guid.NewGuid(), Name = "Aria", Initiative = 12, HitPoints = 38, MaxHitPoints = 38, WaveColor = "#6699FF" },
        ]);

        List<Data.Objects.InitiativeEntry> read = new InitiativeStateFactory().LoadState();

        Assert.Equal(2, read.Count);
        Data.Objects.InitiativeEntry tarrasque = read.Single(entry => entry.Name == "1 - Tarrasque");
        Assert.Equal((32_767, -32_768, 40_000), ((int)tarrasque.HitPoints, (int)tarrasque.ArmorClass, tarrasque.Initiative));
        Assert.DoesNotContain(read, entry => entry.ItsTurn);
    }

    [Fact]
    public void A_feat_saved_by_the_new_code_reads_in_the_WPF_feats()
    {
        const string Description = "• You brew potions.\n• You know herbs.";
        var feat = new Feat { Name = "Test Brewer", Source = "Homebrew", Prerequisite = "", AbilityIncrease = "+1 Wisdom", Description = Description };
        new FeatRepository(_connection).Save(feat);

        Data.Objects.Feat read = FeatsDataController.LoadFeats().Single(found => found.Id == feat.Id);

        Assert.Equal(("Test Brewer", "Homebrew", "+1 Wisdom"), (read.Name, read.Source, read.AbilityIncrease));
        Assert.Equal(Description, read.Description);
        Assert.True(string.IsNullOrEmpty(read.Prerequisite));
    }

    [Fact]
    public void A_race_and_its_traits_saved_by_the_new_code_read_in_the_WPF_races_in_their_order()
    {
        var repository = new RaceRepository(_connection);
        var race = new Race { Name = "Test Gnome", Description = "Small and clever.", SortOrder = 99 };
        repository.SaveRace(race);
        repository.SaveTrait(new RaceTrait { RaceId = race.Id, Name = "Test Cunning", Cost = 2, SortOrder = 1, Description = "Advantage." });
        repository.SaveTrait(new RaceTrait { RaceId = race.Id, Name = "Test Small", Cost = -1, SortOrder = 0, Description = "You are Small." });

        Data.Objects.Race read = RacesDataController.LoadRaces().Single(found => found.Id == race.Id);
        List<Data.Objects.RaceTrait> traits = [.. RacesDataController.LoadTraits().Where(trait => trait.RaceId == race.Id)];

        Assert.Equal(("Test Gnome", "Small and clever.", 99), (read.Name, read.Description, read.SortOrder));
        Assert.Equal([("Test Small", -1), ("Test Cunning", 2)], traits.Select(trait => (trait.Name, trait.Cost)));
    }

    [Fact]
    public void A_class_and_a_subclass_saved_by_the_new_code_read_in_the_WPF_classes()
    {
        var repository = new CharacterClassRepository(_connection);
        var characterClass = new CharacterClass
        {
            Name = "Test Shaman",
            Source = "Homebrew",
            HitDie = 8,
            Columns = [new ClassTableColumn { Name = "Spirits", Values = ["1", "", "2", .. Enumerable.Repeat("—", 17)] }],
            Features = [new ClassFeature { Level = 3, Name = "Spirit Guide", Description = "A spirit guides you.", GainsSubclassFeature = true }],
        };
        repository.SaveClass(characterClass);
        repository.SaveSubclass(new Subclass { ClassId = characterClass.Id, Name = "Test Circle", ShortName = "Circle", Source = "Homebrew" });

        Data.Objects.CharacterClass read = ClassesDataController.LoadClasses().Single(found => found.Id == characterClass.Id);
        Data.Objects.Subclass subclass = ClassesDataController.LoadSubclasses().Single(found => found.ClassId == characterClass.Id);

        Assert.Equal(("Test Shaman", 8), (read.Name, read.HitDie));
        Data.Objects.ClassTableColumn column = Assert.Single(read.Columns);
        Assert.Equal(("Spirits", 20, "1", "2"), (column.Name, column.Values.Count, column.Values[0], column.Values[2]));
        Assert.True(string.IsNullOrEmpty(column.Values[1]));
        Data.Objects.ClassFeature feature = Assert.Single(read.Features);
        Assert.Equal((3, "Spirit Guide", true), (feature.Level, feature.Name, feature.GainsSubclassFeature));
        Assert.Equal(("Test Circle", "Circle"), (subclass.Name, subclass.ShortName));
    }

    [Fact]
    public void An_item_saved_by_the_new_code_reads_in_the_WPF_loot_generator()
    {
        var item = new Item { Name = "Test Lucky Coin", Category = "Wondrous Item", Rarity = "Uncommon", IsMagic = true, Source = "Homebrew", ValueGp = 12.5m, Weight = 0.075m };
        new ItemRepository(_connection).Save(item);

        Data.Objects.Item read = LootGeneratorDataController.LoadItems().Single(found => found.Id == item.Id);

        Assert.Equal(("Test Lucky Coin", "Uncommon", true, 12.5m, 0.075m), (read.Name, read.Rarity, read.IsMagic, read.ValueGp, read.Weight));
        Assert.True(string.IsNullOrEmpty(read.AttunementNote));
    }

    [Fact]
    public void A_loot_table_and_its_lines_saved_by_the_new_code_read_in_the_WPF_loot_generator()
    {
        var repository = new LootTableRepository(_connection);
        var table = new LootTable { Name = "Test Pockets" };
        repository.SaveTable(table);
        repository.SaveEntry(new LootTableEntry { LootTableId = table.Id, Name = "3d6*10 gp", Weight = 2, Quantity = "1d4", SortOrder = 1 });
        repository.SaveEntry(new LootTableEntry { LootTableId = table.Id, Name = "Copper ring", SortOrder = 0 });

        Data.Objects.LootTable read = LootGeneratorDataController.LoadTables().Single(found => found.Id == table.Id);
        List<Data.Objects.LootTableEntry> lines = LootGeneratorDataController.LoadEntries(table.Id);

        Assert.Equal("Test Pockets", read.Name);
        Assert.True(string.IsNullOrEmpty(read.Source));
        Assert.Equal([("Copper ring", 1, "1"), ("3d6*10 gp", 2, "1d4")], lines.Select(line => (line.Name, line.Weight, line.Quantity)));
    }

    public void Dispose() => _file.Dispose();
}
