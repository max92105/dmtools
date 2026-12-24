using DMTools.Core.Books;
using DMTools.Domain.Classes;
using DMTools.Domain.Feats;

namespace DMTools.Core.Tests.Books;

public class BookExporterTests
{
    private static readonly BookOptions Options = new("Book", "Book");

    [Fact]
    public async Task A_book_is_printed_to_the_chosen_file()
    {
        var renderer = new RecordingPdfRenderer();

        await new BookExporter(renderer).ExportFeatsAsync([new Feat { Name = "Alert" }], Options, "feats.pdf", TestContext.Current.CancellationToken);

        Assert.Equal("feats.pdf", renderer.PdfPath);
        Assert.Contains("<h3>Alert</h3>", renderer.Html, StringComparison.Ordinal);
        Assert.Equal(BookExporter.StandardTimeLimit, renderer.TimeLimit);
    }

    [Fact]
    public async Task The_book_of_every_class_may_take_longer()
    {
        var renderer = new RecordingPdfRenderer();

        await new BookExporter(renderer).ExportAllClassesAsync(
            [new ClassChapter(new CharacterClass { Name = "Barbarian" }, [])], Options, "classes.pdf", TestContext.Current.CancellationToken);

        Assert.Equal(BookExporter.AllClassesTimeLimit, renderer.TimeLimit);
    }

    private sealed class RecordingPdfRenderer : IPdfRenderer
    {
        public string Html { get; private set; } = "";

        public string PdfPath { get; private set; } = "";

        public TimeSpan TimeLimit { get; private set; }

        public Task PrintAsync(string html, string pdfPath, TimeSpan timeLimit, CancellationToken cancellationToken)
        {
            (Html, PdfPath, TimeLimit) = (html, pdfPath, timeLimit);
            return Task.CompletedTask;
        }
    }
}
