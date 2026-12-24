using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters.Editor;

namespace DMTools.Presentation.Tests.Monsters.Editor;

/// <summary>What the editor keeps, fills and normalises in the data it saves.</summary>
public sealed class MonsterEditorDataRulesTests : IDisposable
{
    private readonly EditorHarness _harness = new();

    [Fact]
    public async Task Free_text_outside_the_suggestions_is_shown_and_kept()
    {
        MonsterStatBlock odd = Goblins.Goblin();
        odd.Monster.Size = "Colossal";
        odd.Monster.Alignment = "Typically Neutral";
        odd.Monster.Type = "Swarm of Tiny Beasts";
        odd.Senses[0].SenseType = "Echolocation";
        MonsterEditorViewModel editor = await _harness.OpenAsync(odd);

        Assert.Contains("Colossal", editor.SizeChoices);
        Assert.Contains("Typically Neutral", editor.AlignmentChoices);
        Assert.Contains("Swarm of Tiny Beasts", editor.TypeChoices);

        editor.HitPoints = 8;
        editor.SaveCommand.Execute(null);

        MonsterStatBlock saved = _harness.Saved(odd.Monster.Id);
        Assert.Equal(("Colossal", "Typically Neutral", "Swarm of Tiny Beasts"), (saved.Monster.Size, saved.Monster.Alignment, saved.Monster.Type));
        Assert.Equal("Echolocation", Assert.Single(saved.Senses).SenseType);
    }

    [Fact]
    public async Task Fields_the_editor_does_not_show_are_kept()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.HitPoints = 8;
        editor.SaveCommand.Execute(null);

        Assert.Equal("MM", _harness.Saved(editor.Build().Monster.Id).Monster.Source);
    }

    [Fact]
    public async Task The_old_text_of_a_list_left_empty_is_cleared_so_an_import_cannot_bring_it_back()
    {
        MonsterStatBlock old = Goblins.Goblin();
        old.Monster.Senses = "darkvision 60 ft.";
        old.Monster.DamageResistances = "fire";
        MonsterEditorViewModel editor = await _harness.OpenAsync(old);

        editor.Senses.RemoveCommand.Execute(editor.Senses.Rows[0]);
        editor.SaveCommand.Execute(null);

        Monster saved = _harness.Saved(old.Monster.Id).Monster;
        Assert.Equal(("", ""), (saved.Senses, saved.DamageResistances));
    }

    [Fact]
    public async Task The_old_text_of_a_list_with_entries_is_kept()
    {
        MonsterStatBlock old = Goblins.Goblin();
        old.Monster.Speed = "30 ft. (40 ft. when running)";
        MonsterEditorViewModel editor = await _harness.OpenAsync(old);

        editor.HitPoints = 8;
        editor.SaveCommand.Execute(null);

        Assert.Equal("30 ft. (40 ft. when running)", _harness.Saved(old.Monster.Id).Monster.Speed);
    }

    [Fact]
    public async Task Each_ability_gets_one_score_a_missing_one_at_10()
    {
        MonsterStatBlock gaps = Goblins.Goblin();
        Guid id = gaps.Monster.Id;
        gaps = gaps with
        {
            AbilityScores =
            [
                new AbilityScore { MonsterId = id, AbilityId = Abilities.Strength.Id, Score = 8 },
                new AbilityScore { MonsterId = id, AbilityId = Abilities.Strength.Id, Score = 18 },
            ],
        };
        MonsterEditorViewModel editor = await _harness.OpenAsync(gaps);

        editor.HitPoints = 8;
        editor.SaveCommand.Execute(null);

        IReadOnlyList<AbilityScore> saved = _harness.Saved(id).AbilityScores;
        Assert.Equal(6, saved.Count);
        Assert.Equal(8, saved.Single(score => score.AbilityId == Abilities.Strength.Id).Score);
        Assert.Equal(10, saved.Single(score => score.AbilityId == Abilities.Wisdom.Id).Score);
    }

    [Fact]
    public async Task An_action_of_several_kinds_keeps_them_all()
    {
        MonsterStatBlock both = Goblins.Goblin();
        both.Actions[0].IsBonus = true;
        both.Actions[0].IsLegendary = true;
        MonsterEditorViewModel editor = await _harness.OpenAsync(both);

        editor.Actions.Rows[0].Name = "Quick Slash";
        editor.SaveCommand.Execute(null);

        MonsterAction saved = Assert.Single(_harness.Saved(both.Monster.Id).Actions);
        Assert.True(saved.IsBonus && saved.IsLegendary && !saved.IsReaction && !saved.IsLair);
    }

    [Fact]
    public async Task An_attack_bonus_comes_from_the_ability_unless_typed_in()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        ActionRow scimitar = editor.Actions.Rows[0];

        // Dexterity 14 (+2), proficiency +2 at challenge 1/4.
        Assert.Equal(4, editor.Build().Actions[0].AttackBonus);

        scimitar.OverrideAttackBonus = true;
        scimitar.AttackBonus = 6;
        Assert.Equal(6, editor.Build().Actions[0].AttackBonus);
    }

    [Fact]
    public async Task An_attack_ability_typed_in_small_letters_is_the_ability()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.Actions.Rows[0].AttackAbility = " dex";

        MonsterAction built = editor.Build().Actions[0];
        Assert.Equal(("DEX", 4), (built.AttackAbility, built.AttackBonus));
    }

    [Fact]
    public async Task A_typed_attack_bonus_starts_from_the_one_of_the_ability()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        ActionRow scimitar = editor.Actions.Rows[0];

        scimitar.OverrideAttackBonus = true;

        Assert.Equal(4, scimitar.AttackBonus);
    }

    [Fact]
    public async Task Proficient_fills_a_saving_throw_and_a_skill_from_the_score_and_the_proficiency()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        editor.ChallengeRating = editor.ChallengeRatingChoices.Single(choice => choice.Text == "5"); // proficiency +3

        AbilityScoreRow dexterity = editor.AbilityScores.Single(row => row.Ability == Abilities.Dexterity);
        dexterity.MakeProficientCommand.Execute(null);
        SkillRow perception = editor.Skills.Single(row => row.Skill == Skills.Perception);
        perception.MakeProficientCommand.Execute(null);

        Assert.Equal(5, dexterity.SavingThrowBonus);
        Assert.Equal(3, perception.Bonus);
    }

    [Fact]
    public async Task A_skill_set_to_0_leaves_the_stat_block()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.Skills.Single(row => row.Skill == Skills.Stealth).Bonus = 0;
        editor.SaveCommand.Execute(null);

        Assert.Empty(_harness.Saved(editor.Build().Monster.Id).Skills);
    }

    [Fact]
    public async Task Only_the_skills_the_monster_has_or_gets_a_bonus_in_are_saved()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        Assert.Equal(18, editor.Skills.Count);
        editor.Skills.Single(row => row.Skill == Skills.Perception).Bonus = 2;
        editor.SaveCommand.Execute(null);

        Assert.Equal(
            [Skills.Perception.Id, Skills.Stealth.Id],
            _harness.Saved(editor.Build().Monster.Id).Skills.Select(skill => skill.SkillId).Order());
    }

    public void Dispose() => _harness.Dispose();
}
