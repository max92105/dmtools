using DMTools.Core.Combat;
using DMTools.Domain.Characters;
using DMTools.Domain.Combat;
using DMTools.TestKit.Fakes;

namespace DMTools.Core.Tests.Combat;

public sealed class InitiativeTrackerTests
{
    private static readonly Guid GoblinId = Guid.NewGuid();

    [Fact]
    public void Monsters_roll_d20_plus_dexterity_and_are_numbered_by_the_monsters_in_the_fight()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(10, 15, 3));

        IReadOnlyList<InitiativeEntry> added = tracker.AddMonsters(Goblins(3));

        Assert.Equal(["1 - Goblin", "2 - Goblin", "3 - Goblin"], added.Select(entry => entry.Name));
        Assert.Equal(["2 - Goblin", "1 - Goblin", "3 - Goblin"], tracker.Entries.Select(entry => entry.Name));
        Assert.Equal([17, 12, 5], tracker.Entries.Select(entry => entry.Initiative));
        Assert.All(added, entry => Assert.Equal((7, 7, 15, 1, "#E69A28"), (entry.HitPoints, entry.MaxHitPoints, entry.ArmorClass, entry.Wave, entry.WaveColor)));
    }

    [Theory]
    [InlineData(1, "Guard")]
    [InlineData(2, "Guard 1")]
    public void A_name_given_is_numbered_only_when_several_arrive(int quantity, string firstName)
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(10, 10));

        IReadOnlyList<InitiativeEntry> added = tracker.AddMonsters(Goblins(quantity) with { NameOverride = " Guard " });

        Assert.Equal(firstName, added[0].Name);
    }

    [Fact]
    public void Ties_keep_their_order_of_arrival()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(10, 10, 10));
        tracker.AddMonsters(Goblins(2));
        InitiativeEntry aria = tracker.AddCharacter(Aria(), 12);

        Assert.Equal(["1 - Goblin", "2 - Goblin", "Aria"], tracker.Entries.Select(entry => entry.Name));
        Assert.Equal([0, 1, 2], tracker.Entries.Select(entry => entry.TieBreaker));
        Assert.Equal((38, 16, 3, 0, InitiativeTracker.CharacterColor), (aria.HitPoints, aria.ArmorClass, aria.DexterityModifier, aria.Wave, aria.WaveColor));
    }

    [Fact]
    public void The_turn_starts_at_the_top_and_goes_round_both_ways()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(18, 10, 2));
        tracker.AddMonsters(Goblins(3));

        Assert.Equal("1 - Goblin", tracker.MoveTurn(1)!.Name);
        Assert.Equal("2 - Goblin", tracker.MoveTurn(1)!.Name);
        Assert.Equal("3 - Goblin", tracker.MoveTurn(1)!.Name);
        Assert.Equal("1 - Goblin", tracker.MoveTurn(1)!.Name);
        Assert.Equal("3 - Goblin", tracker.MoveTurn(-1)!.Name);
        Assert.Single(tracker.Entries, entry => entry.IsCurrentTurn);
    }

    [Fact]
    public void A_monster_at_0_hp_leaves_and_its_turn_passes_on()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(18, 10, 2));
        tracker.AddMonsters(Goblins(3));
        tracker.MoveTurn(1);
        InitiativeEntry first = tracker.MoveTurn(1)!;

        Assert.False(tracker.Damage(first, 3));
        Assert.Equal(4, first.HitPoints);
        Assert.True(tracker.Damage(first, 10));

        Assert.Equal(["1 - Goblin", "3 - Goblin"], tracker.Entries.Select(entry => entry.Name));
        Assert.Equal("3 - Goblin", tracker.Current!.Name);
    }

    [Fact]
    public void A_character_at_0_hp_stays_and_healing_stops_at_the_max()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice());
        InitiativeEntry aria = tracker.AddCharacter(Aria(), 12);

        Assert.False(tracker.Damage(aria, 50));
        Assert.Equal(0, aria.HitPoints);
        InitiativeTracker.Heal(aria, 100);

        Assert.Equal(38, aria.HitPoints);
        Assert.Single(tracker.Entries);
    }

    [Fact]
    public void An_initiative_typed_moves_the_combatant_after_those_it_ties_with()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(18, 10));
        tracker.AddMonsters(Goblins(2));
        InitiativeEntry second = tracker.Entries[1];

        tracker.SetInitiative(second, 20);
        Assert.Equal(["1 - Goblin", "2 - Goblin"], tracker.Entries.Select(entry => entry.Name));

        tracker.SetInitiative(second, 21);
        Assert.Equal("2 - Goblin", tracker.Entries[0].Name);

        tracker.SetInitiative(tracker.Entries[1], 22);
        tracker.SetInitiative(tracker.Entries[1], 22);
        Assert.Equal(["1 - Goblin", "2 - Goblin"], tracker.Entries.Select(entry => entry.Name));
    }

    [Fact]
    public void Rerolling_monsters_leaves_characters_and_numbers_the_ties_in_their_previous_order()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(18, 10, 5, 5));
        tracker.AddMonsters(Goblins(2));
        tracker.AddCharacter(Aria(), 7);

        tracker.RerollMonsters();

        Assert.Equal([("1 - Goblin", 7), ("2 - Goblin", 7), ("Aria", 7)], tracker.Entries.Select(entry => (entry.Name, entry.Initiative)));
        Assert.Equal([0, 1, 2], tracker.Entries.Select(entry => entry.TieBreaker));
    }

    [Fact]
    public void A_saved_fight_comes_back_in_order_with_its_turn()
    {
        InitiativeEntry[] saved =
        [
            new() { Name = "Low", Initiative = 3 },
            new() { Name = "High", Initiative = 19, IsCurrentTurn = true },
        ];

        var tracker = new InitiativeTracker(saved, new ScriptedDice());

        Assert.Equal(["High", "Low"], tracker.Entries.Select(entry => entry.Name));
        Assert.Equal("High", tracker.Current!.Name);
    }

    [Fact]
    public void Numbers_stay_within_16_bits_and_exhaustion_within_0_to_6()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(20));
        InitiativeEntry entry = tracker.AddMonsters(Goblins(1) with { HitPoints = 100_000, DexterityModifier = 40_000 })[0];

        Assert.Equal((32_767, 32_767), (entry.HitPoints, entry.Initiative));
        InitiativeTracker.SetExhaustion(entry, 9);
        Assert.Equal(6, entry.ExhaustionLevel);
        InitiativeTracker.SetExhaustion(entry, -1);
        Assert.Equal(0, entry.ExhaustionLevel);
    }

    [Fact]
    public void Conditions_are_read_and_immunities_found_as_1x_does()
    {
        var entry = new InitiativeEntry { ConditionImmunities = "poisoned, Frightened" };
        Conditions.Named("Prone")!.Set(entry, true);

        Assert.Equal(["Prone"], Conditions.Of(entry));
        Assert.True(Conditions.IsImmune(entry, "Poisoned"));
        Assert.True(Conditions.IsImmune(entry, "frightened"));
        Assert.False(Conditions.IsImmune(entry, "Prone"));
        Assert.Equal(14, Conditions.All.Count);
    }

    [Theory]
    [InlineData(1, "3 - Goblin")]
    [InlineData(2, "1 - Goblin")]
    public void Removing_the_combatant_whose_turn_it_is_passes_the_turn_on_round_the_end(int turnsTaken, string next)
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(18, 10, 2));
        tracker.AddMonsters(Goblins(3));
        tracker.MoveTurn(1);
        for (int turn = 0; turn < turnsTaken; turn++)
        {
            tracker.MoveTurn(1);
        }

        tracker.Remove(tracker.Current!);

        Assert.Equal(next, tracker.Current!.Name);
    }

    [Fact]
    public void Removing_the_only_combatant_leaves_no_turn()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(10));
        tracker.AddMonsters(Goblins(1));
        tracker.MoveTurn(1);

        tracker.Remove(tracker.Current!);

        Assert.Null(tracker.Current);
        Assert.Empty(tracker.Entries);
    }

    [Fact]
    public void A_new_creature_never_takes_a_number_in_use()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(18, 10, 2, 5));
        tracker.AddMonsters(Goblins(3));
        tracker.Remove(tracker.Entries.Single(entry => entry.Name == "2 - Goblin"));

        Assert.Equal("4 - Goblin", tracker.AddMonsters(Goblins(1))[0].Name);
    }

    [Fact]
    public void Undo_puts_back_a_copy_of_the_fight_as_it_was_and_forgets_changes_that_changed_nothing()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice(10));
        tracker.Remember();
        tracker.AddMonsters(Goblins(1));
        Assert.True(tracker.KeepIfChanged());
        InitiativeEntry goblin = tracker.Entries[0];
        tracker.Remember();
        tracker.Damage(goblin, 3);
        tracker.KeepIfChanged();
        goblin.HitPoints = 1;

        tracker.Remember();
        Assert.False(tracker.KeepIfChanged());
        tracker.Undo();

        Assert.Equal(7, tracker.Entries[0].HitPoints);
        Assert.NotSame(goblin, tracker.Entries[0]);
        tracker.Undo();
        Assert.Empty(tracker.Entries);
        Assert.False(tracker.CanUndo);
    }

    [Fact]
    public void Undo_keeps_the_last_30_changes()
    {
        var tracker = new InitiativeTracker([], new ScriptedDice());
        InitiativeEntry aria = tracker.AddCharacter(Aria(), 12);
        for (int change = 0; change < InitiativeTracker.UndoDepth + 5; change++)
        {
            tracker.Remember();
            tracker.SetInitiative(tracker.Entries[0], 13 + change);
            tracker.KeepIfChanged();
        }

        for (int undo = 0; undo < InitiativeTracker.UndoDepth; undo++)
        {
            tracker.Undo();
        }

        Assert.False(tracker.CanUndo);
        Assert.Equal(17, tracker.Entries[0].Initiative);
        Assert.Equal("Aria", aria.Name);
    }

    [Fact]
    public void A_character_edited_is_updated_in_the_fight_and_a_huge_heal_stops_at_the_max()
    {
        PlayerCharacter aria = Aria();
        var tracker = new InitiativeTracker([], new ScriptedDice());
        InitiativeEntry entry = tracker.AddCharacter(aria, 12);
        aria.Name = "Aria the Bold";
        aria.ArmorClass = 18;
        aria.MaxHp = 30;

        tracker.UpdateCharacter(aria);
        InitiativeTracker.Heal(entry, int.MaxValue);

        Assert.Equal(("Aria the Bold", 18, 30, 30, 12), (entry.Name, entry.ArmorClass, entry.MaxHitPoints, entry.HitPoints, entry.Initiative));
        Assert.True(tracker.Has(aria));
        Assert.Equal(0, tracker.HighestWave);
    }

    private static MonsterArrival Goblins(int quantity) =>
        new(GoblinId, "Goblin", 2, 7, 15, "", quantity, "", 1, InitiativeEntry.DefaultWaveColor);

    private static PlayerCharacter Aria() => new() { Name = "Aria", ArmorClass = 16, InitiativeBonus = 3, MaxHp = 38 };
}
