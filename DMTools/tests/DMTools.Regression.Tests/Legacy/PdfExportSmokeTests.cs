using Data.Objects;
using DMTools.Helpers.Book;
using DMTools.TestKit;

namespace DMTools.Regression.Tests.Legacy;

/// <summary>Each book export still prints a PDF through Edge (the HTML itself is pinned by BookExportRegressionTests).</summary>
[Collection(SharedLegacyDatabase.Name)]
public class PdfExportSmokeTests(LegacyDatabaseFixture database)
{
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    [Fact]
    public void Feat_export_prints_a_pdf()
        => AssertPrintsPdf(pdfPath => FeatBookExporter.ExportPdf(
            database.Feats.Where(feat => feat.Source == "Homebrew"), "Feats", "Feats", null, pdfPath));

    [Fact]
    public void Race_export_prints_a_pdf()
        => AssertPrintsPdf(pdfPath => RaceBookExporter.ExportPdf(
            [new RaceBookExporter.Section { Traits = [.. database.RaceTraits.Take(10)] }], "Races", "Races", null, pdfPath));

    [Fact]
    public void Class_export_prints_a_pdf()
        => AssertPrintsPdf(pdfPath => ClassBookExporter.ExportPdf(Barbarian(), [], "Barbarian", "Classes", null, pdfPath));

    [Fact]
    public void All_classes_export_prints_a_pdf()
        => AssertPrintsPdf(pdfPath => ClassBookExporter.ExportAllPdf(
            [new ClassBookExporter.Chapter { Class = Barbarian() }], "Classes", "Classes", null, pdfPath));

    private static void AssertPrintsPdf(Action<string> printTo)
    {
        using var culture = CultureScope.English();
        using TemporaryFile pdf = TemporaryFile.Create(".pdf");

        printTo(pdf.Path);

        byte[] start = File.ReadAllBytes(pdf.Path)[..PdfSignature.Length];
        Assert.Equal(PdfSignature, start);
    }

    private CharacterClass Barbarian()
        => database.Classes.First(characterClass => characterClass.Name == "Barbarian" && characterClass.Source == "PHB");
}
