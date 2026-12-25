using DMTools.Presentation.Sources;

namespace DMTools.Presentation.Tests.Sources;

public sealed class SourceFilterTests
{
    [Fact]
    public void Every_kind_is_shown_at_first()
    {
        var filter = new SourceFilter();

        Assert.True(filter.Shows("PHB") && filter.Shows("Homebrew") && filter.Shows("UA2022") && filter.Shows("Twitter"));
        Assert.Equal("official, homebrew, Unearthed Arcana and tweets & streams", filter.Description);
    }

    [Fact]
    public void Each_box_hides_its_kind_and_says_so()
    {
        var filter = new SourceFilter();
        int changes = 0;
        filter.Changed += (_, _) => changes++;

        filter.ShowsUnearthedArcana = false;
        filter.ShowsTweetsAndStreams = false;

        Assert.False(filter.Shows("UAArtificer"));
        Assert.True(filter.Shows("XGE"));
        Assert.Equal("official and homebrew", filter.Description);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Show_all_ticks_every_box_and_tells_once()
    {
        var filter = new SourceFilter { ShowsOfficial = false, ShowsHomebrew = false };
        int changes = 0;
        filter.Changed += (_, _) => changes++;

        filter.ShowAll();

        Assert.True(filter.Shows("PHB") && filter.Shows("Homebrew"));
        Assert.Equal(1, changes);
    }

    [Fact]
    public void No_box_ticked_is_no_source() =>
        Assert.Equal("no source", new SourceFilter { ShowsOfficial = false, ShowsHomebrew = false, ShowsUnearthedArcana = false, ShowsTweetsAndStreams = false }.Description);
}
