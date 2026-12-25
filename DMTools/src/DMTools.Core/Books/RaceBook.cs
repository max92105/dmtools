using System.Globalization;
using System.Text;
using DMTools.Domain.Races;

namespace DMTools.Core.Books;

/// <summary>
/// The Race Points traits as book pages: one section per race ("Elf Traits", in the style of the Player's Handbook race
/// chapter), with the race's description or a line saying who can buy the traits, then a table of its traits
/// (Trait | RP) that continues on the next column or page when it is long.
/// </summary>
public static class RaceBook
{
    /// <summary>The check of an effect on several lines (an editor shows it without asking: it joins the lines itself).</summary>
    public const string SeveralLines = "The effect is on several lines: a table cell holds one paragraph, so the lines are joined.";

    /// <summary>A true minus sign, as the book prints the cost of a drawback.</summary>
    private const char MinusSign = '\u2212';

    public static BookDocument Build(IEnumerable<RaceBookSection> sections, BookOptions options)
    {
        var document = new BookDocument(options.Title, options.Footer);
        if (!string.IsNullOrWhiteSpace(options.Intro))
        {
            document.AddIntro(options.Intro);
        }

        foreach (RaceBookSection section in sections)
        {
            document.AddRange(SectionBlocks(section));
        }

        return document;
    }

    /// <summary>The blocks of one section: its header and introduction, then the table of its traits.</summary>
    public static IReadOnlyList<string> SectionBlocks(RaceBookSection section)
    {
        List<BookBlock> description = [.. BookText.Parse(section.Race?.Description ?? "")];

        // The header stays with the first paragraph under it, as the book never leaves a header alone.
        string head = "<div class=\"entry-head keep-next\"><h3>" + BookHtml.Encode(section.Title) + "</h3>";
        if (description.Count == 0)
        {
            head += "<p>" + BookHtml.Encode(WhoCanBuy(section.Race)) + "</p>";
        }
        else if (description[0].Kind == BookBlockKind.Paragraph)
        {
            head += BookHtml.Block(description[0]);
            description.RemoveAt(0);
        }

        List<string> blocks = [head + "</div>", .. description.Select(block => BookHtml.Block(block))];
        if (section.Traits.Count > 0)
        {
            blocks.Add(Table(section.Traits));
        }

        return blocks;
    }

    /// <summary>
    /// The trait table: each row is the trait's name in bold running into its effect, as the book writes traits
    /// ("Darkvision. You can see..."), and its cost in a narrow column. book.js splits the table between columns and
    /// pages, repeating the header row.
    /// </summary>
    public static string Table(IEnumerable<RaceTrait> traits)
    {
        var html = new StringBuilder("<div class=\"table-block split trait-table\"><table><thead><tr><th>Trait</th><th>RP</th></tr></thead><tbody>");
        foreach (RaceTrait trait in traits)
        {
            html.Append("<tr><td><span class=\"trait-name\">").Append(BookHtml.Rich(trait.Name.Trim().TrimEnd('.'))).Append(".</span> ")
                .Append(BookHtml.Rich(Effect(trait.Description))).Append("</td><td>").Append(Cost(trait.Cost)).Append("</td></tr>");
        }

        return html.Append("</tbody></table></div>").ToString();
    }

    /// <summary>"3", or "−2" (a true minus sign) for a drawback.</summary>
    public static string Cost(int cost) =>
        cost < 0 ? MinusSign + (-cost).ToString(CultureInfo.InvariantCulture) : cost.ToString(CultureInfo.InvariantCulture);

    /// <summary>A table cell holds one paragraph: the lines of the description are joined.</summary>
    public static string Effect(string description) =>
        string.Join(" ", BookText.Lines(description).Where(line => line.Length > 0));

    /// <summary>What would make the trait print differently from what its author means (shown by the trait editor).</summary>
    public static IReadOnlyList<string> Check(RaceTrait trait)
    {
        List<string> problems = [];
        if (string.IsNullOrWhiteSpace(trait.Description))
        {
            problems.Add("The effect is empty.");
        }
        else
        {
            if (trait.Description.Contains('\n', StringComparison.Ordinal))
            {
                problems.Add(SeveralLines);
            }

            if (BookText.Lines(trait.Description).Any(BookText.IsBulletLine))
            {
                problems.Add("Bullets don't print in a table cell: write the options in the sentence (\"acid, cold, or fire\").");
            }
        }

        problems.AddRange(StyleHints.Check(trait.Description));
        return [.. problems.Distinct()];
    }

    private static string WhoCanBuy(Race? race) =>
        race is null
            ? "Every character can buy these traits, whatever their race."
            : "Only a character with the " + race.Name + " tag can buy these traits.";
}
