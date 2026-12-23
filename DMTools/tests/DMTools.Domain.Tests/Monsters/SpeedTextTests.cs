using DMTools.Domain.Monsters;
using DMTools.Domain.Monsters.Text;

namespace DMTools.Domain.Tests.Monsters;

public sealed class SpeedTextTests
{
    private static readonly Guid MonsterId = Guid.NewGuid();

    [Fact]
    public void Each_part_with_feet_becomes_a_speed_of_its_kind()
    {
        var speeds = SpeedText.Parse(MonsterId, "30 ft., fly 60 ft. (hover), swim 40 ft., climb 20 ft., burrow 10 ft.");

        Assert.Equal(
            [(SpeedTypes.Walk, 30), (SpeedTypes.Fly, 60), (SpeedTypes.Swim, 40), (SpeedTypes.Climb, 20), (SpeedTypes.Burrow, 10)],
            speeds.Select(speed => (speed.SpeedType, speed.Value)));
        Assert.All(speeds, speed => Assert.Equal(MonsterId, speed.MonsterId));
    }

    [Fact]
    public void Notes_in_parentheses_are_ignored() =>
        Assert.Equal(SpeedTypes.Walk, Assert.Single(SpeedText.Parse(MonsterId, "30 ft. (40 ft. in bear form)")).SpeedType);

    [Fact]
    public void Parts_without_feet_are_skipped() => Assert.Empty(SpeedText.Parse(MonsterId, "see below, special"));
}
