using DMTools.Core.Persistence;
using DMTools.Domain.Classes;
using DMTools.Persistence;
using DMTools.Presentation.Classes;
using DMTools.TestKit;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Tests.Classes;

/// <summary>The class editor on a copy of the shipped database: the imported classes as the user will open them.</summary>
public sealed class ClassEditorOnTheRealDatabaseTests : IDisposable
{
    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();
    private readonly ServiceProvider _persistence;
    private readonly ICharacterClassRepository _classes;

    public ClassEditorOnTheRealDatabaseTests()
    {
        _persistence = new ServiceCollection()
            .AddPersistence(new DatabaseLocation(_database.Path, ShippedDatabase.Path))
            .BuildServiceProvider();
        _classes = _persistence.GetRequiredService<ICharacterClassRepository>();
    }

    [Fact]
    public async Task Every_shipped_class_and_subclass_opens_unchanged_with_its_preview()
    {
        using var harness = new ClassesHarness(_classes);
        ClassesViewModel page = harness.Page;
        Assert.NotEmpty(page.ClassList);

        foreach (CharacterClass characterClass in page.ClassList.ToList())
        {
            page.SelectedClass = characterClass;
            await OpenUnchangedAsync(harness, characterClass.Name);
            foreach (Subclass subclass in page.Subclasses.ToList())
            {
                page.SelectedSubclass = subclass;
                await OpenUnchangedAsync(harness, subclass.Name);
            }
        }
    }

    [Fact]
    public async Task A_shipped_class_renamed_and_saved_keeps_its_table_and_features_as_they_were()
    {
        using var harness = new ClassesHarness(_classes);
        CharacterClass before = harness.Page.ClassList.First(found => found.Columns.Count > 0 && found.Features.Count > 0);
        harness.Page.SelectedClass = before;
        await harness.Page.EditCommand.ExecuteAsync(null);

        harness.Editor.EntryName = before.Name + " Revised";
        await harness.Editor.SaveCommand.ExecuteAsync(null);

        CharacterClass after = _classes.GetClasses().Single(found => found.Id == before.Id);
        Assert.Equal(DMTools.Presentation.Editing.Copies.TextOf(before.Columns), DMTools.Presentation.Editing.Copies.TextOf(after.Columns));
        Assert.Equal(DMTools.Presentation.Editing.Copies.TextOf(before.Features), DMTools.Presentation.Editing.Copies.TextOf(after.Features));
        Assert.Equal((before.Description, before.Skills), (after.Description, after.Skills));
    }

    public void Dispose()
    {
        _persistence.Dispose();
        _database.Dispose();
    }

    private static async Task OpenUnchangedAsync(ClassesHarness harness, string name)
    {
        await harness.Page.EditCommand.ExecuteAsync(null);
        Assert.False(harness.Editor.IsDirty, name + " opens as changed.");
        Assert.Contains("preview-sheet", harness.Editor.Preview.Html, StringComparison.Ordinal);
        Assert.True(await harness.Navigation.GoBackAsync());
    }
}
