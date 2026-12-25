namespace DMTools.Core.Books;

/// <summary>No browser that can print a PDF was found, and none was downloaded.</summary>
public sealed class PdfEngineNotFoundException : Exception
{
    /// <summary>What to do: also the system check's line when no browser is found.</summary>
    /// <summary>Where a friend gets a browser that prints PDF documents (Google Chrome, on every system).</summary>
    public static readonly Uri BrowserDownloadPage = new("https://www.google.com/chrome/");

    public const string DefaultMessage =
        "No browser that can create the PDF was found: the PDF exports need Microsoft Edge, Google Chrome, Chromium or Brave. Install one, then export again.";

    public PdfEngineNotFoundException()
        : base(DefaultMessage)
    {
    }

    public PdfEngineNotFoundException(string message)
        : base(message)
    {
    }

    public PdfEngineNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
