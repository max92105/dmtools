using DMTools.Domain.Monsters;

namespace DMTools.Domain.Rules;

/// <summary>The bonuses a monster's stat block works out from its scores and its proficiency.</summary>
public static class MonsterBonuses
{
    /// <summary>The monster's own proficiency bonus when it has one, else the one of its challenge rating.</summary>
    public static int ProficiencyBonusOf(Monster monster)
    {
        ArgumentNullException.ThrowIfNull(monster);
        return monster.ProficiencyBonus > 0 ? monster.ProficiencyBonus : ProficiencyBonus.ForChallengeRating(monster.ChallengeRating);
    }

    /// <summary>
    /// A saving throw, skill or attack the monster is proficient in: the ability's modifier plus the proficiency bonus.
    /// </summary>
    public static int Proficient(int abilityScore, int proficiencyBonus) => AbilityModifier.For(abilityScore) + proficiencyBonus;
}
