using Controllers.Controllers;
using Controllers.Factories;
using Data.Constants;
using Data.DataModels.SkillWindow;
using DMTools.TestKit;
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
/// A user database as DM Tools 1.x leaves it: the shipped database, then a user's work done through DM Tools 1.x's own
/// data code (the legacy controllers), made once per test run. The new mapping is tested on real documents:
/// change-tracking fields, empty text stored as null, skills saved with their screen type (<c>_type</c>), a copied
/// monster, a saved fight...
/// </summary>
public sealed class DmTools1UserDatabase : IDisposable
{
    public const string GoblinName = "Legacy Goblin";
    public const string GoblinBossName = "Legacy Goblin Boss";
    public const int GoblinStealthBonus = 6;
    public const string PlayerCharacterName = "Aria";
    public const string EncounterName = "Ambush";
    public const string HomebrewFeatName = "Homebrew Feat";
    public const string CustomMonsterType = "Clockwork";

    private readonly TemporaryFile _file = ShippedDatabase.CreateCopy();

    public DmTools1UserDatabase()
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
    }

    public Guid GoblinId { get; }

    public Guid GoblinBossId { get; }

    /// <summary>A copy for one test: tests run in parallel and LiteDB locks the file it opens.</summary>
    public TemporaryFile CreateCopy() => TemporaryFile.CopyOf(_file.Path);

    public void Dispose() => _file.Dispose();

    private static Guid WriteGoblin()
    {
        var model = MonsterEditionPageDataController.LoadNewMonster();
        Guid monsterId = model.Monster.Id;
        model.Monster.Name = GoblinName;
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
        model.Monster.Name = GoblinBossName;
        MonsterEditionPageDataController.Save(model);
        return model.Monster.Id;
    }

    // As the skill editor does: every skill shown, the edited one with a bonus, all saved as DisplaySkill.
    private static void WriteSkillsFromTheSkillEditor(Guid monsterId)
    {
        var model = SkillWindowDataController.Load(monsterId);
        model.DisplaySkills.First(skill => skill.SkillTypeId == SkillTypes.StealthId).Save = GoblinStealthBonus;
        SkillWindowDataController.SaveSkill(new SaveSkillDataQuery { DisplaySkills = [.. model.DisplaySkills] });
    }

    private static void WritePlayerCharacter()
    {
        var model = PcEditionPageDataController.LoadNewPlayerCharacter();
        model.PlayerCharacter.Name = PlayerCharacterName;
        model.PlayerCharacter.Level = 5;
        PcEditionPageDataController.Save(model);
    }

    private void WriteEncounter() =>
        EncounterBuilderPageDataController.SaveEncounter(Guid.Empty, EncounterName,
            [new LegacyEncounterEntry { MonsterId = GoblinId, MonsterName = GoblinName, Quantity = 3 }]);

    private void WriteSavedFight() =>
        new InitiativeStateFactory().SaveState(
        [
            new LegacyInitiativeEntry { MonsterId = GoblinId, Name = "1 - " + GoblinName, Initiative = 15, HitPoints = 5, MaxHitPoints = 7, ItsTurn = true, IsPoisoned = true, Wave = 1 },
            new LegacyInitiativeEntry { Name = PlayerCharacterName, Initiative = 12 },
        ]);

    private static void WriteHomebrew()
    {
        FeatsDataController.SaveFeat(new LegacyFeat { Id = Guid.NewGuid(), Name = HomebrewFeatName, Source = "Homebrew", Description = "Something new." });
        ConfigurationPageDataController.SaveType(new LegacyType { Id = Guid.NewGuid(), Name = CustomMonsterType });

        var item = new LegacyItem { Id = Guid.NewGuid(), Name = "Lucky Coin", Category = "Wondrous Item", Rarity = "Common" };
        LootGeneratorDataController.SaveItem(item);
        var table = new LegacyLootTable { Id = Guid.NewGuid(), Name = "Goblin pockets" };
        LootGeneratorDataController.SaveTable(table);
        LootGeneratorDataController.SaveEntry(new LegacyLootTableEntry { Id = Guid.NewGuid(), LootTableId = table.Id, ItemId = item.Id, Name = item.Name, Weight = 1, Quantity = "1" });
    }
}
