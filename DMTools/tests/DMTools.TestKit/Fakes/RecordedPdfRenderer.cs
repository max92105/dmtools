using DMTools.Core.Books;

namespace DMTools.TestKit.Fakes;

/// <summary>
/// A PDF renderer that writes a small file instead of starting a browser, and records the pages it was given. It can be
/// made to fail, or to wait until it is cancelled.
/// </summary>
public sealed class RecordedPdfRenderer : IPdfRenderer
{
    /// <summary>What every PDF it writes holds.</summary>
    public const string Content = "%PDF-1.7 test";

    public List<string> Printed { get; } = [];

    /// <summary>Thrown instead of printing; null to print.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Waits for the print to be cancelled instead of printing (an export of every class).</summary>
    public bool WaitsUntilCancelled { get; set; }

    /// <summary>Completed when a print starts.</summary>
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task PrintAsync(string html, string pdfPath, TimeSpan timeLimit, CancellationToken cancellationToken)
    {
        Started.TrySetResult();
        if (WaitsUntilCancelled)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        if (Failure is not null)
        {
            throw Failure;
        }

        Printed.Add(html);
        await File.WriteAllTextAsync(pdfPath, Content, cancellationToken);
    }
}
