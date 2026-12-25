using System.IO.Compression;
using Controllers.Controllers;
using Controllers.Factories;
using Data.Constants;
using Data.DataModels.MonsterFileHelper;
using Data.Objects;
using DMTools.Core.Monsters;
using DMTools.Persistence.Repositories;
using DMTools.TestKit;
using DMTools.TestKit.Databases;
using DMTools.TestKit.Fakes;
using DMTools.TestKit.Monsters;
using Newtonsoft.Json;

namespace DMTools.Persistence.Tests.Legacy;

/// <summary>
/// A monster archive written by DM Tools 2 imports into DM Tools 1.x: read here by a frozen copy of 1.x's import code
/// (MonsterFileHelper.ImportMonsters, minus its file dialog) into 1.x's objects, then saved by 1.x's data code.
/// </summary>
[Collection(UsesDmTools1UserDatabase.Name)]
public sealed class DmTools1ReadsArchivesTests(DmTools1UserDatabase userDatabase)
{
    [Fact]
    public void DM_Tools_1_imports_an_archive_written_by_DM_Tools_2()
    {
        using var source = TemporaryDatabase.CopyOf(userDatabase.CreateCopy());
        var archive = new MonsterArchive(new MonsterRepository(source.Connection), new MonsterTypeRepository(source.Connection));
        using var exported = new MemoryStream();
        archive.Export([userDatabase.GoblinId], exported);

        using TemporaryFile target = userDatabase.CreateCopy();
        Guid importedId = ImportLikeDmTools1(exported.ToArray(), target.Path);

        string previousPath = DatabaseInfo.DatabasePath;
        DatabaseInfo.DatabasePath = target.Path;
        try
        {
            Assert.Equal(DmTools1UserDatabase.GoblinName, new MonsterFactory().GetObject(importedId).Name);
            Assert.Equal(SkillsOf(userDatabase.GoblinId, source.Connection.DatabasePath), SkillsOf(importedId, target.Path));
            Assert.Contains((Data.Constants.SkillTypes.StealthId, (short)DmTools1UserDatabase.GoblinStealthBonus), SkillsOf(importedId, target.Path));
            Assert.Equal(6, new CharacteristicFactory().GetObjectsByMonsterId(importedId).Count);
            Assert.NotEmpty(new ActionFactory().GetObjectsMonsterId(importedId));
        }
        finally
        {
            DatabaseInfo.DatabasePath = previousPath;
        }
    }

    /// <summary>The reference archive (approved in the regression tests): DM Tools 1.x imports every part of it.</summary>
    [Fact]
    public void DM_Tools_1_imports_every_part_of_the_reference_archive()
    {
        var monsters = new InMemoryMonsterRepository();
        monsters.Save(ReferenceStatBlock.Create());
        using var exported = new MemoryStream();
        new MonsterArchive(monsters, new InMemoryMonsterTypeRepository()).Export([ReferenceStatBlock.MonsterId], exported);

        using TemporaryFile target = userDatabase.CreateCopy();
        Guid id = ImportLikeDmTools1(exported.ToArray(), target.Path);

        string previousPath = DatabaseInfo.DatabasePath;
        DatabaseInfo.DatabasePath = target.Path;
        try
        {
            Monster monster = new MonsterFactory().GetObject(id);
            Assert.Equal((ReferenceStatBlock.Name, "chromatic", (short)18, (short)178, 10m), (monster.Name, monster.Subtype, monster.ArmorClass, monster.HitPoints, monster.ChallengeRating));
            List<Data.Objects.Action> actions = new ActionFactory().GetObjectsMonsterId(id);
            Assert.Equal(7, actions.Count);
            Assert.Equal((1, 1, 1, 1), (actions.Count(action => action.IsLegendary), actions.Count(action => action.IsLair), actions.Count(action => action.IsBonus), actions.Count(action => action.IsReaction)));
            Assert.Contains(SkillsOf(id, target.Path), skill => skill.SkillTypeId == Data.Constants.SkillTypes.SleightOfHandId && skill.Save == 5);
            Assert.Equal(3, SkillsOf(id, target.Path).Count);
            Assert.Equal(6, new CharacteristicFactory().GetObjectsByMonsterId(id).Count);
            Assert.Equal(2, new SpecialAbilityFactory().GetObjectsByMonsterId(id).Count);
            Assert.Equal((2, 2, 2, 2), (new SpeedFactory().GetObjectsByMonsterId(id).Count, new SenseFactory().GetObjectsByMonsterId(id).Count,
                new DamageModifierFactory().GetObjectsByMonsterId(id).Count, new ArmorClassEntryFactory().GetObjectsByMonsterId(id).Count));
            Assert.Contains(new DamageModifierFactory().GetObjectsByMonsterId(id), modifier => modifier.DiceCount == 2 && modifier.DiceSize == 6);
        }
        finally
        {
            DatabaseInfo.DatabasePath = previousPath;
        }
    }

