using DMTools.Core.Books;

namespace DMTools.Presentation.Books;

/// <summary>What the person exporting chose in the export dialog.</summary>
/// <param name="Options">The title, footer and introduction.</param>
/// <param name="IsScoped">Whether the scope box ("Only the Elf traits") is ticked.</param>
public sealed record BookExportChoice(BookOptions Options, bool IsScoped);

/// <summary>A book export a page asks for: what the dialog proposes, and how to print the book.</summary>
/// <param name="Title">The title proposed ("Feats").</param>
/// <param name="Summary">What is exported, in a sentence ("37 feats, in alphabetical order").</param>
/// <param name="PrintAsync">Prints the book chosen to a PDF file, with the exporter, the choice and the file's path.</param>
public sealed record BookExportRequest(
    string Title,
    string Summary,
    Func<BookExporter, BookExportChoice, string, CancellationToken, Task> PrintAsync)
{
    /// <summary>The footer proposed; the title when null.</summary>
    public string? Footer { get; init; }

    /// <summary>The introduction proposed (the user can change or clear it).</summary>
    public string Intro { get; init; } = "";

    /// <summary>The text of a box that changes what is exported ("Only the Elf traits"); null for none.</summary>
    public string? ScopeLabel { get; init; }

    /// <summary>The file name proposed for a choice, without extension; the title chosen by default.</summary>
    public Func<BookExportChoice, string> FileName { get; init; } = choice => choice.Options.Title;

    /// <summary>The notice once the PDF is saved ("37 feats exported.").</summary>
    public Func<BookExportChoice, string> DoneNotice { get; init; } = choice => choice.Options.Title + " exported.";

    /// <summary>What the page says while the PDF is created.</summary>
    public string ProgressMessage { get; init; } = "Creating the PDF…";
}
