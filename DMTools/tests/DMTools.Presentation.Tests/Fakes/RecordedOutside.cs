using DMTools.Presentation.Services;

namespace DMTools.Presentation.Tests.Fakes;

/// <summary>The launcher and the clipboard, recording what they were asked; each can be made to fail.</summary>
internal sealed class RecordedOutside : ILauncherService, IClipboardService
{
    public bool Fails { get; set; }

    public List<string> Opened { get; } = [];

    public List<string> Copied { get; } = [];

    public Task<bool> OpenFolderAsync(string path) => Record(Opened, path);

    public Task<bool> OpenWebPageAsync(Uri page) => Record(Opened, page.ToString());

    public Task<bool> OpenFileAsync(string path) => Record(Opened, path);

    public Task<bool> CopyTextAsync(string text) => Record(Copied, text);

    private Task<bool> Record(List<string> list, string value)
    {
        if (!Fails)
        {
            list.Add(value);
        }

        return Task.FromResult(!Fails);
    }
}
