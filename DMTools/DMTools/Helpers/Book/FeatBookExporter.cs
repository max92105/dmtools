using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DMTools.Helpers.Book
{
    /// <summary>
    /// Exports feats as pages in the style of the Player's Handbook feats chapter.
    ///
    /// Layout rule, the same for every feat: one line of the description is one benefit. A feat with an ability
    /// score increase, or a homebrew feat with two or more benefits, prints as "You gain the following benefits:"
    /// and a bulleted list, the increase first, as the book does. The "• " options after a benefit that ends with
    /// ':' are nested under it; run-in titles ("Acid. ..."), notes and tables follow the list as written.
    /// A single benefit without increase, and official feats written in prose (Lucky), print as paragraphs.
    /// </summary>
    public static class FeatBookExporter
    {
        private const string Homebrew = "Homebrew";
        public const string BenefitsLeadIn = "You gain the following benefits:";

        private static readonly Regex MaxRx = new Regex(@"\s*\(\s*max(?:imum)?\s*(?:of\s*)?(\d+)\s*\)\s*$", RegexOptions.IgnoreCase);
        private static readonly Regex IncreaseRx = new Regex(@"^\+\s*(\d+)\s+(?:to\s+)?(.+)$", RegexOptions.IgnoreCase);
        /// <summary>"Strength +1": the same increase written the other way round.</summary>
        private static readonly Regex IncreaseAfterRx = new Regex(@"^(?<2>[A-Za-z][A-Za-z ,]*?)\s*\+\s*(?<1>\d+)$", RegexOptions.IgnoreCase);
        private static readonly Regex AnyScoreRx = new Regex(@"^(?:any|one|1)\s+ability\s+score(?:\s+of\s+your\s+choice)?$", RegexOptions.IgnoreCase);
        private static readonly Regex SeveralScoresRx = new Regex(@"^(\w+)\s+ability\s+scores(?:\s+of\s+your\s+choice)?$", RegexOptions.IgnoreCase);

        /// <summary>"You gain the following benefits:", "..., gaining the following benefits:", "... benefits with that saving throw:".</summary>
        private static readonly Regex BenefitLeadInRx = new Regex(@"following benefits\b[^:]*:\s*$", RegexOptions.IgnoreCase);

        /// <summary>What an ability score increase that is not understood prints as.</summary>
        private const string UnparsedIncrease = "Ability Score Increase. ";

        public static void ExportPdf(IEnumerable<Feat> feats, string title, string footer, string intro, string pdfPath)
        {
            EdgePdfPrinter.Print(Build(feats, title, footer, intro).ToHtml(), pdfPath);
        }

        public static BookDocument Build(IEnumerable<Feat> feats, string title, string footer, string intro)
        {
            var doc = new BookDocument { Title = title, Footer = footer };
            if (!string.IsNullOrWhiteSpace(intro)) doc.AddIntro(intro);

            foreach (var feat in feats.OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase))
                foreach (string block in EntryBlocks(feat)) doc.Add(block);
            return doc;
        }

        /// <summary>The blocks of one feat: its header (name and prerequisite), then its text.</summary>
        public static List<string> EntryBlocks(Feat feat)
        {
            string head = "<div class=\"entry-head keep-next\"><h3>" + BookText.Encode(feat.Name) + "</h3>";
            if (!string.IsNullOrWhiteSpace(feat.Prerequisite))
                head += "<p class=\"prereq\">Prerequisite: " + BookText.Encode(feat.Prerequisite.Trim()) + "</p>";

            var blocks = new List<string> { head + "</div>" };
            blocks.AddRange(Blocks(feat).Select(BookText.Render));
            return blocks;
        }

        /// <summary>The description laid out by the rule above, with the ability score increase written the way the book does.</summary>
        public static List<BookBlock> Blocks(Feat feat)
        {
            var blocks = BookText.Parse(feat.Description);
            var increases = DescribeIncrease(feat.AbilityIncrease, official: !IsHomebrew(feat));

            // An explicit lead-in ("You gain the following benefits:") comes first.
            int start = blocks.Count > 0 && blocks[0].Kind == BookBlockKind.Paragraph && BenefitLeadInRx.IsMatch(blocks[0].Text) ? 1 : 0;
            bool hasLeadIn = start == 1;

            // 1. The benefits are already a bulleted list: the increase becomes its first bullet.
            if (start < blocks.Count && blocks[start].Kind == BookBlockKind.Bullet)
            {
                if (increases.Count == 0) return blocks;
                blocks.InsertRange(start, increases.Select(BookBlock.Bullet));
                if (!hasLeadIn) blocks.Insert(0, BookBlock.Paragraph(BenefitsLeadIn));
                return blocks;
            }

            // 2. Benefits written one per line, up to the first run-in title ("Acid. ..."), note or table: each line
            //    becomes a bullet, and the "• " options after a line ending with ':' are nested under it.
            int end = start;
            while (end < blocks.Count && (IsPlainParagraph(blocks[end]) || blocks[end].Kind == BookBlockKind.Bullet)) end++;
            int benefits = blocks.Skip(start).Take(end - start).Count(b => b.Kind == BookBlockKind.Paragraph);

            if (benefits > 0 && (hasLeadIn || increases.Count > 0 || (IsHomebrew(feat) && benefits >= 2)))
            {
                var result = new List<BookBlock> { hasLeadIn ? blocks[0] : BookBlock.Paragraph(BenefitsLeadIn) };
                result.AddRange(increases.Select(BookBlock.Bullet));
                bool options = false;
                for (int i = start; i < end; i++)
                {
                    var b = blocks[i];
                    if (b.Kind == BookBlockKind.Paragraph)
                    {
                        result.Add(BookBlock.Bullet(b.Text));
                        options = b.Text.TrimEnd().EndsWith(":");
                    }
                    else result.Add(options ? new BookBlock { Kind = BookBlockKind.Option, Text = b.Text } : b);
                }
                result.AddRange(blocks.Skip(end));
                return result;
            }

            // 3. Anything else (a single paragraph without increase, an official feat in prose) prints as written.
            blocks.InsertRange(0, increases.Select(BookBlock.Paragraph));
            return blocks;
        }

        private static bool IsPlainParagraph(BookBlock b) => b.Kind == BookBlockKind.Paragraph && !BookText.HasRunIn(b.Text);

        private static bool IsHomebrew(Feat feat) => string.Equals(feat.Source, Homebrew, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Problems that would make the feat print differently from what its author means, in plain words
        /// (shown under the preview of the feat editor). Empty when there is nothing to say.
        /// </summary>
        public static List<string> Check(Feat feat)
        {
            var problems = new List<string>();
            if (string.IsNullOrWhiteSpace(feat.Name)) problems.Add("The feat needs a name.");
            if (string.IsNullOrWhiteSpace(feat.Description)) problems.Add("The description is empty.");

            foreach (string sentence in DescribeIncrease(feat.AbilityIncrease, official: !IsHomebrew(feat)))
                if (sentence.StartsWith(UnparsedIncrease))
                    problems.Add("The ability score increase isn't understood, so it prints as written. Write it like \"+1 Strength\", "
                        + "\"+1 to Strength or Dexterity\", \"+1 to any ability score\" or \"+2 Wisdom (max 22)\"; separate two increases with \";\".");

            var lines = (feat.Description ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).ToList();
            bool inNote = false;
            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                if (line.Length == 0) { inNote = false; continue; }
                if (Regex.IsMatch(line, @"^note\s*:", RegexOptions.IgnoreCase)) { inNote = true; continue; }
                if (inNote) continue;

                string next = lines.Skip(i + 1).FirstOrDefault(l => l.Length > 0) ?? "";
                if (line.EndsWith(":") && !BenefitLeadInRx.IsMatch(line) && !BookText.IsBulletLine(next) && !next.Contains(" | ") && !BookText.HasRunIn(next))
                    problems.Add($"Line {i + 1} ends with \":\" but the next line isn't an option. Start each option with \"• \" (Bullet button).");

                if (BookText.IsBulletLine(line))
                {
                    string previous = Enumerable.Range(0, i).Reverse().Select(j => lines[j]).FirstOrDefault(l => l.Length > 0);
                    if (previous != null && !previous.EndsWith(":") && !BookText.IsBulletLine(previous))
                        problems.Add($"Line {i + 1} is a bullet, but the line before it doesn't end with \":\". Introduce a list of options with a line such as \"Choose one of the following:\".");
                }
            }
            problems.AddRange(StyleHints.Check(feat.Description));
            problems.AddRange(StyleHints.Check(feat.Prerequisite));
            return problems.Distinct().ToList();
        }

        /// <summary>
        /// "+1 Charisma" → "Increase your Charisma score by 1, to a maximum of 20." Book feats get the book's
        /// maximum of 20; homebrew feats only get one when they state it, e.g. "+1 Intelligence (max 20)".
        /// </summary>
        public static List<string> DescribeIncrease(string abilityIncrease, bool official)
        {
            var sentences = new List<string>();
            if (string.IsNullOrWhiteSpace(abilityIncrease)) return sentences;

            foreach (string raw in abilityIncrease.Split(';'))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;

                string max = null;
                var maxMatch = MaxRx.Match(part);
                if (maxMatch.Success)
                {
                    max = maxMatch.Groups[1].Value;
                    part = part.Substring(0, maxMatch.Index).Trim();
                }
                string maxText = max != null ? ", to a maximum of " + max : official ? ", to a maximum of 20" : "";

                var m = IncreaseRx.Match(part);
                if (!m.Success) m = IncreaseAfterRx.Match(part);
                if (!m.Success)
                {
                    sentences.Add(UnparsedIncrease + raw.Trim());
                    continue;
                }

                string amount = m.Groups[1].Value;
                string what = m.Groups[2].Value.Trim().TrimEnd('.');
                var several = SeveralScoresRx.Match(what);

                if (AnyScoreRx.IsMatch(what))
                    sentences.Add($"Increase one ability score of your choice by {amount}{maxText}.");
                else if (several.Success)
                    sentences.Add($"Increase {several.Groups[1].Value} ability scores of your choice by {amount}{maxText}.");
                else
                    sentences.Add($"Increase your {what} score by {amount}{maxText}.");
            }
            return sentences;
        }
    }
}
