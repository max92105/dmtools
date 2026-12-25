namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>How 5e.tools text is written out.</summary>
internal enum TextStyle
{
    /// <summary>Plain text (stat blocks, lists).</summary>
    Plain,

    /// <summary>Plain text in the PDF book's conventions: spell names and italic text *between asterisks*.</summary>
    Book,
}
