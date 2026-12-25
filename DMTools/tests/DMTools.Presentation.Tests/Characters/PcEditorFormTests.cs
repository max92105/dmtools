using DMTools.Domain.Characters;
using DMTools.Presentation.Characters;

namespace DMTools.Presentation.Tests.Characters;

public sealed class PcEditorFormTests
{
    [Fact]
    public void A_character_opens_with_its_numbers_even_beyond_what_the_boxes_suggest()
    {
        var character = new PlayerCharacter { Name = "Golem Rider", Level = 12, ArmorClass = 120, InitiativeBonus = -30, PassivePerception = 8, MaxHp = 20_000 };

        var form = new PcEditorForm(character, isNew: false);

        Assert.Equal("Edit Golem Rider", form.Title);
        PlayerCharacter saved = form.ToCharacter();
        Assert.Equal((120, -30, 20_000), (saved.ArmorClass, saved.InitiativeBonus, saved.MaxHp));
        Assert.Equal(character.Id, saved.Id);
    }

    [Fact]
    public void A_character_needs_a_name()
    {
        var form = new PcEditorForm(PcEditorForm.NewCharacter(), isNew: true);
        Assert.False(form.CanAccept);
        Assert.Equal(PcEditorForm.NoName, form.Problem);

        form.CharacterName = "  Aria  ";

        Assert.True(form.CanAccept);
        Assert.Equal("Aria", form.ToCharacter().Name);
    }

    [Fact]
    public void Numbers_beyond_what_1x_took_are_saved_within_it()
    {
        var form = new PcEditorForm(PcEditorForm.NewCharacter(), isNew: true) { CharacterName = "Aria", Level = 25, MaxHp = -4, ArmorClass = 40_000 };

        PlayerCharacter saved = form.ToCharacter();

        Assert.Equal((20, 0, 32_767), (saved.Level, saved.MaxHp, saved.ArmorClass));
    }
}
