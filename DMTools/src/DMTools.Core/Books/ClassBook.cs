using System.Text.RegularExpressions;
using DMTools.Domain.Classes;
using DMTools.Domain.Rules;

namespace DMTools.Core.Books;

/// <summary>
/// A class and its subclasses as book pages, laid out like a class of the Player's Handbook: the class's lore (its
/// opening under the drop cap, then its sections), the class table, "Class Features" (hit points, proficiencies,
/// equipment, then every feature once, in level order), the optional class features, and the subclasses one after
/// another under their title ("Primal Paths").
/// </summary>
public static partial class ClassBook
{
    private const string DefaultSubclassTitle = "Subclass";
    private const int FeatureHeadingTag = 3;
    private const int SubclassFeatureHeadingTag = 4;
    private const string ClassFeaturesHeading = "<h2 class=\"keep-next\">Class Features</h2>";

    public static BookDocument Build(ClassChapter chapter, BookOptions options)
    {
        var document = new BookDocument(options.Title, options.Footer);
        AddClass(document, chapter, options.Intro);
        return document;
    }

    /// <summary>Every class in one book, as the Player's Handbook's chapter: each starts a new page under its name.</summary>
    public static BookDocument BuildAll(IEnumerable<ClassChapter> chapters, BookOptions options)
    {
        var document = new BookDocument(options.Title, options.Footer);
        if (!string.IsNullOrWhiteSpace(options.Intro))
        {
            document.AddIntro(options.Intro);
        }

        foreach (ClassChapter chapter in chapters)
        {
            document.Add("<div class=\"page-break\"></div>");
            document.Add("<h1 class=\"class-name keep-next\">" + BookHtml.Rich(chapter.Class.Name) + "</h1>");
            AddClass(document, chapter, intro: "");
        }

        return document;
    }

    /// <summary>
    /// The features printed under "Class Features", as the book prints them: in level order, each one once (the first
    /// "Brutal Critical (1 die)" says what the later ones add, under the name "Brutal Critical"), without the reminders
    /// that the subclass grants a feature at a level ("Path feature") and without the optional features.
    /// </summary>
    internal static IReadOnlyList<ClassFeature> CoreFeatures(IEnumerable<ClassFeature> features)
    {
        List<ClassFeature> inLevelOrder = [.. features.OrderBy(feature => feature.Level)];
        ClassFeature? subclassChoice = inLevelOrder.FirstOrDefault(feature => feature.GainsSubclassFeature);
        return OncePerName(inLevelOrder.Where(feature =>
            !IsOptional(feature) && (!feature.GainsSubclassFeature || ReferenceEquals(feature, subclassChoice))));
    }

