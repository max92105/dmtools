using System.IO.Compression;
using DMTools.Core.Monsters.Archive;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Tests.Monsters;

public class MonsterArchiveFormatTests
{
    [Fact]
    public void An_archive_of_DM_Tools_1_1_is_read_whole()
    {
        IReadOnlyList<MonsterStatBlock> statBlocks = Read(RecordedArchive.DmTools11);

        Assert.Equal(["Goblin", "Lich"], statBlocks.Select(statBlock => statBlock.Monster.Name));
        MonsterStatBlock goblin = statBlocks[0];
        Assert.Equal(15, goblin.Monster.ArmorClass);
        Assert.Equal(6, goblin.AbilityScores.Count);
        Assert.Equal(Skills.Stealth.Id, Assert.Single(goblin.Skills).SkillId);
        Assert.Equal(6, goblin.Skills[0].Bonus);
        Assert.Contains(goblin.Traits, trait => trait.Name == "Nimble Escape");
        Assert.Contains(goblin.Actions, action => action.Name == "Scimitar");
        Assert.Contains(statBlocks[1].Actions, action => action.IsLegendary);
        Assert.Contains(statBlocks[1].DamageModifiers, modifier => modifier.DamageType == "Necrotic" && modifier.DiceCount == 6);
    }

    [Fact]
    public void Every_imported_part_gets_a_new_id_and_belongs_to_its_monster()
    {
        foreach (MonsterStatBlock statBlock in Read(RecordedArchive.DmTools11))
        {
            Assert.All(statBlock.AllParts(), part => Assert.Equal(statBlock.Monster.Id, part.MonsterId));
        }

        Assert.NotEqual(Read(RecordedArchive.DmTools11)[0].Monster.Id, Read(RecordedArchive.DmTools11)[0].Monster.Id);
    }

    [Fact]
    public void An_archive_of_the_first_version_keeps_its_skills_found_by_id()
    {
        MonsterStatBlock dragon = Assert.Single(Read(RecordedArchive.DmTools10));

        Assert.Equal("Adult Red Dragon", dragon.Monster.Name);
        Assert.Contains(dragon.Skills, skill => skill.SkillId == Skills.Perception.Id && skill.Bonus == 13);
        Assert.Contains(dragon.Skills, skill => skill.SkillId == Skills.Stealth.Id && skill.Bonus == 6);
    }

    [Fact]
    public void An_archive_of_the_first_version_gets_its_statistics_from_the_text()
    {
        MonsterStatBlock dragon = Assert.Single(Read(RecordedArchive.DmTools10));

        Assert.Equal([(SpeedTypes.Walk, 40), (SpeedTypes.Climb, 40), (SpeedTypes.Fly, 80)], dragon.Speeds.Select(speed => (speed.SpeedType, speed.Value)));
        Assert.Contains(dragon.Senses, sense => sense.SenseType == SenseTypes.Blindsight && sense.Value == 60);
        Assert.Equal(("Fire", DamageModifierTypes.Immunity), dragon.DamageModifiers.Select(modifier => (modifier.DamageType, modifier.ModifierType)).Single());
        Assert.Equal(dragon.Monster.ArmorClass, Assert.Single(dragon.ArmorClasses).Value);
    }

    [Fact]
    public void What_is_written_reads_back_the_same()
    {
        IReadOnlyList<MonsterStatBlock> original = Read(RecordedArchive.DmTools11);
        using var archive = new MemoryStream();

        MonsterArchiveFormat.Write(archive, original);
        archive.Position = 0;
        IReadOnlyList<MonsterStatBlock> copy = MonsterArchiveFormat.Read(archive);

        Assert.Equal(Describe(original), Describe(copy));
    }

    [Fact]
    public void The_files_are_named_and_ordered_as_DM_Tools_1_writes_them()
    {
        using var archive = new MemoryStream();
        MonsterArchiveFormat.Write(archive, Read(RecordedArchive.DmTools11));
        archive.Position = 0;

        using var zip = new ZipArchive(archive, ZipArchiveMode.Read);

        Assert.Equal(
            ["Monsters.json", "SpecialAbilities.json", "Skills.json", "Characteritics.json", "Actions.json",
                "ArmorClassEntries.json", "Speeds.json", "Senses.json", "DamageModifiers.json"],
            zip.Entries.Select(entry => entry.Name));
    }

    [Fact]
    public void The_fields_DM_Tools_1_computes_are_written_its_way()
    {
        var monster = new Monster { Name = "Test" };
        MonsterStatBlock statBlock = new(monster)
        {
            AbilityScores = [new AbilityScore { MonsterId = monster.Id, AbilityId = Abilities.Dexterity.Id, Score = 9 }],
            DamageModifiers = [new DamageModifier { MonsterId = monster.Id, DamageType = "Fire", ModifierType = DamageModifierTypes.Immunity }],
            Skills = [new MonsterSkill { MonsterId = monster.Id, SkillId = Skills.Stealth.Id, Bonus = 4 }],
        };

        Dictionary<string, string> files = WrittenFiles(statBlock);

        Assert.Contains("\"Modifier\":0,", files["Characteritics.json"], StringComparison.Ordinal);
        Assert.Contains("\"DiceNotation\":\"Immune\",\"Display\":\"Fire Immunity (Immune)\"", files["DamageModifiers.json"], StringComparison.Ordinal);
        Assert.Contains("\"SkillTypeName\":\"Stealth\",\"Save\":4", files["Skills.json"], StringComparison.Ordinal);
    }

