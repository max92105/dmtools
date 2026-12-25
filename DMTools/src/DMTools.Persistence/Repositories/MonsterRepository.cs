using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Domain;
using DMTools.Domain.Monsters;
using DMTools.Persistence.Documents;
using LiteDB;

namespace DMTools.Persistence.Repositories;

internal sealed class MonsterRepository(DatabaseConnection connection) : IMonsterRepository
{
    private static readonly Dictionary<Guid, int> AbilityPositions = PositionsOf(Abilities.All.Select(ability => ability.Id));
    private static readonly Dictionary<Guid, int> SkillPositions = PositionsOf(Skills.All.Select(skill => skill.Id));

    public IReadOnlyList<Monster> GetAll() =>
        connection.Read(database => database.Monsters().FindAll().OrderBy(monster => monster.Name, TextOrder.Names).ToList());

    public IReadOnlyList<Monster> SearchByName(string text) =>
        GetAll().Where(monster => monster.Name.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList();

    public MonsterStatBlock? FindStatBlock(Guid monsterId) =>
        connection.Read(database =>
        {
            Monster? monster = database.Monsters().FindById(monsterId);
            return monster is null ? null : LoadStatBlock(database, monster);
        });

    public IReadOnlyList<LibraryEntry<MonsterAction>> GetActionLibrary() =>
        connection.Read(database => LibraryOf(database, database.MonsterActions(), action => action.Name));

    public IReadOnlyList<LibraryEntry<MonsterTrait>> GetTraitLibrary() =>
        connection.Read(database => LibraryOf(database, database.MonsterTraits(), trait => trait.Name));

    public void Save(MonsterStatBlock statBlock) => SaveAll([statBlock]);

    public void SaveAll(IReadOnlyList<MonsterStatBlock> statBlocks)
    {
        foreach (MonsterStatBlock statBlock in statBlocks)
        {
            PrepareForSaving(statBlock);
        }

        connection.Write(database =>
        {
            foreach (MonsterStatBlock statBlock in statBlocks)
            {
                Write(database, statBlock);
            }
        });
    }

    /// <summary>Checks the stat block and numbers its parts in their order.</summary>
    private static void PrepareForSaving(MonsterStatBlock statBlock)
    {
        EnsurePartsBelongToTheMonster(statBlock);

        // Monster archives keep these numbers in 16 bits: a monster that does not fit could not be given to a friend.
        ArchiveNumberLimits.EnsureFits(statBlock);
        statBlock.Traits.NumberInOrder();
        statBlock.Actions.OrderBy(action => action.IsMultiattack() ? 0 : 1).NumberInOrder();
        statBlock.Speeds.NumberInOrder();
        statBlock.Senses.NumberInOrder();
        statBlock.DamageModifiers.NumberInOrder();
        statBlock.ArmorClasses.NumberInOrder();
        KeepMainArmorClass(statBlock);
    }

    private static void Write(ILiteDatabase database, MonsterStatBlock statBlock)
    {
        Guid monsterId = statBlock.Monster.Id;
        database.Monsters().Upsert(statBlock.Monster);
        ReplaceParts(database.AbilityScores(), monsterId, statBlock.AbilityScores);
        ReplaceParts(database.MonsterSkills(), monsterId, statBlock.Skills);
        ReplaceParts(database.MonsterTraits(), monsterId, statBlock.Traits);
        ReplaceParts(database.MonsterActions(), monsterId, statBlock.Actions);
        ReplaceParts(database.MonsterSpeeds(), monsterId, statBlock.Speeds);
        ReplaceParts(database.MonsterSenses(), monsterId, statBlock.Senses);
        ReplaceParts(database.DamageModifiers(), monsterId, statBlock.DamageModifiers);
        ReplaceParts(database.ArmorClassEntries(), monsterId, statBlock.ArmorClasses);
    }

    public void Delete(Guid monsterId) =>
        connection.Write(database =>
        {
            database.Monsters().Delete(monsterId);
            DeleteParts(database.AbilityScores(), monsterId);
            DeleteParts(database.MonsterSkills(), monsterId);
            DeleteParts(database.MonsterTraits(), monsterId);
            DeleteParts(database.MonsterActions(), monsterId);
            DeleteParts(database.MonsterSpeeds(), monsterId);
            DeleteParts(database.MonsterSenses(), monsterId);
            DeleteParts(database.DamageModifiers(), monsterId);
            DeleteParts(database.ArmorClassEntries(), monsterId);
        });

    private static MonsterStatBlock LoadStatBlock(ILiteDatabase database, Monster monster) =>
        new(monster)
        {
            AbilityScores = [.. PartsOf(database.AbilityScores(), monster.Id).OrderBy(score => PositionOfAbility(score.AbilityId))],
            Skills = [.. PartsOf(database.MonsterSkills(), monster.Id).OrderBy(skill => PositionOfSkill(skill.SkillId))],
            Traits = InOrder(PartsOf(database.MonsterTraits(), monster.Id)),
            Actions = [.. PartsOf(database.MonsterActions(), monster.Id).OrderBy(action => action.IsMultiattack() ? 0 : 1).ThenBy(action => action.SortOrder)],
            Speeds = InOrder(PartsOf(database.MonsterSpeeds(), monster.Id)),
            Senses = InOrder(PartsOf(database.MonsterSenses(), monster.Id)),
            DamageModifiers = InOrder(PartsOf(database.DamageModifiers(), monster.Id)),
            ArmorClasses = InOrder(PartsOf(database.ArmorClassEntries(), monster.Id)),
        };

    private static List<LibraryEntry<TPart>> LibraryOf<TPart>(ILiteDatabase database, ILiteCollection<TPart> parts, Func<TPart, string> nameOf)
        where TPart : IMonsterPart
    {
        Dictionary<Guid, string> names = database.Monsters().FindAll().ToDictionary(monster => monster.Id, monster => monster.Name);
        return
        [
            .. parts.FindAll()
                .Select(part => new LibraryEntry<TPart>(names.GetValueOrDefault(part.MonsterId, ""), part))
                .OrderBy(entry => entry.MonsterName, TextOrder.Names)
                .ThenBy(entry => nameOf(entry.Part), TextOrder.Names),
        ];
    }

    private static IEnumerable<TPart> PartsOf<TPart>(ILiteCollection<TPart> parts, Guid monsterId)
        where TPart : IMonsterPart => parts.Find(part => part.MonsterId == monsterId);

    private static List<TPart> InOrder<TPart>(IEnumerable<TPart> parts)
        where TPart : IOrdered => [.. parts.OrderBy(part => part.SortOrder)];

    private static int PositionOfAbility(Guid abilityId) => PositionOrLast(AbilityPositions, abilityId);

    private static int PositionOfSkill(Guid skillId) => PositionOrLast(SkillPositions, skillId);

    // An id the lists don't know goes last rather than failing.
    private static int PositionOrLast(Dictionary<Guid, int> positions, Guid id) =>
        positions.TryGetValue(id, out int position) ? position : int.MaxValue;

    private static Dictionary<Guid, int> PositionsOf(IEnumerable<Guid> ids) =>
        ids.Select((id, position) => (id, position)).ToDictionary(pair => pair.id, pair => pair.position);

    private static void EnsurePartsBelongToTheMonster(MonsterStatBlock statBlock)
    {
        if (statBlock.AllParts().Any(part => part.MonsterId != statBlock.Monster.Id))
        {
            throw new ArgumentException($"Every part must belong to the monster {statBlock.Monster.Id}.", nameof(statBlock));
        }
    }

    // The monster's armor class shown in lists is a copy of its main armor class.
    private static void KeepMainArmorClass(MonsterStatBlock statBlock)
    {
        if (ArmorClassEntry.MainValueOf(statBlock.ArmorClasses) is { } mainArmorClass)
        {
            statBlock.Monster.ArmorClass = mainArmorClass;
        }
    }

    private static void ReplaceParts<TPart>(ILiteCollection<TPart> collection, Guid monsterId, IReadOnlyList<TPart> parts)
        where TPart : IMonsterPart
    {
        HashSet<Guid> kept = [.. parts.Select(part => part.Id)];
        foreach (Guid removedId in PartsOf(collection, monsterId).Select(part => part.Id).Where(id => !kept.Contains(id)).ToList())
        {
            collection.Delete(removedId);
        }

        collection.Upsert(parts);
    }

    private static void DeleteParts<TPart>(ILiteCollection<TPart> collection, Guid monsterId)
        where TPart : IMonsterPart => collection.DeleteMany(part => part.MonsterId == monsterId);
}
