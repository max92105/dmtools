using DMTools.Presentation.Filtering;
using DMTools.TestKit;

namespace DMTools.Presentation.Tests.Filtering;

public sealed class TypedRangeTests
{
    [Theory]
    [InlineData(5, "3", "5", true)]
    [InlineData(6, "3", "5", false)]
    [InlineData(-2, "-3", "", true)]
    [InlineData(2, "", "", true)]
    [InlineData(2, "abc", "1", false)]
    public void Whole_limits_keep_the_values_within_them(int value, string from, string to, bool expected) =>
        Assert.Equal(expected, TypedRange.Contains(value, from, to, TypedRange.Whole));

    [Fact]
    public void Challenge_ratings_read_fractions_and_both_decimal_marks()
    {
        using CultureScope french = CultureScope.French();

        Assert.True(TypedRange.Contains(0.25m, "1/4", "0,5", TypedRange.ChallengeRating));
        Assert.False(TypedRange.Contains(1m, "1/8", "0.5", TypedRange.ChallengeRating));
    }

    [Fact]
    public void The_first_limit_that_is_not_a_number_is_pointed_out() =>
        Assert.Equal(
            "\u201Cx\u201D is not a number: that limit is not applied.",
            TypedRange.Problem([("2", TypedRange.Whole), (" x ", TypedRange.Whole), ("y", TypedRange.Whole)]));

    [Fact]
    public void Empty_limits_are_no_problem() =>
        Assert.Equal("", TypedRange.Problem([("", TypedRange.Whole), ("1/2", TypedRange.ChallengeRating)]));
}
