using DMTools.Domain.Monsters;

namespace DMTools.Domain.Tests.Monsters;

public sealed class MonsterStatBlockTests
{
    [Fact]
    public void All_parts_lists_every_kind_of_part()
    {
        var statBlock = new MonsterStatBlock(new Monster())
        {
            AbilityScores = [new AbilityScore()],
            Skills = [new MonsterSkill()],
            Traits = [new MonsterTrait()],
            Actions = [new MonsterAction(), new MonsterAction()],
            Speeds = [new MonsterSpeed()],
            Senses = [new MonsterSense()],
            DamageModifiers = [new DamageModifier()],
            ArmorClasses = [new ArmorClassEntry()],
        };

        Assert.Equal(9, statBlock.AllParts().Count());
    }

    [Fact]
    public void New_entities_get_an_id() => Assert.NotEqual(Guid.Empty, new Monster().Id);
}
