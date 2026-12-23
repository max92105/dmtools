namespace DMTools.Migrations.Tests;

public sealed class StoredTextTests
{
    [Theory]
    [InlineData("Line one\r\nLine two", "Line one\nLine two")]
    [InlineData("  Text \n", "Text")]
    [InlineData(null, "")]
    public void Line_endings_spaces_and_null_do_not_make_texts_different(string? stored, string brought) =>
        Assert.True(StoredText.AreSame(stored, brought));

    [Fact]
    public void Different_words_make_texts_different() => Assert.False(StoredText.AreSame("Fire", "Cold"));
}
