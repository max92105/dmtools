using System.Globalization;
using DMTools.Domain.Monsters;

namespace DMTools.Core.Monsters.Archive;

/// <summary>Domain parts as DM Tools 1.x's archive objects, with the computed fields 1.x writes.</summary>
internal static class ArchiveWriting
{
    public static ArchiveMonster Of(Monster monster) => new()
    {
        Name = monster.Name,
        Size = monster.Size,
        Type = monster.Type,
        Subtype = monster.Subtype,
        Alignment = monster.Alignment,
        ArmorClass = monster.ArmorClass,
        HitPoints = monster.HitPoints,
        HitDice = monster.HitDice,
        Speed = monster.Speed,
        DamageVulnerabilities = monster.DamageVulnerabilities,
        DamageResistances = monster.DamageResistances,
        DamageImmunities = monster.DamageImmunities,
        ConditionImmunities = monster.ConditionImmunities,
        Senses = monster.Senses,
        Languages = monster.Languages,
        ChallengeRating = monster.ChallengeRating,
        ProficiencyBonus = monster.ProficiencyBonus,
        Source = monster.Source,
        LegendaryActionCount = monster.LegendaryActionCount,
        LairActionsIntro = monster.LairActionsIntro,
        RegionalEffects = monster.RegionalEffects,
        Id = monster.Id,
    };

    public static ArchiveAbilityScore Of(AbilityScore score) => new()
    {
        MonsterId = score.MonsterId,
        CharacteristicTypeId = score.AbilityId,
        Score = score.Score,
        Modifier = (score.Score - Domain.Rules.AbilityModifier.AverageScore) / 2,
        Save = score.SavingThrowBonus,
        Id = score.Id,
    };

    public static ArchiveSkill Of(MonsterSkill skill) => new()
    {
        Id = skill.Id,
        MonsterId = skill.MonsterId,
        SkillTypeId = skill.SkillId,
        SkillTypeName = ArchiveSkillNames.Of(skill.SkillId),
        Save = skill.Bonus,
    };

    public static ArchiveTrait Of(MonsterTrait trait) => new()
    {
        MonsterId = trait.MonsterId,
        Name = trait.Name,
        Description = trait.Description,
        AttackBonus = trait.AttackBonus,
        SortOrder = trait.SortOrder,
        Id = trait.Id,
    };

    public static ArchiveAction Of(MonsterAction action) => new()
    {
        MonsterId = action.MonsterId,
        Name = action.Name,
        Description = action.Description,
        AttackBonus = action.AttackBonus,
        DamageDice = action.DamageDice,
        DamageBonus = action.DamageBonus,
        IsLegendary = action.IsLegendary,
        IsBonus = action.IsBonus,
        IsReaction = action.IsReaction,
        IsLair = action.IsLair,
        Range = action.Range,
        DamageType = action.DamageType,
        AttackAbility = action.AttackAbility,
        OverrideAttackBonus = action.OverrideAttackBonus,
        SortOrder = action.SortOrder,
        Id = action.Id,
    };

    public static ArchiveArmorClass Of(ArmorClassEntry entry) => new()
    {
        MonsterId = entry.MonsterId,
        Label = entry.Label,
        Value = entry.Value,
        SortOrder = entry.SortOrder,
        Display = entry.Label.Length == 0 || entry.Label == ArmorClassEntry.DefaultLabel
            ? Number(entry.Value)
            : entry.Label + ": " + Number(entry.Value),
        Id = entry.Id,
    };

    public static ArchiveSpeed Of(MonsterSpeed speed) => new()
    {
        MonsterId = speed.MonsterId,
        SpeedType = speed.SpeedType,
        Value = speed.Value,
        SortOrder = speed.SortOrder,
        Display = speed.SpeedType + " " + Number(speed.Value) + " ft.",
        Id = speed.Id,
    };

    public static ArchiveSense Of(MonsterSense sense) => new()
    {
        MonsterId = sense.MonsterId,
        SenseType = sense.SenseType,
        Value = sense.Value,
        SortOrder = sense.SortOrder,
        Display = sense.SenseType + " " + Number(sense.Value) + " ft.",
        Id = sense.Id,
    };

    public static ArchiveDamageModifier Of(DamageModifier modifier)
    {
        string diceNotation = modifier.ModifierType == DamageModifierTypes.Immunity
            ? "Immune"
            : Number(modifier.DiceCount) + "d" + Number(modifier.DiceSize);
        return new ArchiveDamageModifier
        {
            MonsterId = modifier.MonsterId,
            DamageType = modifier.DamageType,
            ModifierType = modifier.ModifierType,
            DiceCount = modifier.DiceCount,
            DiceSize = modifier.DiceSize,
            SortOrder = modifier.SortOrder,
            DiceNotation = diceNotation,
            Display = modifier.DamageType + " " + modifier.ModifierType + " (" + diceNotation + ")",
            Id = modifier.Id,
        };
    }

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);
}
