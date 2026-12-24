using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;

namespace DMTools.Core.StatBlocks;

/// <summary>What the parts of a stat block need from the whole: ability modifiers and the proficiency bonus.</summary>
internal sealed class StatBlockContext
{
    public StatBlockContext(MonsterStatBlock statBlock)
    {
        StatBlock = statBlock;
        Monster monster = statBlock.Monster;
        ProficiencyBonus = monster.ProficiencyBonus > 0
            ? monster.ProficiencyBonus
            : Domain.Rules.ProficiencyBonus.ForChallengeRating(monster.ChallengeRating);
        Modifiers = Abilities.All.ToDictionary(
            ability => ability.Abbreviation,
            ability => AbilityModifier.For(statBlock.AbilityScores.FirstOrDefault(score => score.AbilityId == ability.Id)?.Score ?? AbilityModifier.AverageScore));
    }

    public MonsterStatBlock StatBlock { get; }

    /// <summary>The monster's own proficiency bonus when it has one, else the one of its challenge rating.</summary>
    public int ProficiencyBonus { get; }

    /// <summary>Ability modifiers by abbreviation ("STR"), as the actions name their attack ability.</summary>
    public IReadOnlyDictionary<string, int> Modifiers { get; }
}
