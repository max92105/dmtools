using DMTools.Domain.Sources;

namespace DMTools.Domain.Tests.Sources;

public sealed class SourceKindsTests
{
    [Theory]
    [InlineData("PHB", SourceKind.Official)]
    [InlineData("PSK", SourceKind.Official)]
    [InlineData("", SourceKind.Official)]
    [InlineData("Homebrew", SourceKind.Homebrew)]
    [InlineData(" homebrew ", SourceKind.Homebrew)]
    [InlineData("UA2020SubclassesPt2", SourceKind.UnearthedArcana)]
    [InlineData("ua", SourceKind.UnearthedArcana)]
    [InlineData("Twitter", SourceKind.TweetsAndStreams)]
    [InlineData("stream", SourceKind.TweetsAndStreams)]
    public void A_source_is_of_the_kind_DM_Tools_1_gave_it(string source, SourceKind kind) => Assert.Equal(kind, SourceKinds.Of(source));

    [Fact]
    public void The_kinds_are_in_the_order_of_the_source_boxes() =>
        Assert.Equal([SourceKind.Official, SourceKind.Homebrew, SourceKind.UnearthedArcana, SourceKind.TweetsAndStreams], SourceKinds.All);
}
