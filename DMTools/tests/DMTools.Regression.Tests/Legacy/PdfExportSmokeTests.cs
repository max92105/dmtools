using DMTools.Core.Books;
using DMTools.Domain.Classes;
using DMTools.Helpers.Book;
using DMTools.TestKit;

namespace DMTools.Regression.Tests.Legacy;

/// <summary>Each book export still prints a PDF through Edge (the HTML itself is pinned by BookExportRegressionTests).</summary>
public class PdfExportSmokeTests(ShippedDatabaseContent database) : IClassFixture<ShippedDatabaseContent>
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly BookOptions Options = new("Smoke test", "Smoke test");

    [Fact]
    public void Feat_export_prints_a_pdf()
        => AssertPrintsPdf(FeatBook.Build(database.Feats.Where(feat => feat.Source == "Homebrew"), Options));

    [Fact]
    public void Race_export_prints_a_pdf()
        => AssertPrintsPdf(RaceBook.Build([new RaceBookSection(null, [.. database.RaceTraits.Take(10)])], Options));

    [Fact]
    public void Class_export_prints_a_pdf()
        => AssertPrintsPdf(ClassBook.Build(new ClassChapter(Barbarian(), []), Options));

    [Fact]
    public void All_classes_export_prints_a_pdf()
        => AssertPrintsPdf(ClassBook.BuildAll([new ClassChapter(Barbarian(), [])], Options));

    private static void AssertPrintsPdf(BookDocument book)
    {
        using var culture = CultureScope.English();
        using TemporaryFile pdf = TemporaryFile.Create(".pdf");

        EdgePdfPrinter.Print(book.ToHtml(), pdf.Path);

        byte[] start = File.ReadAllBytes(pdf.Path)[..PdfSignature.Length];
        Assert.Equal(PdfSignature, start);
    }

    private CharacterClass Barbarian()
        => database.Classes.First(characterClass => characterClass.Name == "Barbarian" && characterClass.Source == "PHB");
}
