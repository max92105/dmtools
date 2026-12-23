using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DMTools.Helpers.Book
{
    /// <summary>
    /// Exports the Race Points traits as book pages: one section per race ("Elf Traits", in the style of the
    /// Player's Handbook race chapter), with the race's description or a line saying who can buy the traits, then a
    /// table of its traits (Trait | RP | Effect) that continues on the next column or page when it is long.
    /// </summary>
    public static class RaceBookExporter
    {
        public const string CommonTitle = "Common Traits";

        /// <summary>One race (Race null: the common traits) and its traits, in the order to print them.</summary>
        public class Section
        {
            public Race Race { get; set; }
            public List<RaceTrait> Traits { get; set; } = new List<RaceTrait>();
            public string Title => Race == null ? CommonTitle : Race.Name + " Traits";
        }

        public static void ExportPdf(IEnumerable<Section> sections, string title, string footer, string intro, string pdfPath)
        {
            EdgePdfPrinter.Print(Build(sections, title, footer, intro).ToHtml(), pdfPath);
        }

        public static BookDocument Build(IEnumerable<Section> sections, string title, string footer, string intro)
        {
            var doc = new BookDocument { Title = title, Footer = footer };
            if (!string.IsNullOrWhiteSpace(intro)) doc.AddIntro(intro);
            foreach (var section in sections)
                foreach (string block in SectionBlocks(section.Race, section.Title, section.Traits)) doc.Add(block);
            return doc;
        }

        /// <summary>The blocks of one section: its header and introduction, then the table of its traits.</summary>
        public static List<string> SectionBlocks(Race race, string title, IEnumerable<RaceTrait> traits)
        {
            var blocks = new List<string>();
            var description = BookText.Parse(race?.Description);

            // The header stays with the first paragraph under it, as the book never leaves a header alone.
            string head = "<div class=\"entry-head keep-next\"><h3>" + BookText.Encode(title) + "</h3>";
            if (description.Count == 0)
                head += "<p>" + BookText.Encode(race == null
                    ? "Every character can buy these traits, whatever their race."
                    : "Only a character with the " + race.Name + " tag can buy these traits.") + "</p>";
            else if (description[0].Kind == BookBlockKind.Paragraph)
            {
                head += BookText.Render(description[0]);
                description.RemoveAt(0);
            }
            blocks.Add(head + "</div>");
            blocks.AddRange(description.Select(BookText.Render));

            var list = traits.ToList();
            if (list.Count > 0) blocks.Add(Table(list));
            return blocks;
        }

        /// <summary>
        /// The trait table: each row is the trait's name in bold running into its effect, as the book writes traits
        /// ("Darkvision. You can see..."), and its cost in a narrow column. book.js splits the table between columns and
        /// pages, repeating the header row.
        /// </summary>
        public static string Table(IEnumerable<RaceTrait> traits)
        {
            var sb = new StringBuilder("<div class=\"table-block split trait-table\"><table><thead><tr><th>Trait</th><th>RP</th></tr></thead><tbody>");
            foreach (var t in traits)
                sb.Append("<tr><td><span class=\"trait-name\">").Append(BookText.Rich((t.Name ?? "").Trim().TrimEnd('.'))).Append(".</span> ")
                  .Append(BookText.Rich(Effect(t.Description))).Append("</td><td>").Append(Cost(t.Cost)).Append("</td></tr>");
            return sb.Append("</tbody></table></div>").ToString();
        }

        /// <summary>"3", or "−2" (a true minus sign) for a drawback.</summary>
        public static string Cost(int cost) => cost < 0 ? "\u2212" + (-cost) : cost.ToString();

        /// <summary>A table cell holds one paragraph: the lines of the description are joined.</summary>
        public static string Effect(string description)
            => string.Join(" ", (description ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0));

        /// <summary>What would make the trait print differently from what its author means (shown by the trait editor).</summary>
        public static List<string> Check(RaceTrait trait)
        {
            var problems = new List<string>();
            if (string.IsNullOrWhiteSpace(trait.Description)) problems.Add("The effect is empty.");
            else
            {
                if ((trait.Description ?? "").Contains("\n"))
                    problems.Add("The effect is on several lines: a table cell holds one paragraph, so the lines are joined.");
                if ((trait.Description ?? "").Split('\n').Any(l => BookText.IsBulletLine(l.Trim())))
                    problems.Add("Bullets don't print in a table cell: write the options in the sentence (\"acid, cold, or fire\").");
            }
            problems.AddRange(StyleHints.Check(trait.Description));
            return problems.Distinct().ToList();
        }
    }
}
