using DMTools.Core.Books;

namespace DMTools.Core.Tests.Books;

public class EntryTextCleanerTests
{
    [Fact]
    public void A_description_gets_one_bullet_style_and_no_repeated_blank_lines()
        => Assert.Equal("Choose one:\n• Fire\n\n• Cold", EntryTextCleaner.Description("  Choose one :\r\n- Fire\n\n\n* Cold\n\n"));

    [Fact]
    public void A_negative_number_is_not_a_bullet()
        => Assert.Equal("-5 feet", EntryTextCleaner.Description("-5 feet"));

    [Fact]
    public void An_empty_text_stays_empty() => Assert.Equal("", EntryTextCleaner.Description(" \n \n"));

    [Fact]
    public void The_prerequisite_label_is_removed()
        => Assert.Equal("Dexterity 13 or higher", EntryTextCleaner.Prerequisite("Prerequisite: Dexterity 13 or higher."));

    [Fact]
    public void A_spaced_plus_sign_is_joined_to_its_number()
        => Assert.Equal("+1 Strength; +1 Dexterity", EntryTextCleaner.AbilityIncrease("+ 1 Strength;  + 1 Dexterity."));
}
