namespace DMTools.Presentation.Notices;

/// <summary>Short messages telling the user something went well ("Saved"), shown for a few seconds.</summary>
public interface INoticeService
{
    void Show(string message);
}
