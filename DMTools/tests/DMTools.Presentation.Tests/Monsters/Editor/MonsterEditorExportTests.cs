using DMTools.Core.Monsters;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Monsters.Editor;
using DMTools.TestKit.Fakes;

namespace DMTools.Presentation.Tests.Monsters.Editor;

public sealed class MonsterEditorExportTests : IDisposable
{
    private readonly EditorHarness _harness = new();

    [Fact]
    public async Task A_saved_monster_is_exported_to_an_archive_DM_Tools_imports()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());

        await editor.ExportCommand.ExecuteAsync(null);

        var elsewhere = new InMemoryMonsterRepository();
        using var archive = new MemoryStream(_harness.Files.Written!);
        Monster imported = Assert.Single(new MonsterArchive(elsewhere, new InMemoryMonsterTypeRepository()).Import(archive));
        Assert.Equal("Goblin", imported.Name);
        Assert.Equal(["Goblin exported."], _harness.Notices.Shown);
    }

    [Fact]
    public async Task Cancelling_the_dialog_writes_nothing()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        _harness.Files.Cancel = true;

        await editor.ExportCommand.ExecuteAsync(null);

        Assert.Null(_harness.Files.Written);
        Assert.Empty(_harness.Notices.Shown);
    }

    [Fact]
    public async Task Only_what_is_saved_can_be_exported()
    {
        MonsterEditorViewModel editor = await _harness.OpenAsync(Goblins.Goblin());
        editor.HitPoints = 9;
        Assert.False(editor.ExportCommand.CanExecute(null));

        _harness.Dialogs.UnsavedChangesAnswers.Enqueue(Dialogs.UnsavedChangesAnswer.Discard);
        MonsterEditorViewModel created = await _harness.StartNewAsync();
        Assert.False(created.ExportCommand.CanExecute(null));
    }

    public void Dispose() => _harness.Dispose();
}
