using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.TestKit;

namespace DMTools.Presentation.Tests.Monsters.Editor;

public sealed class MonsterEditorSavingTests : IDisposable
{
    private readonly EditorHarness _harness = new();

    [Fact]
    public async Task A_monster_opens_with_its_fields_and_nothing_to_save()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        Assert.Equal("Goblin", editor.Name);
        Assert.Equal("Goblin", editor.Title);
        Assert.Equal("1/4", editor.ChallengeRating!.Text);
        Assert.Equal("leather armor, shield", Assert.Single(editor.ArmorClasses.Rows).Label);
        Assert.False(editor.IsDirty);
        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_edit_can_be_saved_then_there_is_nothing_left_to_save()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.Name = "Goblin Archer";
        Assert.True(editor.IsDirty);
        Assert.Equal("Goblin Archer", editor.Title);

        editor.SaveCommand.Execute(null);

        Assert.Equal("Goblin Archer", _harness.Saved(editor.Build().Monster.Id).Monster.Name);
        Assert.False(editor.IsDirty);
        Assert.Equal(["Goblin Archer saved."], _harness.Notices.Shown);
    }

    [Fact]
    public async Task Undoing_an_edit_leaves_nothing_to_save()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.HitPoints = 12;
        editor.HitPoints = 7;

        Assert.False(editor.IsDirty);
    }

    [Fact]
    public async Task Rows_are_added_moved_and_removed_and_saved_in_their_order()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.Speeds.AddCommand.Execute(null);
        SpeedRow climb = editor.Speeds.Rows[^1];
        climb.SpeedType = SpeedTypes.Climb;
        editor.Speeds.MoveUpCommand.Execute(climb);
        editor.SaveCommand.Execute(null);

        MonsterStatBlock saved = _harness.Saved(editor.Build().Monster.Id);
        Assert.Equal([SpeedTypes.Climb, SpeedTypes.Walk], saved.Speeds.OrderBy(speed => speed.SortOrder).Select(speed => speed.SpeedType));
    }

    [Fact]
    public async Task A_new_monster_has_nothing_to_save_until_it_is_given_a_name()
    {
        MonsterEditorViewModel editor = await _harness.StartNewAsync();
        Assert.Equal("New Monster", editor.Title);
        Assert.False(editor.SaveCommand.CanExecute(null));

        editor.Name = "Cave Toad";
        editor.SaveCommand.Execute(null);

        Assert.Equal(["Cave Toad"], _harness.Monsters.GetAll().Select(monster => monster.Name));
        Assert.False(editor.IsNew);
    }

    [Fact]
    public async Task A_monster_without_a_name_or_an_armor_class_cannot_be_saved()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.Name = " ";
        editor.ArmorClasses.RemoveCommand.Execute(editor.ArmorClasses.Rows[0]);

        Assert.Equal([MonsterProblems.NoName, MonsterProblems.NoArmorClass], editor.Problems);
        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_number_the_Windows_app_cannot_read_is_a_problem()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.HitPoints = 40_000;

        Assert.Single(editor.Problems);
        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task The_preview_shows_the_edits_once_editing_pauses()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        editor.Name = "Goblin Shaman";
        Assert.DoesNotContain("Goblin Shaman", editor.PreviewHtml, StringComparison.Ordinal);

        _harness.Time.Advance(MonsterEditorViewModel.PreviewPause);
        Assert.Contains("<h1>Goblin Shaman</h1>", editor.PreviewHtml, StringComparison.Ordinal);
        Assert.Contains("@font-face{font-family:'Georgia'", editor.PreviewHtml, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Challenge_ratings_are_picked_as_the_books_write_them_in_any_language()
    {
        using var french = CultureScope.French();
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        Assert.Equal(["0", "1/8", "1/4", "1/2", "1"], editor.ChallengeRatingChoices.Take(5).Select(choice => choice.Text));

        editor.ChallengeRating = editor.ChallengeRatingChoices.Single(choice => choice.Text == "1/2");
        editor.SaveCommand.Execute(null);
        Assert.Equal(0.5m, _harness.Saved(editor.Build().Monster.Id).Monster.ChallengeRating);
    }

    public void Dispose() => _harness.Dispose();
}
