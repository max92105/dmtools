using DMTools.Core.Books;
using DMTools.Presentation.Books;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit;
using DMTools.TestKit.Fakes;

namespace DMTools.Presentation.Tests.Books;

public sealed class BookPdfExportTests : IDisposable
{
    private readonly TemporaryFolder _folder = TemporaryFolder.Create();
    private readonly RecordedPdfRenderer _renderer = new();
    private readonly ScriptedDialogs _dialogs = new();
    private readonly ChosenFiles _files = new();
    private readonly RecordedOutside _outside = new();
    private readonly RecordedNotices _notices = new();
    private readonly BookPdfExport _export;

    public BookPdfExportTests() => _export = new BookPdfExport(new BookExporter(_renderer), _dialogs, _files, _outside, _notices);

    private string Pdf => _folder.Combine("Feats.pdf");

    [Fact]
    public async Task The_PDF_is_saved_where_chosen_then_opened()
    {
        _dialogs.FormAnswers.Enqueue(Accept);
        _files.Paths.Enqueue(Pdf);

        await _export.ExportAsync(Request());

        Assert.Equal(RecordedPdfRenderer.Content, await File.ReadAllTextAsync(Pdf, TestContext.Current.CancellationToken));
        Assert.Equal([Pdf], _outside.Opened);
        Assert.Equal(["Feats exported."], _notices.Shown);
        Assert.False(_export.IsRunning);
    }

    [Fact]
    public async Task The_form_proposes_the_request_and_the_choice_reaches_the_print()
    {
        BookOptions? printed = null;
        _dialogs.FormAnswers.Enqueue(form =>
        {
            var export = (BookExportForm)form;
            Assert.Equal(("Feats", "Part 2 | Feats", "Welcome."), (export.BookTitle, export.Footer, export.Intro));
            export.BookTitle = "  Homebrew Feats ";
            return true;
        });
        _files.Paths.Enqueue(Pdf);

        await _export.ExportAsync(Request(options => printed = options) with { Footer = "Part 2 | Feats", Intro = "Welcome." });

        Assert.Equal(new BookOptions("Homebrew Feats", "Part 2 | Feats", "Welcome."), printed);
        Assert.Equal(["Homebrew Feats.pdf"], _files.Suggested);
    }

    [Fact]
    public void A_form_without_a_title_cannot_be_accepted()
    {
        var form = new BookExportForm(Request()) { BookTitle = "  " };

        Assert.False(form.CanAccept);
        Assert.Equal(BookExportForm.NoTitle, form.Problem);
    }

    [Fact]
    public async Task Cancelling_the_form_or_the_file_dialog_prints_nothing()
    {
        _dialogs.FormAnswers.Enqueue(_ => false);
        await _export.ExportAsync(Request());

        _dialogs.FormAnswers.Enqueue(Accept);
        _files.Paths.Enqueue(null);
        await _export.ExportAsync(Request());

        Assert.Empty(_renderer.Printed);
        Assert.Empty(_notices.Shown);
    }

    [Fact]
    public async Task A_name_without_extension_gets_pdf_and_an_existing_file_is_replaced_only_when_confirmed()
    {
        await File.WriteAllTextAsync(Pdf, "old", TestContext.Current.CancellationToken);
        _dialogs.FormAnswers.Enqueue(Accept);
        _files.Paths.Enqueue(_folder.Combine("Feats"));
        _dialogs.Confirmations.Enqueue(false);

        await _export.ExportAsync(Request());

        Assert.Equal("old", await File.ReadAllTextAsync(Pdf, TestContext.Current.CancellationToken));
        Assert.Contains(_dialogs.Asked, question => question.Contains("already exists", StringComparison.Ordinal));
        Assert.Empty(_renderer.Printed);
    }

    [Fact]
    public async Task Without_a_browser_the_export_says_why_offers_Chrome_and_leaves_the_chosen_file_untouched()
    {
        await File.WriteAllTextAsync(Pdf, "old", TestContext.Current.CancellationToken);
        _renderer.Failure = new PdfEngineNotFoundException();
        _dialogs.FormAnswers.Enqueue(Accept);
        _files.Paths.Enqueue(Pdf);
        _dialogs.Confirmations.Enqueue(true);

        await _export.ExportAsync(Request());

        Assert.Equal("old", await File.ReadAllTextAsync(Pdf, TestContext.Current.CancellationToken));
        Assert.Contains(_dialogs.Asked, message => message.Contains("No browser that can create the PDF", StringComparison.Ordinal));
        Assert.Equal([PdfEngineNotFoundException.BrowserDownloadPage.ToString()], _outside.Opened);
        Assert.False(_export.IsRunning);
    }

    [Fact]
    public async Task Another_failed_print_says_why()
    {
        _renderer.Failure = new TimeoutException("The browser took too long.");
        _dialogs.FormAnswers.Enqueue(Accept);
        _files.Paths.Enqueue(Pdf);

        await _export.ExportAsync(Request());

        Assert.Contains("The PDF could not be created. The browser took too long.", _dialogs.Asked);
        Assert.Empty(_outside.Opened);
    }

    [Fact]
    public async Task A_PDF_open_in_a_viewer_can_be_tried_again()
    {
        _dialogs.FormAnswers.Enqueue(Accept);
        _files.Paths.Enqueue(Pdf);
        FileStream? viewer = new(Pdf, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        _dialogs.OnConfirm = () =>
        {
            viewer?.Dispose();
            viewer = null;
            return true;
        };

        await _export.ExportAsync(Request());

        Assert.Equal(RecordedPdfRenderer.Content, await File.ReadAllTextAsync(Pdf, TestContext.Current.CancellationToken));
        Assert.Contains(_dialogs.Asked, message => message.Contains("open in another program", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_export_can_be_cancelled_while_it_prints()
    {
        _renderer.WaitsUntilCancelled = true;
        _dialogs.FormAnswers.Enqueue(Accept);
        _files.Paths.Enqueue(Pdf);

        Task exporting = _export.ExportAsync(Request());
        await _renderer.Started.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.True(_export.IsRunning);
        Assert.Equal("Creating the PDF…", _export.Progress);
        _export.CancelCommand.Execute(null);
        await exporting.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.False(File.Exists(Pdf));
        Assert.Equal(["Export stopped."], _notices.Shown);
        Assert.False(_export.IsRunning);
    }

    [Fact]
    public async Task Leaving_while_it_prints_asks_then_stops_the_print()
    {
        _renderer.WaitsUntilCancelled = true;
        _dialogs.FormAnswers.Enqueue(Accept);
        _files.Paths.Enqueue(Pdf);
        Task exporting = _export.ExportAsync(Request());
        await _renderer.Started.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        _dialogs.Confirmations.Enqueue(false);
        Assert.False(await _export.CanLeaveAsync());
        Assert.True(_export.IsRunning);

        _dialogs.Confirmations.Enqueue(true);
        Assert.True(await _export.CanLeaveAsync());
        await exporting.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.False(_export.IsRunning);
    }

    [Fact]
    public async Task Leaving_with_no_export_running_asks_nothing()
    {
        Assert.True(await _export.CanLeaveAsync());
        Assert.Empty(_dialogs.Asked);
    }

    public void Dispose() => _folder.Dispose();

    private static bool Accept(Dialogs.IDialogForm form) => true;

    private static BookExportRequest Request(Action<BookOptions>? onPrint = null) =>
        new("Feats", "2 feats.", (exporter, choice, path, cancellation) =>
        {
            onPrint?.Invoke(choice.Options);
            return exporter.ExportFeatsAsync([], choice.Options, path, cancellation);
        });
}
