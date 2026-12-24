using DMTools.Domain.Rules;
using DMTools.TestKit;

namespace DMTools.Domain.Tests.Rules;

public sealed class ChallengeRatingsTests
{
    [Fact]
    public void The_books_ratings_go_from_0_through_the_fractions_to_30()
    {
        Assert.Equal(34, ChallengeRatings.All.Count);
        Assert.Equal([0m, 0.125m, 0.25m, 0.5m, 1m], ChallengeRatings.All.Take(5));
        Assert.Equal(30m, ChallengeRatings.All[^1]);
    }

    [Theory]
    [InlineData("0.125", "1/8")]
    [InlineData("0.25", "1/4")]
    [InlineData("0.5", "1/2")]
    [InlineData("0", "0")]
    [InlineData("17", "17")]
    [InlineData("0.75", "0.75")]
    public void A_rating_is_written_as_the_books_write_it(string rating, string written)
    {
        using var french = CultureScope.French();

        Assert.Equal(written, ChallengeRatings.Fraction(decimal.Parse(rating, System.Globalization.CultureInfo.InvariantCulture)));
    }
}