    /// <summary>A monster's skills as DM Tools 1.x's data code reads them, in a stable order.</summary>
    private static List<(Guid SkillTypeId, short Save)> SkillsOf(Guid monsterId, string databasePath)
    {
        string previousPath = DatabaseInfo.DatabasePath;
        DatabaseInfo.DatabasePath = databasePath;
        try
        {
            return [.. new SkillFactory().GetObjectsByMonsterId(monsterId).Select(skill => (skill.SkillTypeId, skill.Save)).Order()];
        }
        finally
        {
            DatabaseInfo.DatabasePath = previousPath;
        }
    }

    /// <summary>DM Tools 1.1's import, as it was: new ids, skills found by name, every file in archive order.</summary>
    private static Guid ImportLikeDmTools1(byte[] archiveBytes, string databasePath)
    {
        string previousPath = DatabaseInfo.DatabasePath;
        DatabaseInfo.DatabasePath = databasePath;
        try
        {
            var monsterIds = new Dictionary<Guid, Guid>();
            using var archive = new ZipArchive(new MemoryStream(archiveBytes), ZipArchiveMode.Read);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                using var reader = new StreamReader(entry.Open());
                Import(entry.Name, reader.ReadToEnd(), monsterIds);
            }

            return monsterIds.Values.Single();
        }
        finally
        {
            DatabaseInfo.DatabasePath = previousPath;
        }
    }

    private static void Import(string fileName, string json, Dictionary<Guid, Guid> monsterIds)
    {
        switch (fileName)
        {
            case "Monsters.json":
                var monsters = JsonConvert.DeserializeObject<Monster[]>(json)!.ToList();
                foreach (Monster monster in monsters)
                {
                    monsterIds.Add(monster.Id, Guid.NewGuid());
                    monster.Id = monsterIds[monster.Id];
                }

                MonsterFileHelperDataController.ImportMonster(new ImportMonsterDataQuery { Monsters = monsters });
                break;
            case "SpecialAbilities.json":
                MonsterFileHelperDataController.ImportSpecialAbility(new ImportSpecialAbilityDataQuery { SpecialAbilities = Parts<SpecialAbility>(json, monsterIds, part => part.MonsterId, (part, id) => part.MonsterId = id) });
                break;
            case "Characteritics.json":
                MonsterFileHelperDataController.ImportCharacteristic(new ImportCharacteristicDataQuery { Characteristics = Parts<Characteristic>(json, monsterIds, part => part.MonsterId, (part, id) => part.MonsterId = id) });
                break;
            case "Skills.json":
                List<SkillType> skillTypes = new SkillTypeFactory().GetObjects();
                List<Skill> skills = [];
                foreach (SkillExportEntry exported in JsonConvert.DeserializeObject<SkillExportEntry[]>(json)!)
                {
                    SkillType? type = skillTypes.FirstOrDefault(found => string.Equals(found.Name, exported.SkillTypeName, StringComparison.OrdinalIgnoreCase));
                    if (type is not null)
                    {
                        skills.Add(new Skill { Id = Guid.NewGuid(), MonsterId = monsterIds[exported.MonsterId], SkillTypeId = type.Id, Save = exported.Save });
                    }
                }

                MonsterFileHelperDataController.ImportSkill(new ImportSkillDataQuery { Skills = skills });
                break;
            case "Actions.json":
                MonsterFileHelperDataController.ImportAction(new ImportActionDataQuery { Actions = Parts<Data.Objects.Action>(json, monsterIds, part => part.MonsterId, (part, id) => part.MonsterId = id) });
                break;
            case "ArmorClassEntries.json":
                MonsterFileHelperDataController.ImportArmorClassEntry(new ImportArmorClassEntryDataQuery { ArmorClassEntries = Parts<ArmorClassEntry>(json, monsterIds, part => part.MonsterId, (part, id) => part.MonsterId = id) });
                break;
            case "Speeds.json":
                MonsterFileHelperDataController.ImportSpeed(new ImportSpeedDataQuery { Speeds = Parts<Speed>(json, monsterIds, part => part.MonsterId, (part, id) => part.MonsterId = id) });
                break;
            case "Senses.json":
                MonsterFileHelperDataController.ImportSense(new ImportSenseDataQuery { Senses = Parts<Sense>(json, monsterIds, part => part.MonsterId, (part, id) => part.MonsterId = id) });
                break;
            case "DamageModifiers.json":
                MonsterFileHelperDataController.ImportDamageModifier(new ImportDamageModifierDataQuery { DamageModifiers = Parts<DamageModifier>(json, monsterIds, part => part.MonsterId, (part, id) => part.MonsterId = id) });
                break;
        }
    }

    /// <summary>The parts of one file, each with a new id and its monster's new id.</summary>
    private static List<TPart> Parts<TPart>(string json, Dictionary<Guid, Guid> monsterIds, Func<TPart, Guid> monsterIdOf, Action<TPart, Guid> setMonsterId)
        where TPart : ObjectBase
    {
        List<TPart> parts = JsonConvert.DeserializeObject<TPart[]>(json)!.ToList();
        foreach (TPart part in parts)
        {
            part.Id = Guid.NewGuid();
            setMonsterId(part, monsterIds[monsterIdOf(part)]);
        }

        return parts;
    }
}
