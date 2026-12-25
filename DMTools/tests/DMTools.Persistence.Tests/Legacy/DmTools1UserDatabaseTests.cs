using DMTools.Domain.Monsters;
using DMTools.Persistence.Repositories;
using DMTools.TestKit.Databases;

namespace DMTools.Persistence.Tests.Legacy;

/// <summary>The repositories read what DM Tools 1.x wrote.</summary>
[Collection(UsesDmTools1UserDatabase.Name)]
public sealed class DmTools1UserDatabaseTests(DmTools1UserDatabase userDatabase) : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CopyOf(userDatabase.CreateCopy());

    [Fact]
    public void A_monster_reads_with_all_its_parts()
    {
        MonsterStatBlock statBlock = new MonsterRepository(_database.Connection).FindStatBlock(userDatabase.GoblinId)!;

        Assert.Equal(DmTools1UserDatabase.GoblinName, statBlock.Monster.Name);
        Assert.Equal("", statBlock.Monster.Subtype);
        Assert.Equal("Common, Goblin", statBlock.Monster.Languages);
        Assert.Equal(Abilities.All.Select(ability => ability.Id), statBlock.AbilityScores.Select(score => score.AbilityId));
        Assert.Equal(14, statBlock.AbilityScores[1].Score);
        Assert.Equal(["Multiattack", "Scimitar"], statBlock.Actions.Select(action => action.Name));
        Assert.Equal("Nimble Escape", Assert.Single(statBlock.Traits).Name);
        Assert.Equal([(SpeedTypes.Walk, 30), ("Climb", 20)], statBlock.Speeds.Select(speed => (speed.SpeedType, speed.Value)));
    }

    [Fact]
    public void The_lists_of_the_monster_editor_windows_read_back()
    {
        MonsterStatBlock statBlock = new MonsterRepository(_database.Connection).FindStatBlock(userDatabase.GoblinId)!;

        Assert.Equal(("Darkvision", 60), (Assert.Single(statBlock.Senses).SenseType, statBlock.Senses[0].Value));
        Assert.Equal([17], statBlock.ArmorClasses.Where(entry => entry.Label == "shield").Select(entry => entry.Value));
        Assert.Equal(
            [("Fire", "Resistance", 0, 0), ("Piercing", "Vulnerability", 1, 4)],
            statBlock.DamageModifiers.Select(modifier => (modifier.DamageType, modifier.ModifierType, modifier.DiceCount, modifier.DiceSize)));
    }

    [Fact]
    public void Races_classes_and_house_rules_read_back()
    {
        var races = new RaceRepository(_database.Connection);
        Domain.Races.Race race = races.GetRaces().Single(found => found.Name == "Homebrew Race");
        Assert.Equal("Nimble", Assert.Single(races.GetTraits(), trait => trait.RaceId == race.Id).Name);

        var classes = new CharacterClassRepository(_database.Connection);
        Domain.Classes.CharacterClass characterClass = classes.GetClasses().Single(found => found.Name == "Homebrew Class");
        Assert.Equal((8, "Ki", "Wander"), (characterClass.HitDie, Assert.Single(characterClass.Columns).Name, Assert.Single(characterClass.Features).Name));
        Assert.Equal("Path of Roads", Assert.Single(classes.GetSubclasses(), subclass => subclass.ClassId == characterClass.Id).Name);

        List<string> rules = [.. new HouseRuleRepository(_database.Connection).GetAll().Select(rule => rule.Title)];
        Assert.True(rules.IndexOf("Critical Fumbles") < rules.IndexOf("Flanking"));
    }

    [Fact]
    public void A_renamed_item_renames_its_loot_lines_and_a_deleted_item_is_gone()
    {
        var loot = new LootTableRepository(_database.Connection);
        Domain.Loot.LootTable table = loot.GetTables().Single(found => found.Name == "Goblin pockets");

        Assert.Equal("Lucky Copper Coin", Assert.Single(loot.GetEntries(table.Id)).Name);
        Assert.Contains(new ItemRepository(_database.Connection).GetAll(), item => item.Name == "Lucky Copper Coin");
    }

    [Fact]
    public void Skills_saved_by_the_skill_editor_read_as_skills()
    {
        MonsterStatBlock statBlock = new MonsterRepository(_database.Connection).FindStatBlock(userDatabase.GoblinId)!;

        Assert.Equal(Skills.All.Count, statBlock.Skills.Count);
        Assert.Equal(DmTools1UserDatabase.GoblinStealthBonus, statBlock.Skills.Single(skill => skill.SkillId == Skills.Stealth.Id).Bonus);
    }

    [Fact]
    public void A_copied_monster_has_its_own_parts()
    {
        var repository = new MonsterRepository(_database.Connection);
        MonsterStatBlock boss = repository.FindStatBlock(userDatabase.GoblinBossId)!;

        Assert.Equal(DmTools1UserDatabase.GoblinBossName, boss.Monster.Name);
        Assert.Equal(6, boss.AbilityScores.Count);
        Assert.All(boss.AllParts(), part => Assert.Equal(userDatabase.GoblinBossId, part.MonsterId));
    }

    [Fact]
    public void The_saved_fight_reads_in_initiative_order_with_its_turn_and_conditions()
    {
        var fight = new InitiativeRepository(_database.Connection).Load();

        Assert.Equal([15, 12], fight.Select(entry => entry.Initiative));
        Assert.True(fight[0].IsCurrentTurn);
        Assert.True(fight[0].IsPoisoned);
        Assert.Equal(userDatabase.GoblinId, fight[0].MonsterId);
    }

    [Fact]
    public void Player_characters_encounters_and_homebrew_read_back()
    {
        Assert.Equal(DmTools1UserDatabase.PlayerCharacterName, Assert.Single(new PlayerCharacterRepository(_database.Connection).GetAll()).Name);


        var encounters = new EncounterRepository(_database.Connection);
        var encounter = Assert.Single(encounters.GetAll());
        Assert.Equal(DmTools1UserDatabase.EncounterName, encounter.Name);
        Assert.Equal(3, Assert.Single(encounters.GetEntries(encounter.Id)).Quantity);

        Assert.Contains(new FeatRepository(_database.Connection).GetAll(), feat => feat.Name == DmTools1UserDatabase.HomebrewFeatName);
        Assert.Contains(new MonsterTypeRepository(_database.Connection).GetTypes(), type => type.Name == DmTools1UserDatabase.CustomMonsterType + " Construct");
        Assert.Contains(new LootTableRepository(_database.Connection).GetTables(), table => table.Name == "Goblin pockets");
    }

    public void Dispose() => _database.Dispose();
}
