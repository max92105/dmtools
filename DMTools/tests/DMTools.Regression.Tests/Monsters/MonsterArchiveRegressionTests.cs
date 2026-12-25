using System.IO.Compression;
using DMTools.Core.Monsters;
using DMTools.TestKit;
using DMTools.TestKit.Fakes;
using DMTools.TestKit.Monsters;

namespace DMTools.Regression.Tests.Monsters;

/// <summary>
/// The monster archive format is DM Tools 1.x's: friends who have not updated yet import what DM Tools writes. The
/// reference stat block's archive was imported by DM Tools 1.x's own code (phase 7, before that code was deleted), and
/// approved file by file: the writer must keep writing exactly that.
/// </summary>
public sealed class MonsterArchiveRegressionTests
{
    [Fact]
    public void The_archive_of_a_stat_block_with_every_part_is_the_one_DM_Tools_1_imported()
    {
        var monsters = new InMemoryMonsterRepository();
        monsters.Save(ReferenceStatBlock.Create());
        var archive = new MonsterArchive(monsters, new InMemoryMonsterTypeRepository());
        using var written = new MemoryStream();

        archive.Export([ReferenceStatBlock.MonsterId], written);

        written.Position = 0;
        using var zip = new ZipArchive(written, ZipArchiveMode.Read);
        Assert.Equal(
            ["Monsters.json", "SpecialAbilities.json", "Skills.json", "Characteritics.json", "Actions.json", "ArmorClassEntries.json", "Speeds.json", "Senses.json", "DamageModifiers.json"],
            zip.Entries.Select(entry => entry.Name));
        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            using var reader = new StreamReader(entry.Open());
            ApprovedFile.Verify(reader.ReadToEnd(), "archive-reference-" + Path.GetFileNameWithoutExtension(entry.Name), "json");
        }
    }
}
