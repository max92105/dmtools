using DMTools.Core.Encounters;
using DMTools.Domain.Encounters;

namespace DMTools.Core.Tests.Encounters;

public sealed class EncounterDraftTests
{
    private static readonly Guid Goblin = Guid.NewGuid();
    private static readonly Guid Bugbear = Guid.NewGuid();

    [Fact]
    public void A_monster_added_again_adds_to_its_line()
    {
        EncounterDraft draft = EncounterDraft.New();

        draft.Add(Goblin, "Goblin", 3);
        draft.Add(Bugbear, "Bugbear", 1);
        draft.Add(Goblin, "Goblin", 2);

        Assert.Equal([new EncounterLine(Goblin, "Goblin", 5), new EncounterLine(Bugbear, "Bugbear", 1)], draft.Lines);
    }

    [Fact]
    public void A_line_stops_at_999_and_says_so()
    {
        EncounterDraft draft = EncounterDraft.New();
        Assert.False(draft.Add(Goblin, "Goblin", 600));

        Assert.True(draft.Add(Goblin, "Goblin", 600));

        Assert.Equal(EncounterDraft.MaxQuantity, draft.Lines[0].Quantity);
    }

    [Fact]
    public void A_quantity_typed_stays_between_1_and_999()
    {
        EncounterDraft draft = EncounterDraft.New();
        draft.Add(Goblin, "Goblin", 1);

        draft.SetQuantity(Goblin, 0);
        Assert.Equal(1, draft.Lines[0].Quantity);

        draft.SetQuantity(Goblin, 5000);
        Assert.Equal(999, draft.Lines[0].Quantity);
    }

    [Fact]
    public void A_new_draft_changes_once_something_is_added_and_no_longer_once_saved()
    {
        EncounterDraft draft = EncounterDraft.New();
        Assert.False(draft.IsChanged);
        Assert.True(draft.IsEmpty);

        draft.Name = "Ambush";
        draft.Add(Goblin, "Goblin", 3);
        Assert.True(draft.IsChanged);

        (Encounter encounter, IReadOnlyList<EncounterEntry> entries) = SaveNow(draft, asNew: false);

        Assert.False(draft.IsChanged);
        Assert.Equal(encounter.Id, draft.EncounterId);
        Assert.Equal((Goblin, "Goblin", 3, 0), (entries[0].MonsterId, entries[0].MonsterName, entries[0].Quantity, entries[0].SortOrder));
        Assert.All(entries, entry => Assert.Equal(encounter.Id, entry.EncounterId));
    }

    [Fact]
    public void Saving_again_replaces_the_same_encounter_and_as_new_makes_another()
    {
        EncounterDraft draft = EncounterDraft.New();
        draft.Name = "Ambush";
        draft.Add(Goblin, "Goblin", 3);
        Guid first = SaveNow(draft, asNew: false).Encounter.Id;

        Assert.Equal(first, SaveNow(draft, asNew: false).Encounter.Id);
        Guid second = SaveNow(draft, asNew: true).Encounter.Id;

        Assert.NotEqual(first, second);
        Assert.Equal(second, draft.EncounterId);
    }

    [Fact]
    public void A_saved_encounter_keeps_the_order_given_its_names_and_a_quantity_up_to_999()
    {
        var encounter = new Encounter { Name = "Ambush" };
        EncounterDraft draft = EncounterDraft.From(encounter,
        [
            new EncounterEntry { MonsterId = Goblin, MonsterName = "Goblin", Quantity = 1500 },
            new EncounterEntry { MonsterId = Bugbear, MonsterName = null! },
        ]);

        Assert.Equal([new EncounterLine(Goblin, "Goblin", 999), new EncounterLine(Bugbear, "", 1)], draft.Lines);
        Assert.False(draft.IsChanged);
        Assert.Equal(encounter.Id, draft.EncounterId);
    }

    [Fact]
    public void A_draft_counts_as_saved_only_once_marked()
    {
        EncounterDraft draft = EncounterDraft.New();
        draft.Name = "Ambush";
        draft.Add(Goblin, "Goblin", 1);

        draft.ToSave(asNew: false);

        Assert.True(draft.IsChanged);
        Assert.Null(draft.EncounterId);
    }

    [Fact]
    public void A_name_refreshed_is_not_a_change()
    {
        EncounterDraft draft = EncounterDraft.From(new Encounter { Name = "Ambush" }, [new EncounterEntry { MonsterId = Goblin, MonsterName = "Goblin", Quantity = 2 }]);

        draft.RefreshNames(id => id == Goblin ? "Goblin Raider" : null);

        Assert.Equal("Goblin Raider", draft.Lines[0].MonsterName);
        Assert.False(draft.IsChanged);
    }

    [Fact]
    public void Removing_a_line_is_a_change()
    {
        EncounterDraft draft = EncounterDraft.From(new Encounter { Name = "Ambush" }, [new EncounterEntry { MonsterId = Goblin, MonsterName = "Goblin" }]);

        draft.Remove(Goblin);

        Assert.Empty(draft.Lines);
        Assert.True(draft.IsChanged);
    }

    private static (Encounter Encounter, IReadOnlyList<EncounterEntry> Entries) SaveNow(EncounterDraft draft, bool asNew)
    {
        (Encounter encounter, IReadOnlyList<EncounterEntry> entries) = draft.ToSave(asNew);
        draft.MarkSaved(encounter);
        return (encounter, entries);
    }
}
