using DMTools.Domain.Monsters;

namespace DMTools.Domain.Tests.Monsters;

public sealed class ReferenceDataTests
{
    [Fact]
    public void There_are_six_abilities_with_distinct_ids() =>
        Assert.Equal(6, Abilities.All.Select(ability => ability.Id).Distinct().Count());

    [Fact]
    public void There_are_eighteen_skills_with_distinct_ids() =>
        Assert.Equal(18, Skills.All.Select(skill => skill.Id).Distinct().Count());

    [Fact]
    public void Every_skill_uses_one_of_the_six_abilities() =>
        Assert.All(Skills.All, skill => Assert.Contains(skill.Ability, Abilities.All));
}
