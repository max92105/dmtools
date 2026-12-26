using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using DMTools.Core.Books;
using Microsoft.Extensions.Logging;

namespace DMTools.Infrastructure.Pdf;

/// <summary>
/// Prints HTML pages to PDF with a Chromium browser in headless mode (Edge on every Windows), so no PDF library is
/// needed and the page looks exactly as the browser renders it.
/// </summary>
public sealed partial class ChromiumPdfRenderer(ChromiumLocator locator, ILogger<ChromiumPdfRenderer> logger) : IPdfRenderer
{
    /// <summary>How long the page's scripts may lay the book out, in the browser's virtual time.</summary>
    private const int LayoutTimeBudgetMilliseconds = 30_000;

    private const int ErrorLinesShown = 8;

    /// <summary>
    /// How long a browser the started one handed the print to may take to take its profile (a slow PC, a cold start, an
    /// antivirus): only a print that fails waits it out.
    /// </summary>
    private static readonly TimeSpan HandOffGrace = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan HandOffPollInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>How long a stopped browser may take to exit, so its files can be deleted.</summary>
    private static readonly TimeSpan ExitAfterStopTimeLimit = TimeSpan.FromSeconds(5);

    private static readonly UTF8Encoding Utf8WithoutMark = new(encoderShouldEmitUTF8Identifier: false);

    public async Task PrintAsync(string html, string pdfPath, TimeSpan timeLimit, CancellationToken cancellationToken)
    {
        string browser = locator.Find() ?? throw new PdfEngineNotFoundException();
        using PrintFolder folder = PrintFolder.Create();
        await File.WriteAllTextAsync(folder.Page, html, Utf8WithoutMark, cancellationToken).ConfigureAwait(false);

        LogPrinting(pdfPath, browser);
        string errors = await RunBrowserAsync(browser, folder, timeLimit, cancellationToken).ConfigureAwait(false);
        if (!File.Exists(folder.Pdf) || new FileInfo(folder.Pdf).Length == 0)
        {
            LogBrowserFailed(browser, errors);
            throw new InvalidOperationException("The browser did not create the PDF." + Environment.NewLine + LastLines(errors));
        }

        CopyTo(folder.Pdf, pdfPath);
    }

    private static ProcessStartInfo StartInfo(string browser, PrintFolder folder)
    {
        var startInfo = new ProcessStartInfo(browser)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        string[] arguments =
        [
            "--headless",
            "--disable-gpu",
            "--no-first-run",
            "--no-default-browser-check",
            "--disable-extensions",
            "--disable-sync",
            "--user-data-dir=" + folder.Profile,
            "--no-pdf-header-footer",
            "--virtual-time-budget=" + LayoutTimeBudgetMilliseconds,
            "--print-to-pdf=" + folder.Pdf,
            new Uri(folder.Page).AbsoluteUri,
        ];
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }

    /// <summary>
    /// Runs the browser until it exits, then waits for a browser it handed the print to; on time-out or cancel, stops it
    /// with every process it started.
    /// </summary>
    /// <returns>What the browser wrote to its error output.</returns>
    private static async Task<string> RunBrowserAsync(string browser, PrintFolder folder, TimeSpan timeLimit, CancellationToken cancellationToken)
    {
        var errors = new StringBuilder();
        using var process = new Process { StartInfo = StartInfo(browser, folder) };
        process.ErrorDataReceived += (_, line) =>
        {
            if (line.Data is not null)
            {
                lock (errors)
                {
                    errors.AppendLine(line.Data);
                }
            }
        };
        process.OutputDataReceived += (_, _) => { };

        process.Start();
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();

        using var timeLimitReached = new CancellationTokenSource(timeLimit);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeLimitReached.Token);
        try
        {
            await process.WaitForExitAsync(stop.Token).ConfigureAwait(false);
            await WaitForHandedOffBrowserAsync(folder, stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            StopBrowser(process);
            cancellationToken.ThrowIfCancellationRequested();
            throw new TimeoutException("The browser took too long to create the PDF.");
        }

        lock (errors)
        {
            return errors.ToString();
        }
    }

    /// <summary>
    /// Edge 159 and later hand the print to a browser process of their own and exit at once: the PDF comes when that
    /// browser lets the profile go. A browser that printed in its own process has let it go already.
    /// </summary>
    private static async Task WaitForHandedOffBrowserAsync(PrintFolder folder, CancellationToken stop)
    {
        var sinceExit = Stopwatch.StartNew();
        while (BrowserProfile.IsInUse(folder.Profile) || (!File.Exists(folder.Pdf) && sinceExit.Elapsed < HandOffGrace))
        {
            await Task.Delay(HandOffPollInterval, stop).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Stops the browser and every process it started, and waits a moment for it to exit. A browser that exits by itself
    /// meanwhile, or cannot be stopped, does not hide why it was stopped (time-out or cancel). A browser the started one
    /// handed the print to (Edge 159 and later) has left its tree and is not stopped: it usually ends with its layout
    /// budget, and its temporary folder may stay behind.
    /// </summary>
    private static void StopBrowser(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit(ExitAfterStopTimeLimit);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or AggregateException)
        {
            // It exited in the meantime, or the system refused: the print is given up either way.
        }
    }

    private static void CopyTo(string temporaryPdf, string pdfPath)
    {
        try
        {
            File.Copy(temporaryPdf, pdfPath, overwrite: true);
        }
        catch (IOException exception)
        {
            throw new IOException("Could not write " + pdfPath + ". If it is open in a PDF viewer, close it and try again.", exception);
        }
    }

    private static string LastLines(string text) =>
        string.Join(Environment.NewLine, text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).TakeLast(ErrorLinesShown));

    [LoggerMessage(Level = LogLevel.Information, Message = "Printing {PdfPath} with {Browser}")]
    private partial void LogPrinting(string pdfPath, string browser);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Browser} did not create the PDF. Its errors: {Errors}")]
    private partial void LogBrowserFailed(string browser, string errors);
}
