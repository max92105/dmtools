using Data.Objects;
using DMTools.Helpers.Book;
using DMTools.TestKit;

namespace DMTools.Regression.Tests.Legacy;

[Collection(SharedLegacyDatabase.Name)]
public class BookExportRegressionTests(LegacyDatabaseFixture database)
{
    private const string ClassesFooter = "Part 1 | Classes";

    private static readonly string[] AllClassesSample = ["Barbarian", "Wizard"];

    [Fact]
    public void Homebrew_feats_export_is_unchanged()
    {
        using var culture = CultureScope.English();
        IEnumerable<Feat> homebrew = database.Feats.Where(feat => feat.Source == "Homebrew");

        BookDocument book = FeatBookExporter.Build(
            homebrew, "Homebrew Feats", "Homebrew Feats", "These feats belong to our table's ruleset.");

        ApprovedFile.Verify(BookSource.Of(book), "book-feats-homebrew", "html");
    }

    [Fact]
    public void All_feats_export_is_unchanged()
    {
        using var culture = CultureScope.English();

        BookDocument book = FeatBookExporter.Build(database.Feats, "All Feats", "Part 1 | Customization Options", null);

        ApprovedFile.Verify(BookSource.Of(book), "book-feats-all", "html");
    }

    [Fact]
    public void Race_points_export_is_unchanged()
    {
        using var culture = CultureScope.English();

        BookDocument book = RaceBookExporter.Build(
            RaceSections(), "Race Points", "Race Points", "Build your ancestry with Race Points.");

        ApprovedFile.Verify(BookSource.Of(book), "book-races", "html");
    }

    [Theory]
    [InlineData("Barbarian")]
    [InlineData("Wizard")]
    [InlineData("Fighter")]
    public void Class_export_is_unchanged(string className)
    {
        using var culture = CultureScope.English();
        CharacterClass characterClass = PlayersHandbookClass(className);

        BookDocument book = ClassBookExporter.Build(
            characterClass, SubclassesOf(characterClass), className, ClassesFooter, null);

        ApprovedFile.Verify(BookSource.Of(book), $"book-class-{className.ToLowerInvariant()}", "html");
    }

    [Fact]
    public void All_classes_export_is_unchanged()
    {
        using var culture = CultureScope.English();
        IEnumerable<ClassBookExporter.Chapter> chapters = AllClassesSample
            .Select(PlayersHandbookClass)
            .Select(characterClass => new ClassBookExporter.Chapter
            {
                Class = characterClass,
                Subclasses = SubclassesOf(characterClass),
            });

        BookDocument book = ClassBookExporter.BuildAll(chapters, "Classes", ClassesFooter, null);

        ApprovedFile.Verify(BookSource.Of(book), "book-classes-all", "html");
    }

    /// <summary>The common traits first, then each race, as the Races page exports them.</summary>
    private List<RaceBookExporter.Section> RaceSections()
        => new Race?[] { null }.Concat(database.Races)
            .Select(race => new RaceBookExporter.Section
            {
                Race = race,
                Traits = database.RaceTraits
                    .Where(trait => trait.RaceId == (race?.Id ?? Guid.Empty))
                    .OrderBy(trait => trait.SortOrder)
                    .ToList(),
            })
            .ToList();

    private CharacterClass PlayersHandbookClass(string name)
        => database.Classes.First(characterClass => characterClass.Name == name && characterClass.Source == "PHB");

    /// <summary>The subclasses outside Unearthed Arcana, the Player's Handbook ones first.</summary>
    private List<Subclass> SubclassesOf(CharacterClass characterClass)
        => database.Subclasses
            .Where(subclass => subclass.ClassId == characterClass.Id && !subclass.Source.StartsWith("UA", StringComparison.Ordinal))
            .OrderBy(subclass => subclass.Source == "PHB" ? 0 : 1)
            .ThenBy(subclass => subclass.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
