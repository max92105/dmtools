using DMTools.Core.Persistence;
using DMTools.Domain.Monsters;
using DMTools.Persistence;
using DMTools.Presentation.Editing;
using DMTools.Presentation.Monsters.Editor;
using DMTools.TestKit;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Tests.Monsters.Editor;

/// <summary>The editor saving through the real repository, on a copy of the shipped database.</summary>
public sealed class MonsterEditorOnTheRealDatabaseTests : IDisposable
{
    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();
    private readonly ServiceProvider _persistence;
    private readonly IMonsterRepository _monsters;

    public MonsterEditorOnTheRealDatabaseTests()
    {
        _persistence = new ServiceCollection()
            .AddPersistence(new DatabaseLocation(_database.Path, ShippedDatabase.Path))
            .BuildServiceProvider();
        _monsters = _persistence.GetRequiredService<IMonsterRepository>();
    }

    [Fact]
    public async Task A_shipped_monster_edited_and_saved_changes_only_what_was_edited()
    {
        using var harness = new EditorHarness(_monsters);
        Monster goblin = _monsters.SearchByName("Goblin Boss").Single();
        MonsterStatBlock before = _monsters.FindStatBlock(goblin.Id)!;
        await harness.Navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.Open(goblin.Id));
        MonsterEditorViewModel editor = harness.Editor;
        Assert.False(editor.IsDirty);

        editor.HitPoints += 5;
        editor.SaveCommand.Execute(null);

        MonsterStatBlock after = _monsters.FindStatBlock(goblin.Id)!;
        Assert.Equal(before.Monster.HitPoints + 5, after.Monster.HitPoints);
        Assert.Equal(PartIds(before), PartIds(after));
        Assert.Equal(Copies.TextOf(after), Copies.TextOf(editor.Build()));
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public async Task A_new_monster_saved_through_the_editor_reads_back_whole()
    {
        using var harness = new EditorHarness(_monsters);
        MonsterEditorViewModel editor = await harness.StartNewAsync();
        editor.Name = "Cave Toad";
        editor.Traits.AddCommand.Execute(null);
        editor.Traits.Rows[0].Name = "Amphibious";

        editor.SaveCommand.Execute(null);

        MonsterStatBlock saved = _monsters.FindStatBlock(_monsters.SearchByName("Cave Toad").Single().Id)!;
        Assert.Equal(6, saved.AbilityScores.Count);
        Assert.Equal("Amphibious", Assert.Single(saved.Traits).Name);
        Assert.Equal(10, saved.Monster.ArmorClass);
    }

    public void Dispose()
    {
        _persistence.Dispose();
        _database.Dispose();
    }

    private static Guid[] PartIds(MonsterStatBlock statBlock) => [.. statBlock.AllParts().Select(part => part.Id).Order()];
}
