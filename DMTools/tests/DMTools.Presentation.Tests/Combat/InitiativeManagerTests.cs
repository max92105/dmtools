using DMTools.Domain.Combat;
using DMTools.Domain.Encounters;
using DMTools.Presentation.Characters;
using DMTools.Presentation.Combat;
using DMTools.Presentation.Encounters;

namespace DMTools.Presentation.Tests.Combat;

public sealed class InitiativeManagerTests
{
    [Fact]
    public async Task Monsters_join_with_the_hp_and_ac_shown_and_the_fight_is_saved_once()
    {
        using var harness = new InitiativeHarness(10, 4);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        InitiativeHarness.Choose(page, harness.Goblin);
        Assert.Equal((7, 15), (page.HitPoints, page.ArmorClass));
        page.HitPoints = 9;
        page.Quantity = 2;

        page.AddMonstersCommand.Execute(null);

        // Dexterity 14: +2.
        Assert.Equal([("1 - Goblin", 12), ("2 - Goblin", 6)], page.Combatants.Select(row => (row.Name, row.Entry.Initiative)));
        Assert.All(page.Combatants, row => Assert.Equal("9 / 9", row.HitPointsText));
        Assert.Equal(1, page.Quantity);
        Assert.Equal(1, harness.Fight.SaveCount);
        Assert.Equal(2, harness.Fight.Load().Count);
    }

    [Fact]
    public async Task The_dexterity_modifier_is_rounded_down()
    {
        using var harness = new InitiativeHarness(10);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        InitiativeHarness.Choose(page, harness.Ogre);

        page.AddMonstersCommand.Execute(null);

        // Dexterity 9: −1 (1.x gave +0).
        Assert.Equal(9, page.Combatants[0].Entry.Initiative);
    }

    [Fact]
    public async Task The_turn_shows_the_monster_stat_block_and_a_line_for_a_character()
    {
        using var harness = new InitiativeHarness(15);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        AddGoblins(page, harness, 1);
        PlayerRow aria = page.Players.Single();
        aria.Initiative = 5;
        page.AddPlayerCommand.Execute(aria);

        page.NextTurnCommand.Execute(null);
        Assert.Equal("Goblin", page.StatBlockTitle);
        Assert.Contains("Goblin", page.StatBlockHtml, StringComparison.Ordinal);
        Assert.Equal("", page.CharacterTurn);

        page.NextTurnCommand.Execute(null);
        Assert.Equal("Aria \u2014 player character", page.CharacterTurn);
        Assert.Same(page.Combatants[1], page.CurrentRow);
    }

