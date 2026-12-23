using DMTools.Domain;
using DMTools.Domain.Monsters;
using DMTools.Domain.Monsters.Text;
using DMTools.Domain.Rules;
using DMTools.Persistence.Documents;
using LiteDB;

namespace DMTools.Migrations;

/// <summary>
/// Gives monsters made before their statistics were structured (DM Tools 1.0, or a monster archive of that time) their
/// armor class entry, speeds, senses and damage modifiers, read from their old text fields. A kind of statistic the
/// monster already has is left as it is.
/// </summary>
public static class MonsterStatisticsBackfill
{
    /// <summary>Completes the monsters of <paramref name="monsterIds"/>, or all monsters; returns how many were completed.</summary>
    public static int Apply(ILiteDatabase database, IReadOnlyCollection<Guid>? monsterIds = null)
    {
        var existing = new ExistingStatistics(database);
        int completed = 0;
        foreach (Monster monster in MonstersToCheck(database, monsterIds))
        {
            completed += Complete(database, monster, existing) ? 1 : 0;
        }

        return completed;
    }

    private static IEnumerable<Monster> MonstersToCheck(ILiteDatabase database, IReadOnlyCollection<Guid>? monsterIds) =>
        monsterIds is null
            ? database.Monsters().FindAll()
            : monsterIds.Select(id => database.Monsters().FindById(id)).OfType<Monster>();

    private static bool Complete(ILiteDatabase database, Monster monster, ExistingStatistics existing)
    {
        List<ArmorClassEntry> armorClasses = existing.HasArmorClass(monster.Id) || monster.ArmorClass <= 0
            ? []
            : [new ArmorClassEntry { MonsterId = monster.Id, Value = monster.ArmorClass }];
        List<MonsterSpeed> speeds = existing.HasSpeeds(monster.Id) ? [] : [.. SpeedText.Parse(monster.Id, monster.Speed)];
        List<MonsterSense> senses = existing.HasSenses(monster.Id) ? [] : [.. SenseText.Parse(monster.Id, monster.Senses)];
        List<DamageModifier> damageModifiers = existing.HasDamageModifiers(monster.Id) ? [] : DamageModifiersOf(monster);

        speeds.NumberInOrder();
        senses.NumberInOrder();
        damageModifiers.NumberInOrder();
        int added = database.ArmorClassEntries().InsertBulk(armorClasses)
            + database.MonsterSpeeds().InsertBulk(speeds)
            + database.MonsterSenses().InsertBulk(senses)
            + database.DamageModifiers().InsertBulk(damageModifiers);
        return added > 0;
    }

    private static List<DamageModifier> DamageModifiersOf(Monster monster)
    {
        Dice dice = DamageModifierDice.DefaultFor(monster.ChallengeRating);
        Dice noDice = new(0, 0);
        return
        [
            .. DamageTypeText.Parse(monster.DamageVulnerabilities).Select(type => Modifier(monster, type, DamageModifierTypes.Vulnerability, dice)),
            .. DamageTypeText.Parse(monster.DamageResistances).Select(type => Modifier(monster, type, DamageModifierTypes.Resistance, dice)),
            .. DamageTypeText.Parse(monster.DamageImmunities).Select(type => Modifier(monster, type, DamageModifierTypes.Immunity, noDice)),
        ];
    }

    private static DamageModifier Modifier(Monster monster, string damageType, string modifierType, Dice dice) =>
        new()
        {
            MonsterId = monster.Id,
            DamageType = damageType,
            ModifierType = modifierType,
            DiceCount = dice.Count,
            DiceSize = dice.Size,
        };

    /// <summary>Which monsters already have each kind of statistic: one query per collection, not per monster.</summary>
    private sealed class ExistingStatistics(ILiteDatabase database)
    {
        private readonly HashSet<Guid> _withArmorClass = MonstersWith(database.ArmorClassEntries());
        private readonly HashSet<Guid> _withSpeeds = MonstersWith(database.MonsterSpeeds());
        private readonly HashSet<Guid> _withSenses = MonstersWith(database.MonsterSenses());
        private readonly HashSet<Guid> _withDamageModifiers = MonstersWith(database.DamageModifiers());

        public bool HasArmorClass(Guid monsterId) => _withArmorClass.Contains(monsterId);

        public bool HasSpeeds(Guid monsterId) => _withSpeeds.Contains(monsterId);

        public bool HasSenses(Guid monsterId) => _withSenses.Contains(monsterId);

        public bool HasDamageModifiers(Guid monsterId) => _withDamageModifiers.Contains(monsterId);

        private static HashSet<Guid> MonstersWith<TPart>(ILiteCollection<TPart> parts)
            where TPart : IMonsterPart => [.. parts.FindAll().Select(part => part.MonsterId)];
    }
}
