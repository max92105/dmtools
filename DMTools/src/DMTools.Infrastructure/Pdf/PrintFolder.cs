namespace DMTools.Infrastructure.Pdf;

/// <summary>A temporary folder for one print: the page, the browser's profile and the PDF; deleted afterwards.</summary>
internal sealed class PrintFolder : IDisposable
{
    private const int DeleteAttempts = 5;
    private static readonly TimeSpan DeleteRetryDelay = TimeSpan.FromMilliseconds(300);

    private PrintFolder(string path)
    {
        Path = path;
        Directory.CreateDirectory(path);
    }

    public string Path { get; }

    public string Page => System.IO.Path.Combine(Path, "document.html");

    public string Profile => System.IO.Path.Combine(Path, "profile");

    public string Pdf => System.IO.Path.Combine(Path, "document.pdf");

    public static PrintFolder Create() =>
        new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DMTools-pdf-" + Guid.NewGuid().ToString("N")));

    /// <summary>Deletes the folder; the browser can hold its profile files for a moment after it exits.</summary>
    public void Dispose()
    {
        for (int attempt = 1; attempt <= DeleteAttempts; attempt++)
        {
            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, recursive: true);
                }

                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException && attempt < DeleteAttempts)
            {
                Thread.Sleep(DeleteRetryDelay);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A temporary folder left behind is not worth failing a print that succeeded.
                return;
            }
        }
    }
}
