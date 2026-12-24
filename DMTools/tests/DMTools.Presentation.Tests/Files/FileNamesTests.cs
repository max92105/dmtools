using DMTools.Presentation.Files;

namespace DMTools.Presentation.Tests.Files;

public sealed class FileNamesTests
{
    [Theory]
    [InlineData("Goblin Boss", "Goblin Boss")]
    [InlineData("Goblin: Boss/Chief?", "Goblin_ Boss_Chief_")]
    [InlineData(" <*> ", "___")]
    [InlineData("  ", "Monster")]
    public void A_name_keeps_what_a_file_name_can_hold(string typed, string fileName) =>
        Assert.Equal(fileName, FileNames.From(typed, "Monster"));
}
