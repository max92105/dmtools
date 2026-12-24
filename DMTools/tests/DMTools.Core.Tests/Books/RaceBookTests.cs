using DMTools.Core.Books;
using DMTools.Domain.Races;

namespace DMTools.Core.Tests.Books;

public class RaceBookTests
{
    [Theory]
    [InlineData(3, "3")]
    [InlineData(0, "0")]
    [InlineData(-2, "\u22122")]
    public void A_drawback_costs_a_true_minus(int cost, string expected) => Assert.Equal(expected, RaceBook.Cost(cost));

    [Fact]
    public void An_effect_is_one_paragraph()
        => Assert.Equal("You see. In the dark.", RaceBook.Effect("You see.\r\n\r\n  In the dark.  "));

    [Fact]
    public void Common_traits_say_who_can_buy_them()
    {
        IReadOnlyList<string> blocks = RaceBook.SectionBlocks(new RaceBookSection(null, []));

        Assert.Equal(
            "<div class=\"entry-head keep-next\"><h3>Common Traits</h3><p>Every character can buy these traits, whatever their race.</p></div>",
            Assert.Single(blocks));
    }

    [Fact]
    public void A_race_description_opens_under_its_header_then_the_traits_follow()
    {
        var race = new Race { Name = "Elf", Description = "Elves are graceful." };
        var trait = new RaceTrait { Name = "Darkvision.", Cost = 2, Description = "You see in the dark." };

        IReadOnlyList<string> blocks = RaceBook.SectionBlocks(new RaceBookSection(race, [trait]));

        Assert.Equal("<div class=\"entry-head keep-next\"><h3>Elf Traits</h3><p>Elves are graceful.</p></div>", blocks[0]);
        Assert.Contains("<span class=\"trait-name\">Darkvision.</span> You see in the dark.</td><td>2</td>", blocks[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Check_reports_bullets_in_a_table_cell()
        => Assert.Contains(RaceBook.Check(new RaceTrait { Description = "Choose:\n• Fire" }), problem => problem.StartsWith("Bullets", StringComparison.Ordinal));
}
