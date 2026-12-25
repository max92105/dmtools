using DMTools.Core.Books;
using DMTools.Domain.Classes;

namespace DMTools.Core.Tests.Books;

public sealed class ClassPreviewTests
{
    private static readonly CharacterClass Fighter = new()
    {
        Name = "Fighter",
        HitDie = 10,
        Description = "A knight in shining armor.",
        ArmorProficiencies = "light, medium, heavy, shields",
    };

    [Fact]
    public void The_subclasses_print_in_the_books_order_then_by_name()
    {
        Subclass[] subclasses =
        [
            new() { ClassId = Fighter.Id, Name = "Psi Warrior", Source = "TCE" },
            new() { ClassId = Fighter.Id, Name = "Gunslinger", Source = "Homebrew" },
            new() { ClassId = Fighter.Id, Name = "Champion", Source = "PHB" },
            new() { ClassId = Fighter.Id, Name = "Arcane Archer", Source = "XGE" },
            new() { ClassId = Fighter.Id, Name = "Brute", Source = "UA2017" },
            new() { ClassId = Guid.NewGuid(), Name = "Berserker", Source = "PHB" },
        ];

        ClassChapter chapter = ClassChapter.InPrintOrder(Fighter, subclasses);

        Assert.Equal(["Champion", "Arcane Archer", "Psi Warrior", "Gunslinger", "Brute"], chapter.Subclasses.Select(subclass => subclass.Name));
    }

    [Fact]
    public void The_class_preview_is_its_lore_then_its_first_class_features()
    {
        IReadOnlyList<string> blocks = ClassBook.ClassPreviewBlocks(Fighter);

        Assert.Equal("<p>A knight in shining armor.</p>", blocks[0]);
        Assert.Contains(blocks, block => block.Contains("Class Features", StringComparison.Ordinal));
        Assert.Contains(blocks, block => block.Contains("1d10 per fighter level", StringComparison.Ordinal));
    }

    [Fact]
    public void A_subclass_preview_has_its_table_named_after_its_class()
    {
        var subclass = new Subclass
        {
            Name = "Eldritch Knight",
            Columns = [new ClassTableColumn { Name = "Cantrips Known", Values = ["", "", "2"] }],
        };

        string table = ClassBook.SubclassPreviewBlocks(Fighter, subclass)[^1];

        Assert.Contains("Fighter Level", table, StringComparison.Ordinal);
        Assert.Contains("Cantrips Known", table, StringComparison.Ordinal);
    }

    [Fact]
    public void An_optional_feature_prints_its_first_line_in_italics_under_its_name()
    {
        var feature = new ClassFeature { Name = "Fighting Style Options", Description = "1st-level fighter feature, which adds options\nYou learn more." };

        IReadOnlyList<string> blocks = ClassBook.FeaturePreviewBlocks(feature, isSubclassFeature: false);

        Assert.Equal("<p class=\"subtitle keep-next\">1st-level fighter feature, which adds options</p>", blocks[1]);
    }

    [Fact]
    public void A_subclass_feature_has_a_smaller_heading()
    {
        IReadOnlyList<string> blocks = ClassBook.FeaturePreviewBlocks(new ClassFeature { Name = "Frenzy", Description = "You frenzy." }, isSubclassFeature: true);

        Assert.StartsWith("<h4", blocks[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Words_between_asterisks_run_in_italics_without_them()
    {
        IReadOnlyList<TextRun> runs = BookText.Runs("You cast *misty step* or *shield*.");

        Assert.Equal(
            [new("You cast ", false), new("misty step", true), new(" or ", false), new("shield", true), new(".", false)],
            runs);
    }
}
