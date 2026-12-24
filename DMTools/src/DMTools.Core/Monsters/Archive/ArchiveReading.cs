using DMTools.Domain.Monsters;

namespace DMTools.Core.Monsters.Archive;

/// <summary>
/// DM Tools 1.x's archive objects as domain parts, each with a new id and belonging to its monster's new id: an
/// imported monster never replaces one already in the database.
/// </summary>
/// <param name="newMonsterIds">The new id of each monster of the archive, by its id in the archive.</param>
internal sealed class ArchiveReading(IReadOnlyDictionary<Guid, Guid> newMonsterIds)
{
    public static Monster MonsterOf(ArchiveMonster monster, Guid newId) => new()
    {
        Id = newId,
        Name = monster.Name ?? "",
        Size = monster.Size ?? "",
        Type = monster.Type ?? "",
        Subtype = monster.Subtype ?? "",
        Alignment = monster.Alignment ?? "",
        ArmorClass = monster.ArmorClass,
        HitPoints = monster.HitPoints,
        HitDice = monster.HitDice ?? "",
        Speed = monster.Speed ?? "",
        DamageVulnerabilities = monster.DamageVulnerabilities ?? "",
        DamageResistances = monster.DamageResistances ?? "",
        DamageImmunities = monster.DamageImmunities ?? "",
        ConditionImmunities = monster.ConditionImmunities ?? "",
        Senses = monster.Senses ?? "",
        Languages = monster.Languages ?? "",
        ChallengeRating = monster.ChallengeRating,
        ProficiencyBonus = monster.ProficiencyBonus,
        Source = monster.Source ?? "",
        LegendaryActionCount = monster.LegendaryActionCount,
        LairActionsIntro = monster.LairActionsIntro ?? "",
        RegionalEffects = monster.RegionalEffects ?? "",
    };

    public AbilityScore Of(ArchiveAbilityScore score) => new()
    {
        MonsterId = MonsterIdOf(score.MonsterId),
        AbilityId = score.CharacteristicTypeId,
        Score = score.Score,
        SavingThrowBonus = score.Save,
    };

    /// <summary>The skill named in the archive, else the one with its id; null when neither is known.</summary>
    public MonsterSkill? Of(ArchiveSkill skill)
    {
        Skill? known = ArchiveSkillNames.Find(skill.SkillTypeName ?? "") ?? Skills.All.FirstOrDefault(found => found.Id == skill.SkillTypeId);
        return known is null ? null : new MonsterSkill { MonsterId = MonsterIdOf(skill.MonsterId), SkillId = known.Id, Bonus = skill.Save };
    }

    public MonsterTrait Of(ArchiveTrait trait) => new()
    {
        MonsterId = MonsterIdOf(trait.MonsterId),
        Name = trait.Name ?? "",
        Description = trait.Description ?? "",
        AttackBonus = trait.AttackBonus,
        SortOrder = trait.SortOrder,
    };

    public MonsterAction Of(ArchiveAction action) => new()
    {
        MonsterId = MonsterIdOf(action.MonsterId),
        Name = action.Name ?? "",
        Description = action.Description ?? "",
        AttackBonus = action.AttackBonus,
        DamageDice = action.DamageDice ?? "",
        DamageBonus = action.DamageBonus,
        IsLegendary = action.IsLegendary,
        IsBonus = action.IsBonus,
        IsReaction = action.IsReaction,
        IsLair = action.IsLair,
        Range = action.Range ?? "",
        DamageType = action.DamageType ?? "",
        AttackAbility = action.AttackAbility ?? "",
        OverrideAttackBonus = action.OverrideAttackBonus,
        SortOrder = action.SortOrder,
    };

    public ArmorClassEntry Of(ArchiveArmorClass entry) => new()
    {
        MonsterId = MonsterIdOf(entry.MonsterId),
        Label = string.IsNullOrEmpty(entry.Label) ? ArmorClassEntry.DefaultLabel : entry.Label,
        Value = entry.Value,
        SortOrder = entry.SortOrder,
    };

    public MonsterSpeed Of(ArchiveSpeed speed) => new()
    {
        MonsterId = MonsterIdOf(speed.MonsterId),
        SpeedType = speed.SpeedType ?? SpeedTypes.Walk,
        Value = speed.Value,
        SortOrder = speed.SortOrder,
    };

    public MonsterSense Of(ArchiveSense sense) => new()
    {
        MonsterId = MonsterIdOf(sense.MonsterId),
        SenseType = sense.SenseType ?? "",
        Value = sense.Value,
        SortOrder = sense.SortOrder,
    };

    public DamageModifier Of(ArchiveDamageModifier modifier) => new()
    {
        MonsterId = MonsterIdOf(modifier.MonsterId),
        DamageType = modifier.DamageType ?? "",
        ModifierType = modifier.ModifierType ?? "",
        DiceCount = modifier.DiceCount,
        DiceSize = modifier.DiceSize,
        SortOrder = modifier.SortOrder,
    };

    private Guid MonsterIdOf(Guid archiveMonsterId) =>
        newMonsterIds.TryGetValue(archiveMonsterId, out Guid newId)
            ? newId
            : throw new InvalidDataException($"The archive has a part of a monster it does not contain ({archiveMonsterId}).");
}
