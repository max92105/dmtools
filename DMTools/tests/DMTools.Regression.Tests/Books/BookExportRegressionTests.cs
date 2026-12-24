using DMTools.Core.Books;
using DMTools.Domain.Classes;
using DMTools.Domain.Feats;
using DMTools.Domain.Races;
using DMTools.TestKit;

namespace DMTools.Regression.Tests.Books;

/// <summary>The book exports still produce the HTML recorded from DM Tools 1.x (Approved/book-*.approved.html).</summary>
public class BookExportRegressionTests(ShippedDatabaseContent database) : IClassFixture<ShippedDatabaseContent>
{
    private const string ClassesFooter = "Part 1 | Classes";
    private const string HomebrewSource = "Homebrew";

    private static readonly string[] AllClassesSample = ["Barbarian", "Wizard"];

    [Fact]
    public void Homebrew_feats_export_is_unchanged()
    {
        using var culture = CultureScope.English();
        IEnumerable<Feat> homebrew = database.Feats.Where(feat => feat.Source == HomebrewSource);

        BookDocument book = FeatBook.Build(
            homebrew, new BookOptions("Homebrew Feats", "Homebrew Feats", "These feats belong to our table's ruleset."));

        ApprovedFile.Verify(BookSource.Of(book), "book-feats-homebrew", "html");
    }

    [Fact]
    public void All_feats_export_is_unchanged()
    {
        using var culture = CultureScope.English();

        BookDocument book = FeatBook.Build(database.Feats, new BookOptions("All Feats", "Part 1 | Customization Options"));

        ApprovedFile.Verify(BookSource.Of(book), "book-feats-all", "html");
    }

    [Fact]
    public void Race_points_export_is_unchanged()
    {
        using var culture = CultureScope.English();

        BookDocument book = RaceBook.Build(
            RaceSections(), new BookOptions("Race Points", "Race Points", "Build your ancestry with Race Points."));

        ApprovedFile.Verify(BookSource.Of(book), "book-races", "html");
    }

    [Theory]
    [InlineData("Barbarian")]
    [InlineData("Wizard")]
    [InlineData("Fighter")]
    public void Class_export_is_unchanged(string className)
    {
        using var culture = CultureScope.English();

        BookDocument book = ClassBook.Build(Chapter(className), new BookOptions(className, ClassesFooter));

        ApprovedFile.Verify(BookSource.Of(book), $"book-class-{className.ToLowerInvariant()}", "html");
    }

    [Fact]
    public void All_classes_export_is_unchanged()
    {
        using var culture = CultureScope.English();

        BookDocument book = ClassBook.BuildAll(AllClassesSample.Select(Chapter), new BookOptions("Classes", ClassesFooter));

        ApprovedFile.Verify(BookSource.Of(book), "book-classes-all", "html");
    }

    /// <summary>The common traits first, then each race, as the Races page exports them.</summary>
    private List<RaceBookSection> RaceSections()
        => [.. new Race?[] { null }.Concat(database.Races)
            .Select(race => new RaceBookSection(
                race,
                [.. database.RaceTraits.Where(trait => trait.RaceId == (race?.Id ?? Guid.Empty)).OrderBy(trait => trait.SortOrder)]))];

    /// <summary>A Player's Handbook class with its subclasses outside Unearthed Arcana, the Player's Handbook ones first.</summary>
    private ClassChapter Chapter(string className)
    {
        CharacterClass characterClass = database.Classes.First(found => found.Name == className && found.Source == "PHB");
        List<Subclass> subclasses =
        [
            .. database.Subclasses
                .Where(subclass => subclass.ClassId == characterClass.Id && !subclass.Source.StartsWith("UA", StringComparison.Ordinal))
                .OrderBy(subclass => subclass.Source == "PHB" ? 0 : 1)
                .ThenBy(subclass => subclass.Name, StringComparer.OrdinalIgnoreCase),
        ];
        return new ClassChapter(characterClass, subclasses);
    }
}
