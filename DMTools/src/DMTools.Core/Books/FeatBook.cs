using System.Globalization;
using System.Text.RegularExpressions;
using DMTools.Domain.Feats;
using DMTools.Domain.Sources;

namespace DMTools.Core.Books;

/// <summary>
/// Feats as pages in the style of the Player's Handbook feats chapter.
///
/// Layout rule, the same for every feat: one line of the description is one benefit. A feat with an ability score
/// increase, or a homebrew feat with two or more benefits, prints as "You gain the following benefits:" and a bulleted
/// list, the increase first, as the book does. The "• " options after a benefit that ends with ':' are nested under it;
/// run-in titles ("Acid. ..."), notes and tables follow the list as written. A single benefit without increase, and
/// official feats written in prose (Lucky), print as paragraphs.
/// </summary>
public static partial class FeatBook
{
    public const string BenefitsLeadIn = "You gain the following benefits:";

    /// <summary>The check of a feat without a name (an editor that shows its own problem leaves it out).</summary>
    public const string NeedsName = "The feat needs a name.";

    private const string BookMaximum = "20";

    /// <summary>What an ability score increase that is not understood prints as, before the text as written.</summary>
    private const string UnparsedIncrease = "Ability Score Increase. ";

    /// <summary>The same order on every computer, whatever its language.</summary>
    private static readonly StringComparer NameOrder = StringComparer.Create(CultureInfo.InvariantCulture, ignoreCase: true);

    public static BookDocument Build(IEnumerable<Feat> feats, BookOptions options)
    {
        var document = new BookDocument(options.Title, options.Footer);
        if (!string.IsNullOrWhiteSpace(options.Intro))
        {
            document.AddIntro(options.Intro);
        }

        foreach (Feat feat in feats.OrderBy(feat => feat.Name, NameOrder))
        {
            document.AddRange(EntryBlocks(feat));
        }

        return document;
    }

    /// <summary>The blocks of one feat: its header (name and prerequisite), then its text.</summary>
    public static IReadOnlyList<string> EntryBlocks(Feat feat)
    {
        string head = "<div class=\"entry-head keep-next\"><h3>" + BookHtml.Encode(feat.Name) + "</h3>";
        if (!string.IsNullOrWhiteSpace(feat.Prerequisite))
        {
            head += "<p class=\"prereq\">Prerequisite: " + BookHtml.Encode(feat.Prerequisite.Trim()) + "</p>";
        }

        return [head + "</div>", .. Blocks(feat).Select(block => BookHtml.Block(block))];
    }

    /// <summary>The description laid out by the rule above, with the ability score increase written the way the book does.</summary>
    public static IReadOnlyList<BookBlock> Blocks(Feat feat)
    {
        List<BookBlock> blocks = [.. BookText.Parse(feat.Description)];
        IReadOnlyList<string> increases = DescribeIncrease(feat.AbilityIncrease, official: !IsHomebrew(feat));

        // An explicit lead-in ("You gain the following benefits:") comes first.
        bool hasLeadIn = blocks.Count > 0 && blocks[0].Kind == BookBlockKind.Paragraph && BenefitLeadIn().IsMatch(blocks[0].Text);
        int start = hasLeadIn ? 1 : 0;

        if (start < blocks.Count && blocks[start].Kind == BookBlockKind.Bullet)
        {
            return IncreasesBeforeTheList(blocks, start, hasLeadIn, increases);
        }

        int end = EndOfBenefits(blocks, start);
        int benefits = blocks.Skip(start).Take(end - start).Count(block => block.Kind == BookBlockKind.Paragraph);
        if (benefits > 0 && (hasLeadIn || increases.Count > 0 || (IsHomebrew(feat) && benefits >= 2)))
        {
            return BenefitsAsAList(blocks, start, end, hasLeadIn, increases);
        }

        // Anything else (a single paragraph without increase, an official feat in prose) prints as written.
        blocks.InsertRange(0, increases.Select(BookBlock.Paragraph));
        return blocks;
    }

