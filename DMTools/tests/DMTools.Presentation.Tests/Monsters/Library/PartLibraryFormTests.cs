using DMTools.Core.Monsters;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters.Library;
using Microsoft.Extensions.Time.Testing;

namespace DMTools.Presentation.Tests.Monsters.Library;

public sealed class PartLibraryFormTests : IDisposable
{
    private readonly FakeTimeProvider _time = new();
    private readonly PartLibraryForm<MonsterTrait> _form;

    public PartLibraryFormTests() =>
        _form = new PartLibraryForm<MonsterTrait>(
            "Special abilities library",
            [
                Entry("Goblin", "Nimble Escape", "The goblin can take the Disengage or Hide action as a bonus action."),
                Entry("Wolf", "Keen Hearing and Smell", "The wolf has advantage on Wisdom (Perception) checks. DC 12."),
                Entry("Wolf", "Pack Tactics", "The wolf has advantage on an attack roll against a creature."),
            ],
            new PartLibraryRules<MonsterTrait>(
                trait => trait.Name,
                trait => trait.Description,
                (entry, ability) => PartLibrary.ApplyTrait(entry, "Bear", ability, 2)),
            [new AbilityChoice("STR", 4), new AbilityChoice("DEX", 0)],
            "",
            _time);

    [Fact]
    public void Every_part_is_listed_and_nothing_is_chosen_at_first()
    {
        Assert.Equal(3, _form.Shown.Count);
        Assert.Equal("3 of 3", _form.CountText);
        Assert.False(_form.CanAccept);
        Assert.Same(AbilityItem.KeepNumbers, _form.Ability);
    }

    [Fact]
    public void The_monster_and_name_filters_apply_at_once()
    {
        _form.MonsterFilter = "wolf";
        _form.NameFilter = "pack";

        Assert.Equal(["Pack Tactics"], _form.Shown.Select(row => row.Name));
    }

    [Fact]
    public void The_text_filter_applies_once_typing_pauses()
    {
        _form.TextFilter = "disengage";
        Assert.Equal(3, _form.Shown.Count);

        _time.Advance(PartLibraryForm.TypingPause);

        Assert.Equal(["Nimble Escape"], _form.Shown.Select(row => row.Name));
    }

    [Fact]
    public void A_choice_hidden_by_a_filter_is_no_longer_chosen()
    {
        _form.Selected = _form.Shown[0];

        _form.MonsterFilter = "wolf";

        Assert.Null(_form.Selected);
        Assert.False(_form.CanAccept);
    }

    [Fact]
    public void The_preview_shows_the_part_on_this_monster_with_the_ability_chosen()
    {
        _form.Selected = _form.Shown[1];
        Assert.Equal("Keen Hearing and Smell. The Bear has advantage on Wisdom (Perception) checks. DC 12.", _form.Preview);

        _form.Ability = _form.Abilities.Single(item => item.Text == "STR (+4)");

        Assert.EndsWith("DC 14.", _form.Preview, StringComparison.Ordinal);
        Assert.Equal("The Bear has advantage on Wisdom (Perception) checks. DC 14.", _form.Applied!.Description);
    }

    [Fact]
    public void The_ability_starts_on_the_one_given()
    {
        using var form = new PartLibraryForm<MonsterTrait>(
            "Library", [], new PartLibraryRules<MonsterTrait>(trait => trait.Name, trait => trait.Description, (entry, _) => entry.Part),
            [new AbilityChoice("STR", 4), new AbilityChoice("DEX", 0)], "dex", _time);

        Assert.Equal("DEX (+0)", form.Ability.Text);
    }

    public void Dispose() => _form.Dispose();

    private static LibraryEntry<MonsterTrait> Entry(string monster, string name, string description) =>
        new(monster, new MonsterTrait { Name = name, Description = description });
}
