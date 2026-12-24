using System.Globalization;
using DMTools.Domain.Monsters;

namespace DMTools.Core.StatBlocks;

/// <summary>The text of the parts of a stat block, as HTML, written the way the Monster Manual writes them.</summary>
internal static class StatBlockText
{
    /// <summary>What a stat block shows for a statistic the monster does not have.</summary>
    public const string None = "\u2014";

    private const string EnDash = "\u2013";
    private const string Feet = " ft.";

    /// <summary>Escapes the characters that would be read as HTML; quotes and apostrophes stay as typed.</summary>
    public static string Encode(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

    /// <summary>The text with its line breaks kept.</summary>
    public static string Paragraphs(string text) =>
        Encode(text)
            .Replace("\r\n", "<br/>", StringComparison.Ordinal)
            .Replace("\r", "<br/>", StringComparison.Ordinal)
            .Replace("\n", "<br/>", StringComparison.Ordinal);

    public static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>"+3", or "–1" with an en dash as the book prints negative modifiers.</summary>
    public static string Modifier(int modifier) => modifier >= 0 ? "+" + Number(modifier) : EnDash + Number(-modifier);

    /// <summary>"+5" or "-1": a bonus, as typed in the stat block's lists.</summary>
    public static string Bonus(int bonus) => (bonus >= 0 ? "+" : "") + Number(bonus);

    /// <summary>"16 (+3)".</summary>
    public static string AbilityScore(int score) => Number(score) + " (" + Modifier(Domain.Rules.AbilityModifier.For(score)) + ")";

    /// <summary>"0", "1/4" read as "0.25", "17": the same on every computer.</summary>
    public static string ChallengeRating(decimal challengeRating) =>
        challengeRating == decimal.Floor(challengeRating)
            ? ((int)challengeRating).ToString(CultureInfo.InvariantCulture)
            : challengeRating.ToString("G", CultureInfo.InvariantCulture);

    /// <summary>"17", or "natural armor: 17, with mage armor: 15" when an entry has a label.</summary>
    public static string ArmorClasses(IReadOnlyList<ArmorClassEntry> entries)
    {
        if (entries.Count == 0)
        {
            return None;
        }

        return entries.Count == 1 && HasNoLabel(entries[0])
            ? Number(entries[0].Value)
            : string.Join(", ", entries.Select(entry => HasNoLabel(entry) ? Number(entry.Value) : Encode(entry.Label) + ": " + Number(entry.Value)));
    }

    /// <summary>"30 ft., fly 60 ft.".</summary>
    public static string Speeds(IReadOnlyList<MonsterSpeed> speeds) =>
        speeds.Count == 0
            ? None
            : string.Join(", ", speeds.Select(speed =>
                speed.SpeedType.Length == 0 || speed.SpeedType == SpeedTypes.Walk
                    ? Number(speed.Value) + Feet
                    : Encode(speed.SpeedType.ToLowerInvariant()) + " " + Number(speed.Value) + Feet));

    /// <summary>"Darkvision 60 ft., Passive Perception 9": a passive score is not a distance.</summary>
    public static string Senses(IReadOnlyList<MonsterSense> senses) =>
        senses.Count == 0
            ? None
            : string.Join(", ", senses.Select(sense =>
                Encode(sense.SenseType) + " " + Number(sense.Value)
                + (string.Equals(sense.SenseType, SenseTypes.PassivePerception, StringComparison.OrdinalIgnoreCase) ? "" : Feet)));

    /// <summary>"Constitution +10, Intelligence +12", in the order of the abilities; empty when there is none.</summary>
    public static string SavingThrows(IReadOnlyList<AbilityScore> scores) =>
        string.Join(", ", Abilities.All
            .Select(ability => (ability, score: scores.FirstOrDefault(score => score.AbilityId == ability.Id)))
            .Where(pair => pair.score is { SavingThrowBonus: not 0 })
            .Select(pair => pair.ability.Name + " " + Bonus(pair.score!.SavingThrowBonus)));

    /// <summary>"Perception +5, Stealth +6"; a skill the lists do not know is left out; empty when there is none.</summary>
    public static string Skills(IReadOnlyList<MonsterSkill> skills) =>
        string.Join(", ", skills
            .Select(skill => (skill, known: Domain.Monsters.Skills.All.FirstOrDefault(found => found.Id == skill.SkillId)))
            .Where(pair => pair.known is not null)
            .Select(pair => pair.known!.Name + " " + Bonus(pair.skill.Bonus)));

    /// <summary>"fire (2d6), cold (2d6)": the damage modifiers of one kind, with their dice; empty when there is none.</summary>
    public static string DamageModifiers(IReadOnlyList<DamageModifier> modifiers, string modifierType) =>
        string.Join(", ", modifiers
            .Where(modifier => modifier.ModifierType == modifierType)
            .Select(modifier => modifierType == DamageModifierTypes.Immunity
                ? Encode(modifier.DamageType)
                : Encode(modifier.DamageType) + " (" + Number(modifier.DiceCount) + "d" + Number(modifier.DiceSize) + ")"));

    /// <summary>
    /// The action's description; for an attack typed without one, "Melee Attack: +5 to hit. Hit: 1d6 + 3 slashing
    /// damage." from its fields.
    /// </summary>
    public static string ActionDescription(MonsterAction action, StatBlockContext context)
    {
        if (action.DamageDice.Length == 0 || action.Description.Length > 0)
        {
            return Paragraphs(action.Description);
        }

        string range = action.Range.Length == 0 ? "" : Encode(action.Range) + " Attack: ";
        string damageBonus = action.DamageBonus switch
        {
            > 0 => " + " + Number(action.DamageBonus),
            < 0 => " - " + Number(-action.DamageBonus),
            _ => "",
        };
        string damageType = action.DamageType.Length == 0 ? " damage." : " " + Encode(action.DamageType.ToLowerInvariant()) + " damage.";
        return range + Bonus(AttackBonus(action, context)) + " to hit. Hit: " + Encode(action.DamageDice) + damageBonus + damageType;
    }

    /// <summary>The typed bonus when it overrides, else the attack ability's modifier plus the proficiency bonus.</summary>
    private static int AttackBonus(MonsterAction action, StatBlockContext context)
    {
        if (action.OverrideAttackBonus)
        {
            return action.AttackBonus;
        }

        return context.Modifiers.TryGetValue(action.AttackAbility, out int modifier)
            ? modifier + context.ProficiencyBonus
            : action.AttackBonus;
    }

    private static bool HasNoLabel(ArmorClassEntry entry) =>
        entry.Label.Length == 0 || entry.Label == ArmorClassEntry.DefaultLabel;
}
