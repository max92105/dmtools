namespace DMTools.Core.Books;

/// <summary>No browser that can print a PDF was found, and none was downloaded.</summary>
public sealed class PdfEngineNotFoundException : Exception
{
    public PdfEngineNotFoundException()
        : base("No browser that can create the PDF was found (Microsoft Edge, Google Chrome, Chromium or Brave).")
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
