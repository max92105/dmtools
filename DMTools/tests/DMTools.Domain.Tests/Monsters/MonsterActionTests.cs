using DMTools.Domain.Monsters;

namespace DMTools.Domain.Tests.Monsters;

public sealed class MonsterActionTests
{
    [Theory]
    [InlineData("Multiattack", true)]
    [InlineData("  multiattack (Humanoid Form Only)", true)]
    [InlineData("Bite", false)]
    [InlineData("", false)]
    public void Multiattack_is_recognised_by_its_name(string name, bool expected) =>
        Assert.Equal(expected, new MonsterAction { Name = name }.IsMultiattack());
}