    /// <summary>The class's lore, then the first blocks under "Class Features" (hit points, proficiencies, equipment): the class editor's preview.</summary>
    public static IReadOnlyList<string> ClassPreviewBlocks(CharacterClass characterClass)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        return
        [
            .. BookText.Parse(characterClass.Description).Select(block => BookHtml.Block(block, FeatureHeadingTag)),
            ClassFeaturesHeading,
            .. ClassBookBasics.Blocks(characterClass),
        ];
    }

    /// <summary>A subclass's title, description and own table, as the book prints them: the subclass editor's preview.</summary>
    /// <param name="characterClass">The class it belongs to (its table says "Fighter Level").</param>
    /// <param name="subclass">The subclass.</param>
    public static IReadOnlyList<string> SubclassPreviewBlocks(CharacterClass characterClass, Subclass subclass)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        ArgumentNullException.ThrowIfNull(subclass);
        return SubclassHeadBlocks(characterClass, subclass);
    }

    /// <summary>The class table as the book prints it.</summary>
    public static string ClassTableBlock(CharacterClass characterClass) => ClassBookTables.ClassTable(characterClass);

    /// <summary>One feature as the book prints it, under "Class Features" or under its subclass.</summary>
    public static IReadOnlyList<string> FeaturePreviewBlocks(ClassFeature feature, bool isSubclassFeature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        return isSubclassFeature
            ? FeatureBlocks(feature.Name, feature.Description, SubclassFeatureHeadingTag)
            : IsOptional(feature) ? OptionalFeatureBlocks(feature) : FeatureBlocks(feature.Name, feature.Description, FeatureHeadingTag);
    }

    /// <summary>A feature that enhances or replaces another, if the DM allows it: its first line says "4th-level ... feature".</summary>
    internal static bool IsOptional(ClassFeature feature) => OptionalFeatureLine().IsMatch(FirstLine(feature.Description).Trim());

    private static void AddClass(BookDocument document, ClassChapter chapter, string intro)
    {
        CharacterClass characterClass = chapter.Class;

        // Lore: its opening paragraphs under the drop cap, then the class table, then the rest of the lore.
        List<BookBlock> lore = [.. BookText.Parse(characterClass.Description)];
        int opening = lore.TakeWhile(block => block.Kind == BookBlockKind.Paragraph).Count();
        if (!string.IsNullOrWhiteSpace(intro))
        {
            document.AddIntro(intro);
        }
        else if (opening > 0)
        {
            document.AddIntro(string.Join("\n", lore.Take(opening).Select(block => block.Text)));
            lore.RemoveRange(0, opening);
        }

        document.Add(ClassBookTables.ClassTable(characterClass));
        document.AddRange(lore.Select(block => BookHtml.Block(block, FeatureHeadingTag)));

        AddClassFeatures(document, characterClass);
        AddOptionalFeatures(document, characterClass.Features);
        AddSubclasses(document, chapter);
    }

    private static void AddClassFeatures(BookDocument document, CharacterClass characterClass)
    {
        string name = characterClass.Name.ToLowerInvariant();
        document.Add(ClassFeaturesHeading);
        document.Add("<p>" + BookHtml.Encode($"As {EnglishText.Article(name)} {name}, you gain the following class features.") + "</p>");
        document.AddRange(ClassBookBasics.Blocks(characterClass));
        foreach (ClassFeature feature in CoreFeatures(characterClass.Features))
        {
            document.AddRange(FeatureBlocks(feature.Name, feature.Description, FeatureHeadingTag));
        }
    }

    private static void AddOptionalFeatures(BookDocument document, IEnumerable<ClassFeature> features)
    {
        List<ClassFeature> optional = OncePerName(features.Where(IsOptional));
        if (optional.Count == 0)
        {
            return;
        }

        document.Add("<h2 class=\"keep-next\">Optional Class Features</h2>");
        document.Add("<p>" + BookHtml.Encode("These features are optional: you gain them only if your DM allows it. Each one says the level at which you gain it and the feature it enhances or replaces.") + "</p>");
        foreach (ClassFeature feature in optional)
        {
            document.AddRange(OptionalFeatureBlocks(feature));
        }
    }

    /// <summary>An optional feature: its first line ("4th-level fighter feature, which replaces...") prints in italics under the name.</summary>
    private static List<string> OptionalFeatureBlocks(ClassFeature feature)
    {
        string[] lines = feature.Description.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        string firstLine = lines[0].Trim();
        bool hasSubtitle = OptionalFeatureLine().IsMatch(firstLine);
        string description = string.Join("\n", hasSubtitle ? lines.Skip(1) : lines);
        return FeatureBlocks(feature.Name, description, FeatureHeadingTag, hasSubtitle ? firstLine.Trim('*') : "");
    }

    private static void AddSubclasses(BookDocument document, ClassChapter chapter)
    {
        if (chapter.Subclasses.Count == 0)
        {
            return;
        }

        string title = string.IsNullOrWhiteSpace(chapter.Class.SubclassTitle) ? DefaultSubclassTitle : chapter.Class.SubclassTitle;
        document.Add("<h2 class=\"keep-next\">" + BookHtml.Encode(EnglishText.Plural(title)) + "</h2>");
        foreach (Subclass subclass in chapter.Subclasses)
        {
            AddSubclass(document, chapter.Class, subclass);
        }
    }

    private static void AddSubclass(BookDocument document, CharacterClass characterClass, Subclass subclass)
    {
        document.AddRange(SubclassHeadBlocks(characterClass, subclass));
        foreach (ClassFeature feature in OncePerName(subclass.Features))
        {
            document.AddRange(FeatureBlocks(feature.Name, feature.Description, SubclassFeatureHeadingTag));
        }
    }

    /// <summary>A subclass's title, description and own table (when it has columns with values).</summary>
    private static List<string> SubclassHeadBlocks(CharacterClass characterClass, Subclass subclass)
    {
        List<string> blocks = ["<h3 class=\"keep-next\">" + BookHtml.Rich(subclass.Name.Trim()) + "</h3>"];
        blocks.AddRange(BookText.Parse(subclass.Description).Select(block => BookHtml.Block(block, SubclassFeatureHeadingTag)));
        if (subclass.Columns.Count > 0)
        {
            blocks.Add(ClassBookTables.SubclassTable(characterClass, subclass));
        }

        return blocks;
    }

    /// <summary>The feature's heading (kept with what follows it), an optional italic line under it, then its text.</summary>
    private static List<string> FeatureBlocks(string name, string description, int headingTag, string subtitle = "")
    {
        List<string> blocks = [$"<h{headingTag} class=\"keep-next\">{BookHtml.Rich(name.Trim())}</h{headingTag}>"];
        if (subtitle.Length > 0)
        {
            blocks.Add("<p class=\"subtitle keep-next\">" + BookHtml.Rich(subtitle) + "</p>");
        }

        blocks.AddRange(BookText.Parse(description).Select(block => BookHtml.Block(block, headingTag + 1)));
        return blocks;
    }

    /// <summary>One feature per name (without what is between parentheses at the end): the first one, in level order.</summary>
    private static List<ClassFeature> OncePerName(IEnumerable<ClassFeature> features) =>
    [
        .. features
            .OrderBy(feature => feature.Level)
            .GroupBy(feature => NameWithoutParentheses(feature.Name))
            .Select(OneFeature)
            .OrderBy(feature => feature.Level),
    ];

    private static ClassFeature OneFeature(IGrouping<string, ClassFeature> sameName)
    {
        ClassFeature first = sameName.First();
        List<int> levels = [.. sameName.Select(feature => feature.Level).Distinct().Order()];
        string description = first.Description;

        // The book writes the Ability Score Improvement once, for all its levels.
        if (levels.Count > 1 && AbilityScoreImprovementStart().IsMatch(description))
        {
            string laterLevels = EnglishText.JoinWithAnd([.. levels.Skip(1).Select(Ordinal.Of)]);
            description = AbilityScoreImprovementStart().Replace(description, "When you reach $1 level, and again at " + laterLevels + " level,", 1);
        }

        return first with { Name = sameName.Count() > 1 ? sameName.Key : first.Name, Description = description };
    }

    private static string NameWithoutParentheses(string name) => FinalParentheses().Replace(name.Trim(), "");

    private static string FirstLine(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')[0];

    [GeneratedRegex(@"\s*\([^)]*\)\s*$")]
    private static partial Regex FinalParentheses();

    [GeneratedRegex(@"^\*?\d+(st|nd|rd|th)-level\b[^\n]*\bfeature\b", RegexOptions.IgnoreCase)]
    private static partial Regex OptionalFeatureLine();

    [GeneratedRegex(@"^When you reach (\d+(?:st|nd|rd|th)) level,")]
    private static partial Regex AbilityScoreImprovementStart();
}
