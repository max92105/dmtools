using System.Globalization;
using DMTools.Core.Books;
using DMTools.Domain.Feats;

namespace DMTools.Core.Tests.Books;

public class FeatBookTests
{
    [Theory]
    [InlineData("+1 Charisma", true, "Increase your Charisma score by 1, to a maximum of 20.")]
    [InlineData("+1 Charisma", false, "Increase your Charisma score by 1.")]
    [InlineData("+2 Wisdom (max 22)", false, "Increase your Wisdom score by 2, to a maximum of 22.")]
    [InlineData("+1 to Strength or Dexterity", true, "Increase your Strength or Dexterity score by 1, to a maximum of 20.")]
    [InlineData("Strength +1", true, "Increase your Strength score by 1, to a maximum of 20.")]
    [InlineData("+1 to any ability score", true, "Increase one ability score of your choice by 1, to a maximum of 20.")]
    [InlineData("+1 to two ability scores of your choice", true, "Increase two ability scores of your choice by 1, to a maximum of 20.")]
    [InlineData("lots", true, "Ability Score Increase. lots")]
    public void An_ability_score_increase_is_written_as_the_book_does(string increase, bool official, string expected)
        => Assert.Equal(expected, Assert.Single(FeatBook.DescribeIncrease(increase, official)));

    [Fact]
    public void Several_increases_are_separated_by_semicolons()
        => Assert.Equal(2, FeatBook.DescribeIncrease("+1 Strength; +1 Dexterity", official: true).Count);

    [Fact]
    public void A_feat_with_an_increase_lists_its_benefits()
    {
        var feat = new Feat { Name = "Athlete", Source = "PHB", AbilityIncrease = "+1 Strength", Description = "You climb fast." };

        IReadOnlyList<BookBlock> blocks = FeatBook.Blocks(feat);

        Assert.Equal(
            [
                BookBlock.Paragraph(FeatBook.BenefitsLeadIn),
                BookBlock.Bullet("Increase your Strength score by 1, to a maximum of 20."),
                BookBlock.Bullet("You climb fast."),
            ],
            blocks);
    }

    [Fact]
    public void A_homebrew_feat_with_two_benefits_lists_them_and_nests_the_options()
    {
        var feat = new Feat { Name = "X", Source = "Homebrew", Description = "You gain darkvision.\nChoose one:\n• Fire\n• Cold" };

        IReadOnlyList<BookBlock> blocks = FeatBook.Blocks(feat);

        Assert.Equal(
            [
                BookBlock.Paragraph(FeatBook.BenefitsLeadIn),
                BookBlock.Bullet("You gain darkvision."),
                BookBlock.Bullet("Choose one:"),
                BookBlock.Option("Fire"),
                BookBlock.Option("Cold"),
            ],
            blocks);
    }

    [Fact]
    public void An_official_feat_in_prose_prints_as_written()
    {
        var feat = new Feat { Name = "Lucky", Source = "PHB", Description = "You have inexplicable luck.\nYou have 3 luck points." };

        Assert.All(FeatBook.Blocks(feat), block => Assert.Equal(BookBlockKind.Paragraph, block.Kind));
    }

    [Fact]
    public void Check_reports_a_bullet_without_an_introduction()
    {
        var feat = new Feat { Name = "X", Description = "You gain this.\n• Fire" };

        Assert.Contains(FeatBook.Check(feat), problem => problem.StartsWith("Line 2 is a bullet", StringComparison.Ordinal));
    }

    [Fact]
    public void Check_is_empty_for_a_well_written_feat()
        => Assert.Empty(FeatBook.Check(new Feat { Name = "Alert", Description = "You can't be surprised while you are conscious." }));

    [Fact]
    public void The_order_of_the_feats_is_the_same_in_every_language()
    {
        Feat[] feats = [new() { Name = "Iron" }, new() { Name = "ıdle" }, new() { Name = "Idle" }];
        string english = NamesInBook(feats, "en-US");

        Assert.Equal(english, NamesInBook(feats, "tr-TR"));
        Assert.Equal(english, NamesInBook(feats, "sv-SE"));
    }

    private static string NamesInBook(IEnumerable<Feat> feats, string cultureName)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
        try
        {
            return FeatBook.Build(feats, new BookOptions("Feats", "Feats")).ToHtml();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
