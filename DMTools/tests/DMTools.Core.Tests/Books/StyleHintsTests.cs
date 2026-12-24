using DMTools.Core.Books;

namespace DMTools.Core.Tests.Books;

public class StyleHintsTests
{
    [Theory]
    [InlineData("You move 30 ft. farther.", "30 feet")]
    [InlineData("You regain 5 HP.", "hit points")]
    [InlineData("Add your Dex modifier.", "Dexterity")]
    [InlineData("Make a strength check.", "Capitalize")]
    [InlineData("Usable 1/LR.", "long rest")]
    [InlineData("You can cast *misty step.", "asterisk")]
    public void Wording_unlike_the_books_is_reported(string text, string hintPart)
        => Assert.Contains(StyleHints.Check(text), hint => hint.Contains(hintPart, StringComparison.Ordinal));

    [Fact]
    public void Book_wording_gets_no_hint()
        => Assert.Empty(StyleHints.Check("You move 30 feet farther and regain 5 hit points once per long rest."));
}
