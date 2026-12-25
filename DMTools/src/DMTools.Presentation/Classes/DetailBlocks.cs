using DMTools.Core.Books;
using DMTools.Core.Classes;

namespace DMTools.Presentation.Classes;

/// <summary>A heading of the details ("Hit Points", "Class Features").</summary>
public sealed record DetailHeading(string Text);

/// <summary>A labelled value: "Hit Dice: 1d12 per barbarian level".</summary>
public sealed record DetailField(string Label, string Value);

/// <summary>A text written in the book's conventions (headings, notes, quotes, bullets, *italics*).</summary>
/// <param name="Blocks">The text, parsed.</param>
/// <param name="IsAside">Shown in italics, softer (the class's "About").</param>
public sealed record DetailText(IReadOnlyList<BookBlock> Blocks, bool IsAside = false);

/// <summary>A class table: the header cells, then one row per level.</summary>
/// <param name="Headers">"Level", "Proficiency Bonus", "Features", then the columns' names.</param>
/// <param name="Groups">For each header, the group it is part of ("Spell Slots per Spell Level"); empty for none.</param>
/// <param name="Rows">The levels, 1 to 20.</param>
public sealed record DetailTable(IReadOnlyList<string> Headers, IReadOnlyList<string> Groups, IReadOnlyList<ClassTableRow> Rows);

/// <summary>A feature, with the level it is gained at.</summary>
/// <param name="Level">"3rd level".</param>
/// <param name="Name">"Primal Path".</param>
/// <param name="IsSubclassLevel">The subclass grants features at this level.</param>
/// <param name="Blocks">Its description, parsed.</param>
public sealed record DetailFeature(string Level, string Name, bool IsSubclassLevel, IReadOnlyList<BookBlock> Blocks);
