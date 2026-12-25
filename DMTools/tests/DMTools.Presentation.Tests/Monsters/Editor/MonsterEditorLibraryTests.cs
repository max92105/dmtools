using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Monsters.Library;

namespace DMTools.Presentation.Tests.Monsters.Editor;

public sealed class MonsterEditorLibraryTests : IDisposable
{
    private readonly EditorHarness _harness = new();

    [Fact]
    public async Task An_action_of_the_library_replaces_the_row_with_this_monster_name_and_numbers()
    {
        SaveWolf();
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        editor.Name = "Kobold";
        ActionRow row = editor.Actions.Rows[0];
        PartLibraryForm? shown = null;
        _harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            shown = (PartLibraryForm)form;
            shown.NameFilter = "Bite";
            shown.Selected = shown.Shown.Single();
            return true;
        });

        await editor.ActionFromLibraryCommand.ExecuteAsync(row);

        // The goblin's Dexterity 14 (+2) and proficiency +2: DC 12, +4 to hit, DEX as the row's ability at first.
        Assert.Equal("DEX (+2)", shown!.Ability.Text);
        Assert.Equal("Bite", row.Name);
        Assert.Equal("Melee Weapon Attack: +4 to hit. The Kobold knocks it prone: DC 12 Strength saving throw.", row.Description);
        Assert.Equal(("DEX", false, 4), (row.AttackAbility, row.OverrideAttackBonus, row.EffectiveAttackBonus));
        Assert.Equal(("2d4", 2, "piercing"), (row.DamageDice, row.DamageBonus, row.DamageType));
    }

    [Fact]
    public async Task A_library_cancelled_changes_nothing()
    {
        SaveWolf();
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        _harness.Dialogs.FormAnswers.Enqueue(_ => false);

        await editor.AddTraitFromLibraryCommand.ExecuteAsync(null);

        Assert.Single(editor.Traits.Rows);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public async Task A_trait_of_the_library_is_added_as_a_new_row()
    {
        SaveWolf();
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        _harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            var library = (PartLibraryForm)form;
            library.MonsterFilter = "Wolf";
            library.Selected = library.Shown.Single();
            return true;
        });

        await editor.AddTraitFromLibraryCommand.ExecuteAsync(null);

        Assert.Equal(["Nimble Escape", "Pack Tactics"], editor.Traits.Rows.Select(row => row.Name));
        Assert.Equal("The Goblin has advantage on an attack roll.", editor.Traits.Rows[1].Description);
        Assert.Same(editor.Traits.Rows[1], editor.Traits.AddedRow);
        Assert.True(editor.IsDirty);
    }

    [Fact]
    public async Task Generate_writes_an_empty_description_from_the_fields()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        ActionRow scimitar = editor.Actions.Rows[0];

        await editor.GenerateDescriptionCommand.ExecuteAsync(scimitar);

        Assert.Equal("Melee Weapon Attack: +4 to hit, reach 5 ft., one target. Hit: 5 (1d6 + 2) slashing damage.", scimitar.Description);
        Assert.Empty(_harness.Dialogs.Asked);
    }

    [Fact]
    public async Task Generate_asks_before_replacing_a_description()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        ActionRow scimitar = editor.Actions.Rows[0];
        scimitar.Description = "Written by hand.";
        _harness.Dialogs.Confirmations.Enqueue(false);

        await editor.GenerateDescriptionCommand.ExecuteAsync(scimitar);

        Assert.Equal("Written by hand.", scimitar.Description);
        Assert.Single(_harness.Dialogs.Asked);
    }

    [Fact]
    public async Task A_typed_attack_bonus_loaded_is_kept()
    {
        MonsterStatBlock goblin = Goblins.Goblin();
        goblin.Actions[0].OverrideAttackBonus = true;
        goblin.Actions[0].AttackBonus = 9;

        MonsterEditorViewModel editor = await _harness.OpenAsync(goblin);

        Assert.Equal(9, editor.Actions.Rows[0].AttackBonus);
        Assert.Equal(9, editor.Build().Actions[0].AttackBonus);
    }

    public void Dispose() => _harness.Dispose();

    private void SaveWolf()
    {
        var wolf = new Monster { Name = "Wolf" };
        _harness.Monsters.Save(new MonsterStatBlock(wolf)
        {
            Traits = [new MonsterTrait { MonsterId = wolf.Id, Name = "Pack Tactics", Description = "The wolf has advantage on an attack roll." }],
            Actions =
            [
                new MonsterAction
                {
                    MonsterId = wolf.Id,
                    Name = "Bite",
                    Description = "Melee Weapon Attack: +4 to hit. The wolf knocks it prone: DC 11 Strength saving throw.",
                    AttackAbility = "DEX",
                    AttackBonus = 4,
                    Range = "Melee (5 ft.)",
                    DamageDice = "2d4",
                    DamageBonus = 2,
                    DamageType = "piercing",
                },
            ],
        });
    }
}