    /// <summary>
    /// Problems that would make the feat print differently from what its author means, in plain words (shown under the
    /// preview of the feat editor). Empty when there is nothing to say.
    /// </summary>
    public static IReadOnlyList<string> Check(Feat feat)
    {
        List<string> problems = [];
        if (string.IsNullOrWhiteSpace(feat.Name))
        {
            problems.Add(NeedsName);
        }

        if (string.IsNullOrWhiteSpace(feat.Description))
        {
            problems.Add("The description is empty.");
        }

        if (DescribeIncrease(feat.AbilityIncrease, official: !IsHomebrew(feat)).Any(sentence => sentence.StartsWith(UnparsedIncrease, StringComparison.Ordinal)))
        {
            problems.Add("The ability score increase isn't understood, so it prints as written. Write it like \"+1 Strength\", "
                + "\"+1 to Strength or Dexterity\", \"+1 to any ability score\" or \"+2 Wisdom (max 22)\"; separate two increases with \";\".");
        }

        problems.AddRange(ListProblems(feat.Description));
        problems.AddRange(StyleHints.Check(feat.Description));
        problems.AddRange(StyleHints.Check(feat.Prerequisite));
        return [.. problems.Distinct()];
    }

    /// <summary>
    /// "+1 Charisma" → "Increase your Charisma score by 1, to a maximum of 20." Book feats get the book's maximum of
    /// 20; homebrew feats only get one when they state it, e.g. "+1 Intelligence (max 20)". Several increases are
    /// separated by ";".
    /// </summary>
    public static IReadOnlyList<string> DescribeIncrease(string abilityIncrease, bool official)
    {
        if (string.IsNullOrWhiteSpace(abilityIncrease))
        {
            return [];
        }

        return [.. abilityIncrease.Split(';')
            .Where(part => part.Trim().Length > 0)
            .Select(part => DescribeOneIncrease(part.Trim(), official))];
    }

    private static string DescribeOneIncrease(string written, bool official)
    {
        string part = written;
        string maximum = official ? ", to a maximum of " + BookMaximum : "";
        if (Maximum().Match(part) is { Success: true } stated)
        {
            maximum = ", to a maximum of " + stated.Groups[1].Value;
            part = part[..stated.Index].Trim();
        }

        var increase = IncreaseFirst().Match(part);
        if (!increase.Success)
        {
            increase = IncreaseLast().Match(part);
        }

        if (!increase.Success)
        {
            return UnparsedIncrease + written;
        }

        string amount = increase.Groups[1].Value;
        string scores = increase.Groups[2].Value.Trim().TrimEnd('.');
        if (AnyScore().IsMatch(scores))
        {
            return $"Increase one ability score of your choice by {amount}{maximum}.";
        }

        return SeveralScores().Match(scores) is { Success: true } several
            ? $"Increase {several.Groups[1].Value} ability scores of your choice by {amount}{maximum}."
            : $"Increase your {scores} score by {amount}{maximum}.";
    }

    /// <summary>The benefits are already a bulleted list: the increases become its first bullets.</summary>
    private static List<BookBlock> IncreasesBeforeTheList(List<BookBlock> blocks, int start, bool hasLeadIn, IReadOnlyList<string> increases)
    {
        if (increases.Count == 0)
        {
            return blocks;
        }

        blocks.InsertRange(start, increases.Select(BookBlock.Bullet));
        if (!hasLeadIn)
        {
            blocks.Insert(0, BookBlock.Paragraph(BenefitsLeadIn));
        }

        return blocks;
    }

