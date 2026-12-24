using DMTools.Core.Books;
using DMTools.Domain.Classes;

namespace DMTools.Core.Tests.Books;

public class ClassBookTests
{
    [Fact]
    public void A_feature_gained_at_several_levels_prints_once_under_its_name()
    {
        ClassFeature[] features =
        [
            new() { Level = 9, Name = "Brutal Critical (1 die)", Description = "One die." },
            new() { Level = 13, Name = "Brutal Critical (2 dice)", Description = "Two dice." },
        ];

        ClassFeature feature = Assert.Single(ClassBook.CoreFeatures(features));

        Assert.Equal("Brutal Critical", feature.Name);
        Assert.Equal("One die.", feature.Description);
    }

    [Fact]
    public void The_ability_score_improvement_names_all_its_levels()
    {
        ClassFeature[] features =
        [
            new() { Level = 4, Name = "Ability Score Improvement", Description = "When you reach 4th level, you can increase..." },
            new() { Level = 8, Name = "Ability Score Improvement", Description = "When you reach 4th level, you can increase..." },
            new() { Level = 12, Name = "Ability Score Improvement", Description = "When you reach 4th level, you can increase..." },
        ];

        ClassFeature feature = Assert.Single(ClassBook.CoreFeatures(features));

        Assert.StartsWith("When you reach 4th level, and again at 8th and 12th level,", feature.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void Only_the_first_subclass_feature_reminder_is_kept()
    {
        ClassFeature[] features =
        [
            new() { Level = 3, Name = "Primal Path", GainsSubclassFeature = true },
            new() { Level = 6, Name = "Path feature", GainsSubclassFeature = true },
            new() { Level = 10, Name = "Path feature", GainsSubclassFeature = true },
        ];

        Assert.Equal(["Primal Path"], ClassBook.CoreFeatures(features).Select(feature => feature.Name));
    }

    [Fact]
    public void An_optional_feature_says_its_level_on_its_first_line()
    {
        Assert.True(ClassBook.IsOptional(new ClassFeature { Description = "*3rd-level barbarian feature, which enhances Rage*\nText" }));
        Assert.False(ClassBook.IsOptional(new ClassFeature { Description = "You can rage." }));
    }

    [Fact]
    public void The_class_table_spans_both_columns_when_it_has_many_columns()
    {
        var wizard = new CharacterClass
        {
            Name = "Wizard",
            Columns = [.. Enumerable.Range(1, 4).Select(slot => new ClassTableColumn { Name = slot.ToString(System.Globalization.CultureInfo.InvariantCulture) })],
        };

        string html = ClassBook.Build(new ClassChapter(wizard, []), new BookOptions("Wizard", "Classes")).ToHtml();

        Assert.Contains("<div class=\"table-block class-table wide\"><h5>The Wizard</h5>", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("light, medium, heavy, shields", "All armor, shields")]
    [InlineData("simple, martial", "Simple weapons, martial weapons")]
    [InlineData("", "None")]
    [InlineData("none", "None")]
    public void Proficiencies_read_as_the_book_writes_them(string written, string expected)
        => Assert.Equal(expected, ClassBookBasics.ProficiencyList(written));

    [Fact]
    public void A_number_of_skills_is_written_in_words()
        => Assert.Equal("Choose two from Arcana, Sleight of Hand", ClassBookBasics.SkillChoice("Choose 2 from Arcana, Sleight Of Hand"));
}
