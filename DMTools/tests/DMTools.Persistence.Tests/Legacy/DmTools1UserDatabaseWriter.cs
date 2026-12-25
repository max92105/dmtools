using Controllers.Controllers;
using Controllers.Factories;
using Data.Constants;
using Data.DataModels.SkillWindow;
using DMTools.TestKit;
using DMTools.TestKit.Databases;
using LegacyAction = Data.Objects.Action;
using LegacyEncounterEntry = Data.Objects.EncounterEntry;
using LegacyFeat = Data.Objects.Feat;
using LegacyInitiativeEntry = Data.Objects.InitiativeEntry;
using LegacyItem = Data.Objects.Item;
using LegacyLootTable = Data.Objects.LootTable;
using LegacyLootTableEntry = Data.Objects.LootTableEntry;
using LegacySpecialAbility = Data.Objects.SpecialAbility;
using LegacyType = Data.Objects.Type;

namespace DMTools.Persistence.Tests.Legacy;

/// <summary>
/// Writes a user's work through DM Tools 1.x's own data code (the WPF app's controllers) on a copy of the shipped
/// database: what <c>RecordDmTools1Documents</c> recorded into <c>DmTools1UserDocuments.json</c>, before that code was
/// deleted (phase 7). Every way the WPF app wrote documents: the monster editor and its windows, the skill window, a copy,
/// characters, encounters, a fight, feats, races, classes, house rules, types, items and loot tables.
/// </summary>
public sealed class DmTools1UserDatabaseWriter : IDisposable
{
    private readonly TemporaryFile _file = ShippedDatabase.CreateCopy();

    public DmTools1UserDatabaseWriter()
    {
        // The legacy data code works on one static path; this fixture is created once, before its tests run.
        DatabaseInfo.DatabasePath = _file.Path;
        GoblinId = WriteGoblin();
        GoblinBossId = WriteCopyOfGoblin();
        WriteSkillsFromTheSkillEditor(GoblinId);
        WritePlayerCharacter();
        WriteEncounter();
        WriteSavedFight();
        WriteHomebrew();
        WriteMonsterListsFromTheEditorWindows(GoblinId);
        WriteRaceClassAndHouseRules();
        RenameAndDelete();
    }

    public string Path => _file.Path;

    public Guid GoblinId { get; }

    public Guid GoblinBossId { get; }

    /// <summary>A copy for one test: tests run in parallel and LiteDB locks the file it opens.</summary>
    public TemporaryFile CreateCopy() => TemporaryFile.CopyOf(_file.Path);

    public void Dispose() => _file.Dispose();

    private static Guid WriteGoblin()
    {
        var model = MonsterEditionPageDataController.LoadNewMonster();
        Guid monsterId = model.Monster.Id;
        model.Monster.Name = DmTools1UserDatabase.GoblinName;
        model.Monster.Subtype = null;
        model.Monster.ChallengeRating = 0.25m;
        model.Monster.HitPoints = 7;
        model.Dexterity.Score = 14;
        model.Strength.Score = 8;
        model.Languages.Add("Common");
        model.Languages.Add("Goblin");
        model.Actions.Add(new LegacyAction { Id = Guid.NewGuid(), MonsterId = monsterId, Name = "Scimitar", AttackBonus = 4, DamageDice = "1d6", DamageBonus = 2, DamageType = "slashing" });
        model.Actions.Add(new LegacyAction { Id = Guid.NewGuid(), MonsterId = monsterId, Name = "Multiattack", Description = "The goblin makes two attacks." });
        model.SpecialAbilities.Add(new LegacySpecialAbility { Id = Guid.NewGuid(), MonsterId = monsterId, Name = "Nimble Escape", Description = "Disengage or Hide as a bonus action." });
        MonsterEditionPageDataController.Save(model);
        return monsterId;
    }

    private Guid WriteCopyOfGoblin()
    {
        var model = MonsterEditionPageDataController.LoadMonster(GoblinId);
        MonsterEditionPageDataController.Copy(model);
        model.Monster.Name = DmTools1UserDatabase.GoblinBossName;
        MonsterEditionPageDataController.Save(model);
        return model.Monster.Id;
    }

    // As the skill editor does: every skill shown, the edited one with a bonus, all saved as DisplaySkill.
    private static void WriteSkillsFromTheSkillEditor(Guid monsterId)
    {
        var model = SkillWindowDataController.Load(monsterId);
        model.DisplaySkills.First(skill => skill.SkillTypeId == SkillTypes.StealthId).Save = DmTools1UserDatabase.GoblinStealthBonus;
        SkillWindowDataController.SaveSkill(new SaveSkillDataQuery { DisplaySkills = [.. model.DisplaySkills] });
    }

    private static void WritePlayerCharacter()
    {
        var model = PcEditionPageDataController.LoadNewPlayerCharacter();
        model.PlayerCharacter.Name = DmTools1UserDatabase.PlayerCharacterName;
        model.PlayerCharacter.Level = 5;
        PcEditionPageDataController.Save(model);
    }

    private void WriteEncounter() =>
        EncounterBuilderPageDataController.SaveEncounter(Guid.Empty, DmTools1UserDatabase.EncounterName,
            [new LegacyEncounterEntry { MonsterId = GoblinId, MonsterName = DmTools1UserDatabase.GoblinName, Quantity = 3 }]);

