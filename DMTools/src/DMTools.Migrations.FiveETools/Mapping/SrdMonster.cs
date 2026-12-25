using DMTools.Domain.Monsters;
using Newtonsoft.Json;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>A monster of 5e-SRD-Monsters.json, as the file writes it.</summary>
internal sealed class SrdMonster
{
    [JsonProperty("name")]
    public string? Name { get; init; }

    [JsonProperty("size")]
    public string? Size { get; init; }

    [JsonProperty("type")]
    public string? Type { get; init; }

    [JsonProperty("subtype")]
    public string? Subtype { get; init; }

    [JsonProperty("alignment")]
    public string? Alignment { get; init; }

    [JsonProperty("armor_class")]
    public short ArmorClass { get; init; }

    [JsonProperty("hit_points")]
    public short HitPoints { get; init; }

    [JsonProperty("hit_dice")]
    public string? HitDice { get; init; }

    [JsonProperty("speed")]
    public string? Speed { get; init; }

    [JsonProperty("strength")]
    public short Strength { get; init; }

    [JsonProperty("dexterity")]
    public short Dexterity { get; init; }

    [JsonProperty("constitution")]
    public short Constitution { get; init; }

    [JsonProperty("intelligence")]
    public short Intelligence { get; init; }

    [JsonProperty("wisdom")]
    public short Wisdom { get; init; }

    [JsonProperty("charisma")]
    public short Charisma { get; init; }

    [JsonProperty("strength_save")]
    public short StrengthSave { get; init; }

    [JsonProperty("dexterity_save")]
    public short DexteritySave { get; init; }

    [JsonProperty("constitution_save")]
    public short ConstitutionSave { get; init; }

    [JsonProperty("intelligence_save")]
    public short IntelligenceSave { get; init; }

    [JsonProperty("wisdom_save")]
    public short WisdomSave { get; init; }

    [JsonProperty("charisma_save")]
    public short CharismaSave { get; init; }

    [JsonProperty("acrobatics")]
    public short Acrobatics { get; init; }

    [JsonProperty("arcana")]
    public short Arcana { get; init; }

    [JsonProperty("athletics")]
    public short Athletics { get; init; }

    [JsonProperty("deception")]
    public short Deception { get; init; }

    [JsonProperty("history")]
    public short History { get; init; }

    [JsonProperty("insight")]
    public short Insight { get; init; }

    [JsonProperty("intimidation")]
    public short Intimidation { get; init; }

    [JsonProperty("investigation")]
    public short Investigation { get; init; }

    [JsonProperty("medicine")]
    public short Medicine { get; init; }

    [JsonProperty("nature")]
    public short Nature { get; init; }

    [JsonProperty("perception")]
    public short Perception { get; init; }

    [JsonProperty("performance")]
    public short Performance { get; init; }

    [JsonProperty("persuasion")]
    public short Persuasion { get; init; }

    [JsonProperty("religion")]
    public short Religion { get; init; }

    [JsonProperty("stealth")]
    public short Stealth { get; init; }

    [JsonProperty("survival")]
    public short Survival { get; init; }

    [JsonProperty("damage_vulnerabilities")]
    public string? DamageVulnerabilities { get; init; }

    [JsonProperty("damage_resistances")]
    public string? DamageResistances { get; init; }

    [JsonProperty("damage_immunities")]
    public string? DamageImmunities { get; init; }

    [JsonProperty("condition_immunities")]
    public string? ConditionImmunities { get; init; }

    [JsonProperty("senses")]
    public string? Senses { get; init; }

    [JsonProperty("languages")]
    public string? Languages { get; init; }

    [JsonProperty("challenge_rating")]
    public decimal ChallengeRating { get; init; }

    [JsonProperty("special_abilities")]
    public List<SrdMonsterTrait>? SpecialAbilities { get; init; }

    [JsonProperty("actions")]
    public List<SrdMonsterAction>? Actions { get; init; }

    [JsonProperty("legendary_actions")]
    public List<SrdMonsterTrait>? LegendaryActions { get; init; }

    /// <summary>The score and saving throw bonus of each ability, in the order of a stat block.</summary>
    public IEnumerable<(Ability Ability, short Score, short SavingThrowBonus)> AbilityScores() =>
    [
        (Abilities.Strength, Strength, StrengthSave),
        (Abilities.Dexterity, Dexterity, DexteritySave),
        (Abilities.Constitution, Constitution, ConstitutionSave),
        (Abilities.Intelligence, Intelligence, IntelligenceSave),
        (Abilities.Wisdom, Wisdom, WisdomSave),
        (Abilities.Charisma, Charisma, CharismaSave),
    ];

    /// <summary>The skill bonuses the monster has (the file has none for Animal Handling or Sleight of Hand); a zero is none.</summary>
    public IEnumerable<(Skill Skill, short Bonus)> SkillBonuses() =>
        new (Skill Skill, short Bonus)[]
        {
            (Skills.Acrobatics, Acrobatics),
            (Skills.Arcana, Arcana),
            (Skills.Athletics, Athletics),
            (Skills.Deception, Deception),
            (Skills.History, History),
            (Skills.Insight, Insight),
            (Skills.Intimidation, Intimidation),
            (Skills.Investigation, Investigation),
            (Skills.Medicine, Medicine),
            (Skills.Nature, Nature),
            (Skills.Perception, Perception),
            (Skills.Performance, Performance),
            (Skills.Persuasion, Persuasion),
            (Skills.Religion, Religion),
            (Skills.Stealth, Stealth),
            (Skills.Survival, Survival),
        }.Where(skill => skill.Bonus != 0);
}
