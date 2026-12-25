using DMTools.Core.Persistence;
using DMTools.Domain.Loot;
using DMTools.Persistence;
using DMTools.Presentation.Loot;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Tests.Loot;

/// <summary>The item editor on a copy of the shipped database: the imported items as the user will open them.</summary>
public sealed class ItemEditorOnTheRealDatabaseTests : IDisposable
{
    private readonly TemporaryFile _database = ShippedDatabase.CreateCopy();
    private readonly ServiceProvider _persistence;
    private readonly IItemRepository _items;

    public ItemEditorOnTheRealDatabaseTests()
    {
        _persistence = new ServiceCollection()
            .AddPersistence(new DatabaseLocation(_database.Path, ShippedDatabase.Path))
            .BuildServiceProvider();
        _items = _persistence.GetRequiredService<IItemRepository>();
    }

    [Fact]
    public void Every_shipped_item_opens_unchanged()
    {
        IReadOnlyList<Item> library = _items.GetAll();
        Assert.NotEmpty(library);

        foreach (Item item in library)
        {
            var editor = new ItemEditorViewModel(_items, new ScriptedDialogs(), new RecordedNotices());
            editor.Open(item, library);
            Assert.False(editor.IsDirty, item.Name + " opens as changed.");
            Assert.Empty(editor.Problems);
        }
    }

    [Fact]
    public void A_shipped_item_renamed_and_saved_changes_only_its_name()
    {
        IReadOnlyList<Item> library = _items.GetAll();
        Item before = library.First(item => item.Description.Length > 0 && item.ValueGp is not null);
        var editor = new ItemEditorViewModel(_items, new ScriptedDialogs(), new RecordedNotices());
        editor.Open(before, library);

        editor.ItemName = before.Name + " Revised";
        editor.SaveCommand.Execute(null);

        Item after = _items.GetAll().Single(item => item.Id == before.Id);
        Assert.Equal(before.Name + " Revised", after.Name);
        after.Name = before.Name;
        Assert.Equal(DMTools.Presentation.Editing.Copies.TextOf(before), DMTools.Presentation.Editing.Copies.TextOf(after));
    }

    public void Dispose()
    {
        _persistence.Dispose();
        _database.Dispose();
    }
}