    private void WriteSavedFight() =>
        new InitiativeStateFactory().SaveState(
        [
            new LegacyInitiativeEntry { MonsterId = GoblinId, Name = "1 - " + DmTools1UserDatabase.GoblinName, Initiative = 15, HitPoints = 5, MaxHitPoints = 7, ItsTurn = true, IsPoisoned = true, Wave = 1 },
            new LegacyInitiativeEntry { Name = DmTools1UserDatabase.PlayerCharacterName, Initiative = 12 },
        ]);

    private static void WriteHomebrew()
    {
        FeatsDataController.SaveFeat(new LegacyFeat { Id = Guid.NewGuid(), Name = DmTools1UserDatabase.HomebrewFeatName, Source = "Homebrew", Description = "Something new." });
        ConfigurationPageDataController.SaveType(new LegacyType { Id = Guid.NewGuid(), Name = DmTools1UserDatabase.CustomMonsterType });

        var item = new LegacyItem { Id = Guid.NewGuid(), Name = "Lucky Coin", Category = "Wondrous Item", Rarity = "Common" };
        LootGeneratorDataController.SaveItem(item);
        var table = new LegacyLootTable { Id = Guid.NewGuid(), Name = "Goblin pockets" };
        LootGeneratorDataController.SaveTable(table);
        LootGeneratorDataController.SaveEntry(new LegacyLootTableEntry { Id = Guid.NewGuid(), LootTableId = table.Id, ItemId = item.Id, Name = item.Name, Weight = 1, Quantity = "1" });
    }

    // As the speed, sense, armor class and damage modifier windows do: the lists edited, then the monster saved.
    private static void WriteMonsterListsFromTheEditorWindows(Guid monsterId)
    {
        var model = MonsterEditionPageDataController.LoadMonster(monsterId);
        model.Speeds.Add(new Data.Objects.Speed { Id = Guid.NewGuid(), MonsterId = monsterId, SpeedType = "Climb", Value = 20, SortOrder = 1 });
        model.Senses.Add(new Data.Objects.Sense { Id = Guid.NewGuid(), MonsterId = monsterId, SenseType = "Darkvision", Value = 60 });
        model.ArmorClassEntries.Add(new Data.Objects.ArmorClassEntry { Id = Guid.NewGuid(), MonsterId = monsterId, Label = "shield", Value = 17, SortOrder = 1 });
        model.DamageModifiers.Add(new Data.Objects.DamageModifier { Id = Guid.NewGuid(), MonsterId = monsterId, DamageType = "Fire", ModifierType = "Resistance" });
        model.DamageModifiers.Add(new Data.Objects.DamageModifier { Id = Guid.NewGuid(), MonsterId = monsterId, DamageType = "Piercing", ModifierType = "Vulnerability", DiceCount = 1, DiceSize = 4, SortOrder = 1 });
        MonsterEditionPageDataController.Save(model);
    }

    private static void WriteRaceClassAndHouseRules()
    {
        var race = new Data.Objects.Race { Id = Guid.NewGuid(), Name = "Homebrew Race", Description = "Small folk.", SortOrder = 99 };
        RacesDataController.SaveRace(race);
        RacesDataController.SaveTrait(new Data.Objects.RaceTrait { Id = Guid.NewGuid(), RaceId = race.Id, Name = "Nimble", Description = "You move through larger creatures.", SortOrder = 0 });

        var characterClass = new Data.Objects.CharacterClass
        {
            Id = Guid.NewGuid(),
            Name = "Homebrew Class",
            Source = "Homebrew",
            HitDie = 8,
            SubclassTitle = "Path",
            SavingThrows = "Dexterity, Wisdom",
            Description = "A wanderer.",
            Columns = [new Data.Objects.ClassTableColumn { Name = "Ki", Values = ["—", "2", "3"] }],
            Features = [new Data.Objects.ClassFeature { Level = 1, Name = "Wander", Description = "You wander.", GainsSubclassFeature = false }],
        };
        ClassesDataController.SaveClass(characterClass);
        ClassesDataController.SaveSubclass(new Data.Objects.Subclass
        {
            Id = Guid.NewGuid(),
            ClassId = characterClass.Id,
            Name = "Path of Roads",
            ShortName = "Roads",
            Source = "Homebrew",
            Features = [new Data.Objects.ClassFeature { Level = 3, Name = "Road Sense", Description = "You never get lost." }],
        });

        var first = new Data.Objects.HouseRule { Id = Guid.NewGuid(), Title = "Flanking", Content = "## Optional\nAdvantage when flanking." };
        var second = new Data.Objects.HouseRule { Id = Guid.NewGuid(), Title = "Critical Fumbles", Content = "A natural 1 drops the weapon." };
        HouseRulesDataController.SaveRule(first);
        HouseRulesDataController.SaveRule(second);
        HouseRulesDataController.SaveOrder([second, first]);
    }

    // A type renamed in the configuration, an item renamed (its loot lines follow), and a shipped item deleted.
    private static void RenameAndDelete()
    {
        var type = ConfigurationPageDataController.LoadMonsterTypes().Single(found => found.Name == DmTools1UserDatabase.CustomMonsterType);
        type.Name = DmTools1UserDatabase.CustomMonsterType + " Construct";
        ConfigurationPageDataController.SaveType(type);

        var lucky = LootGeneratorDataController.LoadItems().Single(item => item.Name == "Lucky Coin");
        lucky.Name = "Lucky Copper Coin";
        LootGeneratorDataController.SaveItem(lucky);

        var shipped = LootGeneratorDataController.LoadItems().First(item => item.Source == "DMG");
        LootGeneratorDataController.DeleteItem(shipped.Id);
    }
}
