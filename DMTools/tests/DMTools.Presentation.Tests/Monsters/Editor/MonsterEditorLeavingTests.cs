using DMTools.Domain.Monsters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Monsters.Editor;

namespace DMTools.Presentation.Tests.Monsters.Editor;

/// <summary>Leaving the editor (unsaved changes), copying and deleting.</summary>
public sealed class MonsterEditorLeavingTests : IDisposable
{
    private readonly EditorHarness _harness = new();

    [Fact]
    public async Task Leaving_without_changes_asks_nothing()
    {
        await _harness.OpenAsync(Goblins.Goblin());

        Assert.True(await _harness.Navigation.GoBackAsync());
        Assert.Empty(_harness.Dialogs.Asked);
    }

    [Fact]
    public async Task Staying_keeps_the_changes_on_screen()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        editor.HitPoints = 9;
        _harness.Dialogs.UnsavedChangesAnswers.Enqueue(UnsavedChangesAnswer.Stay);

        Assert.False(await _harness.Navigation.GoBackAsync());
        Assert.Same(editor, _harness.Navigation.CurrentPage);
        Assert.Equal(9, editor.HitPoints);
    }

    [Fact]
    public async Task Discarding_leaves_the_saved_monster_as_it_was()
    {
        MonsterStatBlock goblin = Goblins.Goblin();
        MonsterEditorViewModel editor = await _harness.OpenAsync(goblin);
        editor.HitPoints = 9;
        _harness.Dialogs.UnsavedChangesAnswers.Enqueue(UnsavedChangesAnswer.Discard);

        Assert.True(await _harness.Navigation.GoBackAsync());
        Assert.Equal(7, _harness.Saved(goblin.Monster.Id).Monster.HitPoints);
    }

    [Fact]
    public async Task Saving_on_the_way_out_saves()
    {
        MonsterStatBlock goblin = Goblins.Goblin();
        MonsterEditorViewModel editor = await _harness.OpenAsync(goblin);
        editor.HitPoints = 9;
        _harness.Dialogs.UnsavedChangesAnswers.Enqueue(UnsavedChangesAnswer.Save);

        Assert.True(await _harness.Navigation.CanCloseAsync());
        Assert.Equal(9, _harness.Saved(goblin.Monster.Id).Monster.HitPoints);
    }

    [Fact]
    public async Task Saving_on_the_way_out_with_a_problem_says_why_and_stays()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        editor.Name = "";
        _harness.Dialogs.UnsavedChangesAnswers.Enqueue(UnsavedChangesAnswer.Save);

        Assert.False(await _harness.Navigation.GoBackAsync());
        Assert.Contains(MonsterProblems.NoName, _harness.Dialogs.Asked[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_copy_is_an_unsaved_monster_of_its_own()
    {
        MonsterStatBlock goblin = Goblins.Goblin();
        MonsterEditorViewModel original = await _harness.OpenAsync(goblin);

        await original.CopyCommand.ExecuteAsync(null);

        MonsterEditorViewModel copy = _harness.Editor;
        Assert.NotSame(original, copy);
        Assert.Equal("Goblin (copy)", copy.Name);
        Assert.True(copy.IsNew && copy.IsDirty);
        copy.SaveCommand.Execute(null);

        Assert.Equal(["Goblin", "Goblin (copy)"], _harness.Monsters.GetAll().Select(monster => monster.Name));
        MonsterStatBlock saved = _harness.Saved(copy.Build().Monster.Id);
        Assert.NotEqual(goblin.Monster.Id, saved.Monster.Id);
        Assert.DoesNotContain(saved.Actions[0].Id, goblin.Actions.Select(action => action.Id));
    }

    [Fact]
    public async Task A_copy_of_an_edited_monster_has_the_edits_and_asks_nothing()
    {
        MonsterEditorViewModel original = await _harness.OpenAsync(Goblins.Goblin());
        original.HitPoints = 11;

        await original.CopyCommand.ExecuteAsync(null);

        Assert.Empty(_harness.Dialogs.Asked);
        Assert.Equal(11, _harness.Editor.HitPoints);
        Assert.True(original.IsDirty);
    }

    [Fact]
    public async Task Deleting_asks_first_then_goes_back_to_the_list()
    {
        MonsterStatBlock goblin = Goblins.Goblin();
        MonsterEditorViewModel editor = await _harness.OpenAsync(goblin);

        _harness.Dialogs.Confirmations.Enqueue(false);
        await editor.DeleteCommand.ExecuteAsync(null);
        Assert.NotNull(_harness.Monsters.FindStatBlock(goblin.Monster.Id));

        editor.HitPoints = 9; // unsaved changes do not matter once deleted
        _harness.Dialogs.Confirmations.Enqueue(true);
        await editor.DeleteCommand.ExecuteAsync(null);
        Assert.Null(_harness.Monsters.FindStatBlock(goblin.Monster.Id));
        Assert.IsType<MonsterListViewModel>(_harness.Navigation.CurrentPage);
    }

    [Fact]
    public async Task A_new_monster_cannot_be_deleted()
    {
        MonsterEditorViewModel editor = await _harness.StartNewAsync();

        Assert.False(editor.DeleteCommand.CanExecute(null));
    }

    public void Dispose() => _harness.Dispose();
}
