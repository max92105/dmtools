namespace DMTools.Core.Books;

/// <summary>Prints HTML pages to PDF (a Chromium browser in headless mode, in DMTools.Infrastructure).</summary>
public interface IPdfRenderer
{
    /// <summary>Prints a self-contained HTML page (no other file needed) to <paramref name="pdfPath"/>, replacing it.</summary>
    /// <param name="html">The page.</param>
    /// <param name="pdfPath">The PDF file to write.</param>
    /// <param name="timeLimit">How long printing may take: more for a long book.</param>
    /// <param name="cancellationToken">Stops printing.</param>
    /// <exception cref="PdfEngineNotFoundException">No browser that can print was found.</exception>
    /// <exception cref="TimeoutException">Printing took longer than <paramref name="timeLimit"/>.</exception>
    /// <exception cref="IOException">The PDF could not be written (open in a PDF viewer, for example).</exception>
    Task PrintAsync(string html, string pdfPath, TimeSpan timeLimit, CancellationToken cancellationToken);
}
