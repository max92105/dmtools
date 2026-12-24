using DMTools.Domain.Monsters;

namespace DMTools.Domain.Tests.Monsters;

public class OldMonsterStatisticsTests
{
    [Fact]
    public void Missing_statistics_are_read_from_the_text()
    {
        var monster = new Monster { ArmorClass = 17, ChallengeRating = 10, Speed = "30 ft., fly 60 ft.", Senses = "darkvision 60 ft.", DamageResistances = "cold" };

        MonsterStatBlock completed = OldMonsterStatistics.Complete(new MonsterStatBlock(monster));

        Assert.Equal(17, Assert.Single(completed.ArmorClasses).Value);
        Assert.Equal(2, completed.Speeds.Count);
        Assert.Equal(SenseTypes.Darkvision, Assert.Single(completed.Senses).SenseType);
        Assert.Equal(DamageModifierTypes.Resistance, Assert.Single(completed.DamageModifiers).ModifierType);
        Assert.All(completed.AllParts(), part => Assert.Equal(monster.Id, part.MonsterId));
    }

    [Fact]
    public void A_kind_the_monster_has_is_kept()
    {
        var monster = new Monster { Speed = "30 ft." };
        var speed = new MonsterSpeed { MonsterId = monster.Id, SpeedType = SpeedTypes.Swim, Value = 40 };

        MonsterStatBlock completed = OldMonsterStatistics.Complete(new MonsterStatBlock(monster) { Speeds = [speed] });

        Assert.Same(speed, Assert.Single(completed.Speeds));
        Assert.Empty(completed.ArmorClasses);
    }
}