    /// <summary>
    /// Benefits written one per line, up to the first run-in title ("Acid. ..."), note or table: each line becomes a
    /// bullet, and the "• " options after a line ending with ':' are nested under it.
    /// </summary>
    private static List<BookBlock> BenefitsAsAList(List<BookBlock> blocks, int start, int end, bool hasLeadIn, IReadOnlyList<string> increases)
    {
        List<BookBlock> result = [hasLeadIn ? blocks[0] : BookBlock.Paragraph(BenefitsLeadIn), .. increases.Select(BookBlock.Bullet)];
        bool optionsFollow = false;
        foreach (BookBlock block in blocks.Skip(start).Take(end - start))
        {
            if (block.Kind == BookBlockKind.Paragraph)
            {
                result.Add(BookBlock.Bullet(block.Text));
                optionsFollow = block.Text.TrimEnd().EndsWith(':');
            }
            else
            {
                result.Add(optionsFollow ? BookBlock.Option(block.Text) : block);
            }
        }

        result.AddRange(blocks.Skip(end));
        return result;
    }

    private static int EndOfBenefits(List<BookBlock> blocks, int start)
    {
        int end = start;
        while (end < blocks.Count && (IsPlainParagraph(blocks[end]) || blocks[end].Kind == BookBlockKind.Bullet))
        {
            end++;
        }

        return end;
    }

    /// <summary>A line ending with ':' must introduce bullets, and bullets must follow such a line (notes are left alone).</summary>
    private static IEnumerable<string> ListProblems(string description)
    {
        IReadOnlyList<string> lines = BookText.Lines(description);
        bool inNote = false;
        for (int index = 0; index < lines.Count; index++)
        {
            string line = lines[index];
            if (line.Length == 0)
            {
                inNote = false;
                continue;
            }

            if (NoteStart().IsMatch(line))
            {
                inNote = true;
            }

            if (inNote)
            {
                continue;
            }

            int lineNumber = index + 1;
            string next = lines.Skip(index + 1).FirstOrDefault(nextLine => nextLine.Length > 0) ?? "";
            if (line.EndsWith(':') && !BenefitLeadIn().IsMatch(line) && !BookText.IsBulletLine(next) && !BookText.IsTableRow(next) && !BookText.HasRunIn(next))
            {
                yield return $"Line {lineNumber} ends with \":\" but the next line isn't an option. Start each option with \"• \" (Bullet button).";
            }

            if (BookText.IsBulletLine(line))
            {
                string? previous = lines.Take(index).Reverse().FirstOrDefault(previousLine => previousLine.Length > 0);
                if (previous is not null && !previous.EndsWith(':') && !BookText.IsBulletLine(previous))
                {
                    yield return $"Line {lineNumber} is a bullet, but the line before it doesn't end with \":\". Introduce a list of options with a line such as \"Choose one of the following:\".";
                }
            }
        }
    }

    private static bool IsPlainParagraph(BookBlock block) => block.Kind == BookBlockKind.Paragraph && !BookText.HasRunIn(block.Text);

    private static bool IsHomebrew(Feat feat) => SourceKinds.IsHomebrew(feat.Source);

    [GeneratedRegex(@"\s*\(\s*max(?:imum)?\s*(?:of\s*)?(\d+)\s*\)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Maximum();

    /// <summary>"+1 Strength", "+1 to Strength or Dexterity".</summary>
    [GeneratedRegex(@"^\+\s*(\d+)\s+(?:to\s+)?(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex IncreaseFirst();

    /// <summary>"Strength +1": the same increase written the other way round.</summary>
    [GeneratedRegex(@"^(?<2>[A-Za-z][A-Za-z ,]*?)\s*\+\s*(?<1>\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex IncreaseLast();

    [GeneratedRegex(@"^(?:any|one|1)\s+ability\s+score(?:\s+of\s+your\s+choice)?$", RegexOptions.IgnoreCase)]
    private static partial Regex AnyScore();

    [GeneratedRegex(@"^(\w+)\s+ability\s+scores(?:\s+of\s+your\s+choice)?$", RegexOptions.IgnoreCase)]
    private static partial Regex SeveralScores();

    /// <summary>"You gain the following benefits:", "..., gaining the following benefits:", "... benefits with that saving throw:".</summary>
    [GeneratedRegex(@"following benefits\b[^:]*:\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex BenefitLeadIn();

    [GeneratedRegex(@"^note\s*:", RegexOptions.IgnoreCase)]
    private static partial Regex NoteStart();
}
