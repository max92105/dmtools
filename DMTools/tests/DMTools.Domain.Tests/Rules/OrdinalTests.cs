using DMTools.Domain.Rules;

namespace DMTools.Domain.Tests.Rules;

public sealed class OrdinalTests
{
    [Theory]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(11, "11th")]
    [InlineData(12, "12th")]
    [InlineData(13, "13th")]
    [InlineData(20, "20th")]
    [InlineData(21, "21st")]
    [InlineData(112, "112th")]
    public void Ordinals_are_written_as_in_the_books(int number, string expected) =>
        Assert.Equal(expected, Ordinal.Of(number));
}
