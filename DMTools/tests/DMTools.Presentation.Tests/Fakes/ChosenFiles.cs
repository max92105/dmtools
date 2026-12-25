using DMTools.Presentation.Files;

namespace DMTools.Presentation.Tests.Fakes;

/// <summary>A file dialog answered by the test: a file in memory, or a cancel.</summary>
internal sealed class ChosenFiles : IFilePickerService
{
    /// <summary>Whether the next dialog is cancelled.</summary>
    public bool Cancel { get; set; }

    /// <summary>What was written to the last file; null when none was.</summary>
    public byte[]? Written { get; private set; }

    /// <summary>The paths the next path dialogs answer, in turn (null: cancelled).</summary>
    public Queue<string?> Paths { get; } = new();

    /// <summary>The names the path dialogs proposed.</summary>
    public List<string> Suggested { get; } = [];

    public Task<string?> ChooseNewFileAsync(string title, string suggestedName, FileKind kind)
    {
        Suggested.Add(suggestedName);
        return Task.FromResult(Paths.Dequeue());
    }

    /// <summary>The files the next open dialogs answer, in turn (null: cancelled).</summary>
    public Queue<byte[]?> FilesToOpen { get; } = new();

    public Task<Stream?> OpenFileAsync(string title, FileKind kind) =>
        Task.FromResult<Stream?>(FilesToOpen.Dequeue() is { } bytes ? new MemoryStream(bytes) : null);

    public Task<Stream?> CreateFileAsync(string title, string suggestedName, FileKind kind) =>
        Task.FromResult<Stream?>(Cancel ? null : new KeptFile(bytes => Written = bytes));

    /// <summary>A file in memory that keeps its content when it is closed.</summary>
    private sealed class KeptFile(Action<byte[]> keep) : MemoryStream
    {
        protected override void Dispose(bool disposing)
        {
            keep(ToArray());
            base.Dispose(disposing);
        }
    }
}
