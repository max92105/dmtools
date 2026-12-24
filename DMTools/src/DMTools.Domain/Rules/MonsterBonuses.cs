using DMTools.Domain.Monsters;

namespace DMTools.Domain.Rules;

/// <summary>The bonuses a monster's stat block works out from its scores and its proficiency.</summary>
public static class MonsterBonuses
{
    /// <summary>The monster's own proficiency bonus when it has one, else the one of its challenge rating.</summary>
    public static int ProficiencyBonusOf(Monster monster)
    {
        ArgumentNullException.ThrowIfNull(monster);
        return ProficiencyBonusFrom(monster.ProficiencyBonus, monster.ChallengeRating);
    }

    /// <param name="ownBonus">The monster's own bonus; 0 for none.</param>
    /// <param name="challengeRating">Its challenge rating.</param>
    public static int ProficiencyBonusFrom(int ownBonus, decimal challengeRating) =>
        ownBonus > 0 ? ownBonus : ProficiencyBonus.ForChallengeRating(challengeRating);

    /// <summary>
    /// A saving throw, skill or attack the monster is proficient in: the ability's modifier plus the proficiency bonus.
    /// </summary>
    public static int Proficient(int abilityScore, int proficiencyBonus) => AbilityModifier.For(abilityScore) + proficiencyBonus;
}
