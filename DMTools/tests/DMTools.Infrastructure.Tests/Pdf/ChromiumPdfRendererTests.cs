using DMTools.Core.Books;
using DMTools.Domain.Classes;
using DMTools.Domain.Feats;
using DMTools.Domain.Races;
using DMTools.Infrastructure.Pdf;
using DMTools.TestKit;
using Microsoft.Extensions.Logging.Abstractions;

namespace DMTools.Infrastructure.Tests.Pdf;

/// <summary>Each kind of book prints a PDF through the browser found on this computer (skipped when there is none).</summary>
public class ChromiumPdfRendererTests
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly BookOptions Options = new("Smoke test", "Smoke test", "A short introduction.");
    private static readonly CharacterClass Barbarian = new()
    {
        Name = "Barbarian",
        HitDie = 12,
        Description = "A fierce warrior.",
        Features = [new ClassFeature { Level = 1, Name = "Rage", Description = "You can rage." }],
    };

    [Fact]
    public async Task A_feat_book_prints() =>
        await AssertPrintsAsync(FeatBook.Build([new Feat { Name = "Alert", Description = "You can't be surprised." }], Options));

    [Fact]
    public async Task A_race_book_prints() =>
        await AssertPrintsAsync(RaceBook.Build([new RaceBookSection(null, [new RaceTrait { Name = "Darkvision", Cost = 2, Description = "You see in the dark." }])], Options));

    [Fact]
    public async Task A_class_book_prints() =>
        await AssertPrintsAsync(ClassBook.Build(new ClassChapter(Barbarian, []), Options));

    [Fact]
    public async Task The_book_of_every_class_prints() =>
        await AssertPrintsAsync(ClassBook.BuildAll([new ClassChapter(Barbarian, [])], Options));

    [Fact]
    public async Task A_print_that_takes_too_long_stops_the_browser()
    {
        SkipWithoutABrowser();
        using TemporaryFile pdf = TemporaryFile.Create(".pdf");

        await Assert.ThrowsAsync<TimeoutException>(() =>
            Renderer(new ChromiumLocator()).PrintAsync(Options.Title, pdf.Path, TimeSpan.FromMilliseconds(1), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_print_cancelled_while_the_browser_works_is_given_up()
    {
        SkipWithoutABrowser();
        using TemporaryFile pdf = TemporaryFile.Create(".pdf");
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancel.CancelAfter(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Renderer(new ChromiumLocator()).PrintAsync(FeatBook.Build([], Options).ToHtml(), pdf.Path, BookExporter.StandardTimeLimit, cancel.Token));
    }

    [Fact]
    public async Task Without_a_browser_printing_says_so()
    {
        var noBrowser = new ChromiumLocator(() => [], _ => false);

        await Assert.ThrowsAsync<PdfEngineNotFoundException>(() =>
            Renderer(noBrowser).PrintAsync("<p>x</p>", "x.pdf", TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_cancelled_print_does_not_start()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var anyBrowser = new ChromiumLocator(() => ["browser"], _ => true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Renderer(anyBrowser).PrintAsync("<p>x</p>", "x.pdf", TimeSpan.FromMinutes(1), cancelled.Token));
    }

    private static async Task AssertPrintsAsync(BookDocument book)
    {
        SkipWithoutABrowser();
        using TemporaryFile pdf = TemporaryFile.Create(".pdf");

        await Renderer(new ChromiumLocator()).PrintAsync(book.ToHtml(), pdf.Path, BookExporter.StandardTimeLimit, TestContext.Current.CancellationToken);

        byte[] start = (await File.ReadAllBytesAsync(pdf.Path, TestContext.Current.CancellationToken))[..PdfSignature.Length];
        Assert.Equal(PdfSignature, start);
    }

    private static void SkipWithoutABrowser() =>
        Assert.SkipWhen(new ChromiumLocator().Find() is null, "No Chromium browser (Edge, Chrome, Chromium, Brave) is installed.");

    private static ChromiumPdfRenderer Renderer(ChromiumLocator locator) => new(locator, NullLogger<ChromiumPdfRenderer>.Instance);
}
