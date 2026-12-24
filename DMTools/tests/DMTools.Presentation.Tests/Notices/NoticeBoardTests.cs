using DMTools.Presentation.Notices;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Notices;

public sealed class NoticeBoardTests
{
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void A_notice_is_shown_then_cleared()
    {
        using var board = new NoticeBoard(_time);

        board.Show("Saved");
        Assert.Equal("Saved", board.Notice);

        _time.Advance(NoticeBoard.ShowFor);
        Assert.Equal("", board.Notice);
    }

    [Fact]
    public void A_newer_notice_gets_its_whole_time()
    {
        using var board = new NoticeBoard(_time);
        board.Show("Saved");
        _time.Advance(NoticeBoard.ShowFor / 2);

        board.Show("Exported");
        _time.Advance(NoticeBoard.ShowFor / 2);

        Assert.Equal("Exported", board.Notice);
    }
}
