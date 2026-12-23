using DMTools.Domain.Monsters;
using DMTools.Domain.Monsters.Text;

namespace DMTools.Domain.Tests.Monsters;

public sealed class SenseTextTests
{
    private static readonly Guid MonsterId = Guid.NewGuid();

    [Fact]
    public void Each_part_becomes_a_sense_with_its_range_or_score()
    {
        var senses = SenseText.Parse(MonsterId, "blindsight 10 ft., darkvision 60 ft., passive Perception 13");

        Assert.Equal(
            [(SenseTypes.Blindsight, 10), (SenseTypes.Darkvision, 60), (SenseTypes.PassivePerception, 13)],
            senses.Select(sense => (sense.SenseType, sense.Value)));
    }

    [Fact]
    public void An_unknown_sense_is_named_after_its_first_word() =>
        Assert.Equal("echolocation", Assert.Single(SenseText.Parse(MonsterId, "echolocation 120 ft.")).SenseType);
}