    [Fact]
    public async Task A_monster_at_0_hp_leaves_and_undo_brings_it_back_with_its_conditions()
    {
        using var harness = new InitiativeHarness(15);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        AddGoblins(page, harness, 1);
        CombatantRow goblin = page.Combatants[0];
        harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            ((ConditionsForm)form).Toggles.Single(toggle => toggle.Name == "Prone").IsOn = true;
            return true;
        });
        await page.EditConditionsCommand.ExecuteAsync(goblin);
        goblin = page.Combatants[0];
        goblin.AmountText = "50";

        page.DamageCommand.Execute(goblin);
        Assert.Empty(page.Combatants);
        Assert.Contains("1 - Goblin is down: removed from the fight (Undo brings it back).", harness.Notices.Shown);

        page.UndoCommand.Execute(null);

        CombatantRow back = Assert.Single(page.Combatants);
        Assert.Equal(("7 / 7", true), (back.HitPointsText, back.Entry.IsProne));
        Assert.Single(harness.Fight.Load());
    }

    [Fact]
    public async Task Damage_and_healing_use_the_amount_typed()
    {
        using var harness = new InitiativeHarness();
        InitiativeManagerViewModel page = await harness.OpenAsync();
        page.Players[0].Initiative = 12;
        page.AddPlayerCommand.Execute(page.Players[0]);
        page.Combatants[0].AmountText = "10";
        page.DamageCommand.Execute(page.Combatants[0]);
        Assert.Equal("28 / 38", page.Combatants[0].HitPointsText);

        page.Combatants[0].AmountText = "abc";
        page.HealCommand.Execute(page.Combatants[0]);
        Assert.Equal("28 / 38", page.Combatants[0].HitPointsText);

        page.Combatants[0].AmountText = "100";
        page.HealCommand.Execute(page.Combatants[0]);
        Assert.Equal("38 / 38", page.Combatants[0].HitPointsText);
    }

    [Fact]
    public async Task End_fight_asks_first()
    {
        using var harness = new InitiativeHarness(15);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        AddGoblins(page, harness, 1);
        harness.Dialogs.Confirmations.Enqueue(false);
        await page.ResetCommand.ExecuteAsync(null);
        Assert.Single(page.Combatants);

        harness.Dialogs.Confirmations.Enqueue(true);
        await page.ResetCommand.ExecuteAsync(null);

        Assert.Empty(page.Combatants);
        Assert.Empty(harness.Fight.Load());
        Assert.Equal(1, page.Wave);
    }

    [Fact]
    public async Task Run_from_the_builder_adds_the_encounter_once_and_leaves_out_a_deleted_monster()
    {
        using var harness = new InitiativeHarness(10, 11);
        await harness.Navigation.NavigateToAsync<EncounterBuilderViewModel>();
        var builder = (EncounterBuilderViewModel)harness.Navigation.CurrentPage!;
        builder.Picker.Selected = builder.Picker.Monsters.Single(choice => choice.Name == "Goblin");
        builder.AddQuantity = 2;
        builder.AddCommand.Execute(null);
        builder.Picker.Selected = builder.Picker.Monsters.Single(choice => choice.Name == "Ogre");
        builder.AddCommand.Execute(null);
        harness.Monsters.Delete(harness.Ogre.Id);

        await builder.RunCommand.ExecuteAsync(null);
        InitiativeManagerViewModel page = harness.Page;
        page.OnShown();

        Assert.Equal(["2 - Goblin", "1 - Goblin"], harness.Names());
        Assert.Equal(2, harness.Fight.Load().Count);
        Assert.Contains("Left out (deleted since): Ogre.", harness.Notices.Shown);
    }

    [Fact]
    public async Task An_encounter_arriving_in_a_fight_with_monsters_comes_as_the_next_wave()
    {
        using var harness = new InitiativeHarness(15, 10, 3);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        AddGoblins(page, harness, 1);
        var encounter = new Encounter { Name = "Reinforcements" };
        harness.Encounters.Save(encounter,
        [
            new EncounterEntry { EncounterId = encounter.Id, MonsterId = harness.Goblin.Id, MonsterName = "Goblin", Quantity = 1 },
            new EncounterEntry { EncounterId = encounter.Id, MonsterId = Guid.NewGuid(), MonsterName = "Gone", Quantity = 1, SortOrder = 1 },
        ]);
        harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            var load = (LoadEncounterForm)form;
            load.Encounters.Selected = load.Encounters.Shown.Single();
            return true;
        });

        await page.LoadEncounterCommand.ExecuteAsync(null);

        InitiativeEntry arrived = page.Combatants.Single(row => row.Name == "2 - Goblin").Entry;
        Assert.Equal((2, InitiativeManagerViewModel.WaveColors[1]), (arrived.Wave, arrived.WaveColor));
        Assert.Equal("Added to the fight in progress as wave 2. Left out (deleted since): Gone.", harness.Notices.Shown[^1]);
    }

    [Fact]
    public async Task A_character_joins_once_and_an_edit_reaches_the_fight()
    {
        using var harness = new InitiativeHarness(14);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        page.ShowPlayersCommand.Execute(null);
        page.RollPlayerCommand.Execute(page.Players[0]);
        Assert.Equal(17, page.Players[0].Initiative);

        page.AddPlayerCommand.Execute(page.Players[0]);
        Assert.True(page.Players[0].IsInTheFight);
        Assert.False(page.AddPlayerCommand.CanExecute(page.Players[0]));

        harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            var edit = (PcEditorForm)form;
            edit.ArmorClass = 18;
            edit.MaxHp = 30;
            return true;
        });
        await page.OpenPlayerCommand.ExecuteAsync(page.Players[0]);

        Assert.Equal((18, "30 / 30"), (page.Combatants[0].ArmorClass, page.Combatants[0].HitPointsText));
        Assert.Equal(17, page.Combatants[0].Entry.Initiative);
    }

    [Fact]
    public async Task An_initiative_typed_moves_the_combatant_and_the_same_value_saves_nothing()
    {
        using var harness = new InitiativeHarness(15, 10);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        AddGoblins(page, harness, 2);
        int saves = harness.Fight.SaveCount;

        page.CommitInitiative(page.Combatants[0], " 17 ");
        Assert.Equal(saves, harness.Fight.SaveCount);

        page.CommitInitiative(page.Combatants[1], "20");
        Assert.Equal(["2 - Goblin", "1 - Goblin"], harness.Names());

        page.CommitName(page.Combatants[0], "  Sneaky ");
        page.CommitName(page.Combatants[0], " ");
        Assert.Equal("Sneaky", page.Combatants[0].Name);
    }

    [Fact]
    public async Task A_save_that_fails_keeps_the_fight_and_says_so_once()
    {
        using var harness = new InitiativeHarness(15, 10);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        harness.Fight.FailSaves = true;

        AddGoblins(page, harness, 1);
        AddGoblins(page, harness, 1);

        Assert.Equal(2, page.Combatants.Count);
        Assert.Single(harness.Notices.Shown, notice => notice.StartsWith("The fight could not be saved", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_conditions_dialog_points_out_an_immunity_and_a_condition_is_removed_by_a_click()
    {
        using var harness = new InitiativeHarness(10);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        InitiativeHarness.Choose(page, harness.Ogre);
        page.AddMonstersCommand.Execute(null);
        ConditionsForm? shown = null;
        harness.Dialogs.FormAnswers.Enqueue(form =>
        {
            shown = (ConditionsForm)form;
            shown.Toggles.Single(toggle => toggle.Name == "Poisoned").IsOn = true;
            return true;
        });

        await page.EditConditionsCommand.ExecuteAsync(page.Combatants[0]);

        Assert.True(shown!.Toggles.Single(toggle => toggle.Name == "Poisoned").IsImmune);
        Assert.Equal("1 - Ogre is immune to Poisoned.", shown.ImmunityWarning);
        ConditionChip chip = Assert.Single(page.Combatants[0].ConditionChips);
        page.RemoveConditionCommand.Execute(chip);
        Assert.Empty(page.Combatants[0].ConditionChips);
    }

    [Fact]
    public async Task The_fight_saved_is_read_back_with_its_wave_when_the_page_opens()
    {
        using var harness = new InitiativeHarness();
        harness.Fight.Save([new InitiativeEntry { MonsterId = harness.Goblin.Id, Name = "3 - Goblin", Initiative = 12, Wave = 3, IsCurrentTurn = true }]);

        InitiativeManagerViewModel page = await harness.OpenAsync();

        Assert.Equal(["3 - Goblin"], harness.Names());
        Assert.Equal(3, page.Wave);
        Assert.Equal("Goblin", page.StatBlockTitle);
    }

    [Fact]
    public async Task A_stat_block_asked_for_stays_until_the_turn_moves_and_an_empty_fight_shows_none()
    {
        using var harness = new InitiativeHarness(15, 10);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        AddGoblins(page, harness, 1);
        InitiativeHarness.Choose(page, harness.Ogre);
        page.AddMonstersCommand.Execute(null);
        page.NextTurnCommand.Execute(null);
        Assert.Equal("Goblin", page.StatBlockTitle);

        page.ShowStatBlockCommand.Execute(page.Combatants.Single(row => row.Name == "2 - Ogre"));
        page.Combatants[0].AmountText = "1";
        page.DamageCommand.Execute(page.Combatants[0]);
        Assert.Equal("Ogre", page.StatBlockTitle);

        harness.Dialogs.Confirmations.Enqueue(true);
        await page.ResetCommand.ExecuteAsync(null);
        Assert.Equal(("", ""), (page.StatBlockTitle, page.StatBlockHtml));
    }

    [Fact]
    public async Task An_encounter_run_with_a_failing_save_stays_and_undo_takes_it_back()
    {
        using var harness = new InitiativeHarness(10, 11);
        harness.Fight.FailSaves = true;
        var lines = new[] { new Core.Encounters.EncounterLine(harness.Goblin.Id, "Goblin", 2) };

        await harness.Navigation.NavigateToAsync<InitiativeManagerViewModel>(fight => fight.AddEncounter(lines));
        InitiativeManagerViewModel page = harness.Page;
        Assert.Equal(2, page.Combatants.Count);

        harness.Fight.FailSaves = false;
        page.UndoCommand.Execute(null);

        Assert.Empty(page.Combatants);
        Assert.Empty(harness.Fight.Load());
    }

    [Fact]
    public async Task A_change_that_changes_nothing_is_neither_saved_nor_remembered()
    {
        using var harness = new InitiativeHarness();
        InitiativeManagerViewModel page = await harness.OpenAsync();

        page.NextTurnCommand.Execute(null);

        Assert.Equal(0, harness.Fight.SaveCount);
        Assert.False(page.CanUndo);
    }

    [Fact]
    public async Task The_wave_box_follows_the_highest_wave_and_its_colour()
    {
        using var harness = new InitiativeHarness(10);
        harness.Fight.Save([new InitiativeEntry { MonsterId = harness.Goblin.Id, Name = "1 - Goblin", Wave = 2, WaveColor = "#55BB66" }]);

        InitiativeManagerViewModel page = await harness.OpenAsync();

        Assert.Equal((2, "#55BB66"), (page.Wave, page.WaveColor));
    }

    [Fact]
    public async Task Rows_are_kept_in_place_so_an_amount_typed_elsewhere_stays()
    {
        using var harness = new InitiativeHarness(15, 10);
        InitiativeManagerViewModel page = await harness.OpenAsync();
        AddGoblins(page, harness, 2);
        CombatantRow second = page.Combatants[1];
        second.AmountText = "4";

        page.CommitInitiative(page.Combatants[0], "1");

        Assert.Same(second, page.Combatants[0]);
        Assert.Equal("4", second.AmountText);
    }

    private static void AddGoblins(InitiativeManagerViewModel page, InitiativeHarness harness, int quantity)
    {
        InitiativeHarness.Choose(page, harness.Goblin);
        page.Quantity = quantity;
        page.AddMonstersCommand.Execute(null);
    }
}
