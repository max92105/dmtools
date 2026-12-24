using System.IO.Compression;
using System.Text;
using DMTools.Domain.Monsters;
using Newtonsoft.Json;

namespace DMTools.Core.Monsters.Archive;

/// <summary>
/// Monster archives (.dmtm): a zip file of JSON lists, in DM Tools 1.x's format both ways, so that friends exchange
/// monsters whatever version each one runs. Written with Newtonsoft.Json, as 1.x writes them.
/// </summary>
public static class MonsterArchiveFormat
{
    private static readonly UTF8Encoding Utf8WithoutMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Writes the stat blocks as an archive.</summary>
    public static void Write(Stream destination, IEnumerable<MonsterStatBlock> statBlocks)
    {
        List<MonsterStatBlock> all = [.. statBlocks];
        using var archive = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);
        WriteList(archive, ArchiveFiles.Monsters, all.Select(statBlock => ArchiveWriting.Of(statBlock.Monster)));
        WriteList(archive, ArchiveFiles.Traits, all.SelectMany(statBlock => statBlock.Traits).Select(ArchiveWriting.Of));
        WriteList(archive, ArchiveFiles.Skills, all.SelectMany(statBlock => statBlock.Skills).Select(ArchiveWriting.Of));
        WriteList(archive, ArchiveFiles.AbilityScores, all.SelectMany(statBlock => statBlock.AbilityScores).Select(ArchiveWriting.Of));
        WriteList(archive, ArchiveFiles.Actions, all.SelectMany(statBlock => statBlock.Actions).Select(ArchiveWriting.Of));
        WriteList(archive, ArchiveFiles.ArmorClasses, all.SelectMany(statBlock => statBlock.ArmorClasses).Select(ArchiveWriting.Of));
        WriteList(archive, ArchiveFiles.Speeds, all.SelectMany(statBlock => statBlock.Speeds).Select(ArchiveWriting.Of));
        WriteList(archive, ArchiveFiles.Senses, all.SelectMany(statBlock => statBlock.Senses).Select(ArchiveWriting.Of));
        WriteList(archive, ArchiveFiles.DamageModifiers, all.SelectMany(statBlock => statBlock.DamageModifiers).Select(ArchiveWriting.Of));
    }

    /// <summary>
    /// The stat blocks of an archive, with new ids. A skill is found by its name, else by its id (the first archives
    /// give only the id); a monster without structured armor class, speeds, senses or damage modifiers (an archive
    /// made before they existed) gets them from its text.
    /// </summary>
    /// <exception cref="InvalidDataException">The file is not a monster archive, or a part of it cannot be read.</exception>
    public static IReadOnlyList<MonsterStatBlock> Read(Stream source)
    {
        Dictionary<string, string> files = ReadFiles(source);
        if (!files.ContainsKey(ArchiveFiles.Monsters))
        {
            throw new InvalidDataException($"This is not a DM Tools monster archive: it has no {ArchiveFiles.Monsters}.");
        }

        List<ArchiveMonster> monsters = ReadList<ArchiveMonster>(files, ArchiveFiles.Monsters);
        if (monsters.Select(monster => monster.Id).Distinct().Count() < monsters.Count)
        {
            throw new InvalidDataException("The archive has the same monster twice.");
        }

        Dictionary<Guid, Guid> newIds = monsters.ToDictionary(monster => monster.Id, _ => Guid.NewGuid());
        var reading = new ArchiveReading(newIds);

        List<AbilityScore> scores = [.. ReadList<ArchiveAbilityScore>(files, ArchiveFiles.AbilityScores).Select(reading.Of)];
        List<MonsterSkill> skills = [.. ReadList<ArchiveSkill>(files, ArchiveFiles.Skills).Select(reading.Of).OfType<MonsterSkill>()];
        List<MonsterTrait> traits = [.. ReadList<ArchiveTrait>(files, ArchiveFiles.Traits).Select(reading.Of)];
        List<MonsterAction> actions = [.. ReadList<ArchiveAction>(files, ArchiveFiles.Actions).Select(reading.Of)];
        List<ArmorClassEntry> armorClasses = [.. ReadList<ArchiveArmorClass>(files, ArchiveFiles.ArmorClasses).Select(reading.Of)];
        List<MonsterSpeed> speeds = [.. ReadList<ArchiveSpeed>(files, ArchiveFiles.Speeds).Select(reading.Of)];
        List<MonsterSense> senses = [.. ReadList<ArchiveSense>(files, ArchiveFiles.Senses).Select(reading.Of)];
        List<DamageModifier> damageModifiers = [.. ReadList<ArchiveDamageModifier>(files, ArchiveFiles.DamageModifiers).Select(reading.Of)];

        return [.. monsters.Select(archived =>
        {
            Guid id = newIds[archived.Id];
            return OldMonsterStatistics.Complete(new MonsterStatBlock(ArchiveReading.MonsterOf(archived, id))
            {
                AbilityScores = [.. scores.Where(part => part.MonsterId == id)],
                Skills = [.. skills.Where(part => part.MonsterId == id)],
                Traits = [.. traits.Where(part => part.MonsterId == id)],
                Actions = [.. actions.Where(part => part.MonsterId == id)],
                ArmorClasses = [.. armorClasses.Where(part => part.MonsterId == id)],
                Speeds = [.. speeds.Where(part => part.MonsterId == id)],
                Senses = [.. senses.Where(part => part.MonsterId == id)],
                DamageModifiers = [.. damageModifiers.Where(part => part.MonsterId == id)],
            });
        })];
    }

    private static void WriteList<TRecord>(ZipArchive archive, string fileName, IEnumerable<TRecord> records)
    {
        using var writer = new StreamWriter(archive.CreateEntry(fileName).Open(), Utf8WithoutMark);
        writer.Write(JsonConvert.SerializeObject(records.ToList()));
    }

    private static Dictionary<string, string> ReadFiles(Stream source)
    {
        using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.Name] = reader.ReadToEnd();
        }

        return files;
    }

    /// <summary>The records of one file; none when the archive does not have it (older archives have fewer files).</summary>
    private static List<TRecord> ReadList<TRecord>(Dictionary<string, string> files, string fileName)
    {
        if (!files.TryGetValue(fileName, out string? json))
        {
            return [];
        }

        try
        {
            return JsonConvert.DeserializeObject<List<TRecord>>(json) ?? [];
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"{fileName} of the archive cannot be read: {exception.Message}", exception);
        }
    }
}
