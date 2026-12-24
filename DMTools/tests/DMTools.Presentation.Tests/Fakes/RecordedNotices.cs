using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Tests.Fakes;

internal sealed class RecordedNotices : INoticeService
{
    public List<string> Shown { get; } = [];

    public void Show(string message) => Shown.Add(message);
}