    [Fact]
    public void Skill_names_are_written_as_DM_Tools_1_stores_them()
    {
        var monster = new Monster { Name = "Thief" };
        MonsterStatBlock statBlock = new(monster) { Skills = [new MonsterSkill { MonsterId = monster.Id, SkillId = Skills.SleightOfHand.Id, Bonus = 5 }] };

        Assert.Contains("\"SkillTypeName\":\"SleightOfHand\"", WrittenFiles(statBlock)["Skills.json"], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("SleightOfHand")]
    [InlineData("Sleight of Hand")]
    [InlineData("sleight of hand")]
    public void A_skill_is_found_by_its_name_written_either_way(string name)
        => Assert.Equal(Skills.SleightOfHand, ArchiveSkillNames.Find(name));

    [Theory]
    [InlineData("[{\"Id\":\"11111111-1111-1111-1111-111111111111\"},{\"Id\":\"11111111-1111-1111-1111-111111111111\"}]", "", "twice")]
    [InlineData("[{\"Id\":\"11111111-1111-1111-1111-111111111111\"}]", "[{\"MonsterId\":\"22222222-2222-2222-2222-222222222222\"}]", "does not contain")]
    [InlineData("[{\"Id\":", "", "cannot be read")]
    public void An_archive_that_does_not_hold_together_is_refused(string monsters, string actions, string reason)
    {
        using var archive = new MemoryStream();
        using (var zip = new ZipArchive(archive, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(zip, "Monsters.json", monsters);
            if (actions.Length > 0)
            {
                WriteEntry(zip, "Actions.json", actions);
            }
        }

        archive.Position = 0;

        var exception = Assert.Throws<InvalidDataException>(() => MonsterArchiveFormat.Read(archive));
        Assert.Contains(reason, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_file_without_monsters_is_not_an_archive()
    {
        using var archive = new MemoryStream();
        using (var zip = new ZipArchive(archive, ZipArchiveMode.Create, leaveOpen: true))
        {
            zip.CreateEntry("Skills.json");
        }

        archive.Position = 0;

        Assert.Throws<InvalidDataException>(() => MonsterArchiveFormat.Read(archive));
    }

    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open());
        writer.Write(content);
    }

    private static IReadOnlyList<MonsterStatBlock> Read(string name)
    {
        using FileStream archive = RecordedArchive.Open(name);
        return MonsterArchiveFormat.Read(archive);
    }

    private static Dictionary<string, string> WrittenFiles(MonsterStatBlock statBlock)
    {
        using var archive = new MemoryStream();
        MonsterArchiveFormat.Write(archive, [statBlock]);
        archive.Position = 0;
        using var zip = new ZipArchive(archive, ZipArchiveMode.Read);
        return zip.Entries.ToDictionary(entry => entry.Name, entry => new StreamReader(entry.Open()).ReadToEnd());
    }

    /// <summary>Everything a stat block says, without the ids, which change on every read.</summary>
    private static List<string> Describe(IEnumerable<MonsterStatBlock> statBlocks) =>
    [
        .. statBlocks.SelectMany(statBlock => new[]
        {
            $"{statBlock.Monster.Name}|{statBlock.Monster.Type}|{statBlock.Monster.ArmorClass}|{statBlock.Monster.HitPoints}|{statBlock.Monster.ChallengeRating}|{statBlock.Monster.Languages}",
        }
        .Concat(statBlock.AbilityScores.Select(part => $"score {part.AbilityId} {part.Score} {part.SavingThrowBonus}"))
        .Concat(statBlock.Skills.Select(part => $"skill {part.SkillId} {part.Bonus}"))
        .Concat(statBlock.Traits.Select(part => $"trait {part.Name} {part.Description} {part.SortOrder}"))
        .Concat(statBlock.Actions.Select(part => $"action {part.Name} {part.Description} {part.IsLegendary} {part.DamageDice} {part.SortOrder}"))
        .Concat(statBlock.ArmorClasses.Select(part => $"ac {part.Label} {part.Value}"))
        .Concat(statBlock.Speeds.Select(part => $"speed {part.SpeedType} {part.Value}"))
        .Concat(statBlock.Senses.Select(part => $"sense {part.SenseType} {part.Value}"))
        .Concat(statBlock.DamageModifiers.Select(part => $"modifier {part.DamageType} {part.ModifierType} {part.DiceCount}d{part.DiceSize}"))),
    ];
}
