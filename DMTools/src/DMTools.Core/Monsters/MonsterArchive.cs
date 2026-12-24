using DMTools.Core.Monsters.Archive;
using DMTools.Core.Persistence;
using DMTools.Domain;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Monsters;

/// <summary>Exports monsters to an archive file (.dmtm) and imports the monsters of one, as new monsters.</summary>
public sealed class MonsterArchive(IMonsterRepository monsters, IMonsterTypeRepository monsterTypes)
{
    /// <summary>The extension of a monster archive.</summary>
    public const string FileExtension = ".dmtm";

    /// <summary>Writes the monsters to <paramref name="archive"/>; returns how many were written (a deleted one is skipped).</summary>
    public int Export(IEnumerable<Guid> monsterIds, Stream archive)
    {
        List<MonsterStatBlock> statBlocks = [.. monsterIds.Select(monsters.FindStatBlock).OfType<MonsterStatBlock>()];
        MonsterArchiveFormat.Write(archive, statBlocks);
        return statBlocks.Count;
    }

    /// <summary>
    /// Adds the monsters of <paramref name="archive"/> as new monsters, all of them or none. Their types and subtypes take
    /// the casing of the lists, and a type or subtype the lists lack is added to them once the monsters are saved.
    /// </summary>
    /// <returns>The imported monsters.</returns>
    /// <exception cref="InvalidDataException">The file is not a monster archive, has no monster, or a number does not fit; nothing is imported.</exception>
    public IReadOnlyList<Monster> Import(Stream archive)
    {
        IReadOnlyList<MonsterStatBlock> statBlocks = MonsterArchiveFormat.Read(archive);
        if (statBlocks.Count == 0)
        {
            throw new InvalidDataException("The archive has no monster.");
        }

        List<string> problems = [.. statBlocks.SelectMany(DmTools1NumberLimits.Problems)];
        if (problems.Count > 0)
        {
            throw new InvalidDataException("Nothing was imported: these numbers are too large (the most is 32,767): " + string.Join("; ", problems));
        }

        var types = new LookupList(monsterTypes.GetTypes());
        var subtypes = new LookupList(monsterTypes.GetSubtypes());
        foreach (MonsterStatBlock statBlock in statBlocks)
        {
            statBlock.Monster.Type = types.NameFor(statBlock.Monster.Type);
            statBlock.Monster.Subtype = subtypes.NameFor(statBlock.Monster.Subtype);
        }

        monsters.SaveAll(statBlocks);
        types.Added.ForEach(monsterTypes.SaveType);
        subtypes.Added.ForEach(monsterTypes.SaveSubtype);

        return [.. statBlocks.Select(statBlock => statBlock.Monster)];
    }

    /// <summary>A list of names (monster types or subtypes) that a name is matched against, ignoring case.</summary>
    private sealed class LookupList(IEnumerable<LookupEntry> entries)
    {
        private readonly Dictionary<string, string> _names = entries
            .GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Name, StringComparer.OrdinalIgnoreCase);

        /// <summary>The names the list lacked, as written: to add to it.</summary>
        public List<LookupEntry> Added { get; } = [];

        /// <summary>The list's spelling of the name; a name the list lacks is added as written.</summary>
        public string NameFor(string name)
        {
            string trimmed = name.Trim();
            if (trimmed.Length == 0)
            {
                return trimmed;
            }

            if (!_names.TryGetValue(trimmed, out string? listed))
            {
                Added.Add(new LookupEntry { Name = trimmed });
                _names[trimmed] = listed = trimmed;
            }

            return listed;
        }
    }
}
