using DMTools.Core.Books;

namespace DMTools.Core.Tests.Books;

public class EnglishTextTests
{
    [Theory]
    [InlineData("Primal Path", "Primal Paths")]
    [InlineData("Artificer Specialty", "Artificer Specialties")]
    [InlineData("Divine Domains", "Divine Domains")]
    [InlineData("Way", "Ways")]
    public void Plural(string title, string expected) => Assert.Equal(expected, EnglishText.Plural(title));

    [Theory]
    [InlineData(new[] { "8th" }, "8th")]
    [InlineData(new[] { "8th", "12th" }, "8th and 12th")]
    [InlineData(new[] { "8th", "12th", "16th" }, "8th, 12th, and 16th")]
    public void Lists_end_with_and(string[] items, string expected) => Assert.Equal(expected, EnglishText.JoinWithAnd(items));

    [Theory]
    [InlineData("barbarian", "a")]
    [InlineData("artificer", "an")]
    public void Article(string word, string expected) => Assert.Equal(expected, EnglishText.Article(word));
}
