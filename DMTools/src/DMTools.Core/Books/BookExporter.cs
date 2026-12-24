using DMTools.Domain.Feats;

namespace DMTools.Core.Books;

/// <summary>Exports feats, races and classes as book-style PDF documents.</summary>
public sealed class BookExporter(IPdfRenderer pdfRenderer)
{
    /// <summary>How long printing one book may take.</summary>
    public static readonly TimeSpan StandardTimeLimit = TimeSpan.FromMinutes(2);

    /// <summary>The book of every class runs to a few hundred pages.</summary>
    public static readonly TimeSpan AllClassesTimeLimit = TimeSpan.FromMinutes(15);

    public Task ExportFeatsAsync(IEnumerable<Feat> feats, BookOptions options, string pdfPath, CancellationToken cancellationToken = default) =>
        PrintAsync(FeatBook.Build(feats, options), pdfPath, StandardTimeLimit, cancellationToken);

    public Task ExportRacesAsync(IEnumerable<RaceBookSection> sections, BookOptions options, string pdfPath, CancellationToken cancellationToken = default) =>
        PrintAsync(RaceBook.Build(sections, options), pdfPath, StandardTimeLimit, cancellationToken);

    public Task ExportClassAsync(ClassChapter chapter, BookOptions options, string pdfPath, CancellationToken cancellationToken = default) =>
        PrintAsync(ClassBook.Build(chapter, options), pdfPath, StandardTimeLimit, cancellationToken);

    public Task ExportAllClassesAsync(IEnumerable<ClassChapter> chapters, BookOptions options, string pdfPath, CancellationToken cancellationToken = default) =>
        PrintAsync(ClassBook.BuildAll(chapters, options), pdfPath, AllClassesTimeLimit, cancellationToken);

    private Task PrintAsync(BookDocument document, string pdfPath, TimeSpan timeLimit, CancellationToken cancellationToken) =>
        pdfRenderer.PrintAsync(document.ToHtml(), pdfPath, timeLimit, cancellationToken);
}
