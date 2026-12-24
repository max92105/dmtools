using DMTools.Presentation.Files;

namespace DMTools.Presentation.Tests.Fakes;

/// <summary>A file dialog answered by the test: a file in memory, or a cancel.</summary>
internal sealed class ChosenFiles : IFilePickerService
{
    /// <summary>Whether the next dialog is cancelled.</summary>
    public bool Cancel { get; set; }

    /// <summary>What was written to the last file; null when none was.</summary>
    public byte[]? Written { get; private set; }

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
