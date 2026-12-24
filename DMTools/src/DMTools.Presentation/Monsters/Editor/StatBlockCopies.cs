using DMTools.Domain.Monsters;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>Copies of a stat block that can be saved as another monster.</summary>
public static class StatBlockCopies
{
    /// <summary>The same monster and parts under new ids, every part belonging to the new monster.</summary>
    public static MonsterStatBlock WithNewIds(MonsterStatBlock statBlock)
    {
        MonsterStatBlock copy = Copies.Of(statBlock);
        copy.Monster.Id = Guid.NewGuid();
        Guid monsterId = copy.Monster.Id;
        Renew(copy.AbilityScores, part => part.Id = Guid.NewGuid(), monsterId);
        Renew(copy.Skills, part => part.Id = Guid.NewGuid(), monsterId);
        Renew(copy.Traits, part => part.Id = Guid.NewGuid(), monsterId);
        Renew(copy.Actions, part => part.Id = Guid.NewGuid(), monsterId);
        Renew(copy.Speeds, part => part.Id = Guid.NewGuid(), monsterId);
        Renew(copy.Senses, part => part.Id = Guid.NewGuid(), monsterId);
        Renew(copy.DamageModifiers, part => part.Id = Guid.NewGuid(), monsterId);
        Renew(copy.ArmorClasses, part => part.Id = Guid.NewGuid(), monsterId);
        return copy;
    }

    // IMonsterPart's id is read only; each part type sets its own.
    private static void Renew<TPart>(IEnumerable<TPart> parts, Action<TPart> giveNewId, Guid monsterId)
        where TPart : IMonsterPart
    {
        foreach (TPart part in parts)
        {
            giveNewId(part);
            part.MonsterId = monsterId;
        }
    }
}
