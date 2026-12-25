using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Files;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;

namespace DMTools.Presentation.Books;

/// <summary>
/// The book exports of a page: the export dialog, then where to save, then the PDF printed away from the screen's thread
/// into a temporary file (a failed print never touches the chosen file), copied to the chosen place, and opened. While it
/// runs, the page says so and can cancel it; leaving the page asks first.
/// </summary>
public sealed partial class BookPdfExport : ObservableObject
{
    private const string DialogTitle = "Export to PDF";
    private const string Fallback = "Book";

    private readonly BookExporter _exporter;
    private readonly IDialogService _dialogs;
    private readonly IFilePickerService _files;
    private readonly ILauncherService _launcher;
    private readonly INoticeService _notices;
    private CancellationTokenSource? _cancellation;
    private Task _creating = Task.CompletedTask;

    public BookPdfExport(BookExporter exporter, IDialogService dialogs, IFilePickerService files, ILauncherService launcher, INoticeService notices)
    {
        _exporter = exporter;
        _dialogs = dialogs;
        _files = files;
        _launcher = launcher;
        _notices = notices;
        Progress = "";
    }

    /// <summary>A PDF is being created.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    public partial bool IsRunning { get; private set; }

    /// <summary>What the page says while a PDF is created; empty otherwise.</summary>
    [ObservableProperty]
    public partial string Progress { get; private set; }

    /// <summary>Asks the options and where to save, then creates the PDF. Does nothing while another export runs.</summary>
    public async Task ExportAsync(BookExportRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (IsRunning)
        {
            return;
        }

        var form = new BookExportForm(request);
        if (!await _dialogs.ShowFormAsync(form))
        {
            return;
        }

        BookExportChoice choice = form.Choice;
        if (await ChoosePdfAsync(FileNames.From(request.FileName(choice), Fallback) + FileKind.Pdf.Extension) is not { } path)
        {
            return;
        }

        _creating = CreateAsync(request, choice, path);
        await _creating;
    }

    /// <summary>Whether the page may be left: while a PDF is created, asks, then stops it.</summary>
    public async Task<bool> CanLeaveAsync()
    {
        if (!IsRunning)
        {
            return true;
        }

        if (!await _dialogs.ConfirmAsync(DialogTitle, "A PDF is being created. Stop it?", "Stop"))
        {
            return false;
        }

        Cancel();
        // The browser is stopped and the temporary file deleted before DM Tools may close.
        await _creating.ContinueWith(_ => { }, TaskScheduler.Default);
        return true;
    }

    private bool CanCancel() => IsRunning;

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel() => _cancellation?.Cancel();

    private async Task CreateAsync(BookExportRequest request, BookExportChoice choice, string path)
    {
        string temporaryPdf = Path.Combine(Path.GetTempPath(), "DMTools-export-" + Guid.NewGuid().ToString("N") + FileKind.Pdf.Extension);
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        Progress = request.ProgressMessage;
        IsRunning = true;
        try
        {
            await Task.Run(() => request.PrintAsync(_exporter, choice, temporaryPdf, cancellation.Token), cancellation.Token);
            // Stopped just as the print ended: nothing is saved.
            cancellation.Token.ThrowIfCancellationRequested();
            if (await SaveAsync(temporaryPdf, path) is { } saved)
            {
                await ShowAsync(saved, request.DoneNotice(choice));
            }
        }
        catch (OperationCanceledException)
        {
            _notices.Show("Export stopped.");
        }
        catch (PdfEngineNotFoundException exception)
        {
            await OfferBrowserAsync(exception.Message);
        }
        catch (Exception exception) when (exception is TimeoutException or InvalidOperationException
            or IOException or UnauthorizedAccessException or Win32Exception)
        {
            await _dialogs.ShowMessageAsync(DialogTitle, "The PDF could not be created. " + exception.Message);
        }
        finally
        {
            _cancellation = null;
            IsRunning = false;
            Progress = "";
            DeleteQuietly(temporaryPdf);
        }
    }

    /// <summary>No browser that prints: says so, and opens Chrome's download page if the user wants.</summary>
    private async Task OfferBrowserAsync(string message)
    {
        if (await _dialogs.ConfirmAsync(DialogTitle, "The PDF could not be created. " + message, "Get Chrome")
            && !await _launcher.OpenWebPageAsync(PdfEngineNotFoundException.BrowserDownloadPage))
        {
            _notices.Show("The system could not open " + PdfEngineNotFoundException.BrowserDownloadPage);
        }
    }

    /// <summary>The PDF copied to the chosen place; when it cannot be written (open in a PDF viewer), try again or choose another.</summary>
    /// <returns>Where the PDF was saved; null when the user gave up.</returns>
    private async Task<string?> SaveAsync(string temporaryPdf, string path)
    {
        while (true)
        {
            try
            {
                File.Copy(temporaryPdf, path, overwrite: true);
                return path;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (await _dialogs.ConfirmAsync(DialogTitle,
                        $"The PDF could not be saved as {path}: it may be open in another program. Close it and try again, or cancel to choose another place.",
                        "Try again"))
                {
                    continue;
                }

                if (await ChoosePdfAsync(Path.GetFileName(path)) is not { } other)
                {
                    _notices.Show("The PDF was not saved.");
                    return null;
                }

                path = other;
            }
        }
    }

    /// <summary>Where to save the PDF; null when the user cancels.</summary>
    private async Task<string?> ChoosePdfAsync(string suggestedName)
    {
        string? path;
        try
        {
            path = await _files.ChooseNewFileAsync(DialogTitle, suggestedName, FileKind.Pdf);
        }
        catch (NotSupportedException exception)
        {
            await _dialogs.ShowMessageAsync(DialogTitle, exception.Message);
            return null;
        }

        if (path is null || Path.GetExtension(path).Equals(FileKind.Pdf.Extension, StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        // "Feats vol. 2" has no PDF extension; the dialog's question about replacing a file did not see the one added here.
        path += FileKind.Pdf.Extension;
        return !File.Exists(path) || await _dialogs.ConfirmAsync(DialogTitle, $"{path} already exists. Replace it?", "Replace") ? path : null;
    }

    private async Task ShowAsync(string path, string doneNotice)
    {
        _notices.Show(doneNotice);
        if (!await _launcher.OpenFileAsync(path))
        {
            _notices.Show(doneNotice + " Saved as " + path);
        }
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A temporary file left behind is not worth an error after the export.
        }
    }
}
