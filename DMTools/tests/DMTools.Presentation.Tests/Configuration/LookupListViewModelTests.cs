using DMTools.Domain;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Configuration;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;

namespace DMTools.Presentation.Tests.Configuration;

public sealed class LookupListViewModelTests
{
    private readonly InMemoryMonsterTypeRepository _types = new();
    private readonly InMemoryMonsterRepository _monsters = new();
    private readonly ScriptedDialogs _dialogs = new();
    private readonly RecordedNotices _notices = new();

    public LookupListViewModelTests()
    {
        _types.SaveType(new LookupEntry { Name = "Beast" });
        _types.SaveType(new LookupEntry { Name = "Dragon" });
        _monsters.Save(new MonsterStatBlock(new Monster { Name = "Wolf", Type = "beast" }));
        _monsters.Save(new MonsterStatBlock(new Monster { Name = "Bear", Type = "Beast" }));
    }

    private LookupListViewModel Types => field ??= new ConfigurationViewModel(
        new FixedSystemFacts(), _types, _monsters, _dialogs, _notices, new RecordedOutside(), new RecordedOutside()).Types;

    [Fact]
    public void A_new_name_is_added_and_selected()
    {
        Types.Name = " Fiend ";
        Types.AddCommand.Execute(null);

        Assert.Equal(["Beast", "Dragon", "Fiend"], Types.Entries.Select(entry => entry.Name));
        Assert.Equal("Fiend", Types.SelectedEntry!.Name);
    }

    [Fact]
    public void Renaming_to_the_same_name_saves_nothing()
    {
        Types.SelectedEntry = Types.Entries.Single(entry => entry.Name == "Dragon");

        Types.RenameCommand.Execute(null);

        Assert.Empty(_notices.Shown);
    }

    [Fact]
    public void Typing_clears_the_last_problem()
    {
        Types.Name = "dragon";
        Types.AddCommand.Execute(null);

        Types.Name = "Drake";

        Assert.Equal("", Types.Problem);
    }

    [Theory]
    [InlineData("dragon")]
    [InlineData("  ")]
    public void A_name_already_there_or_empty_is_refused(string name)
    {
        Types.Name = name;
        Types.AddCommand.Execute(null);

        Assert.Equal(2, Types.Entries.Count);
        Assert.NotEqual("", Types.Problem);
    }

    [Fact]
    public void The_selected_entry_is_renamed_even_in_other_letters_only()
    {
        Types.SelectedEntry = Types.Entries.Single(entry => entry.Name == "Dragon");
        Assert.Equal("Dragon", Types.Name);

        Types.Name = "DRAGON";
        Types.RenameCommand.Execute(null);

        Assert.Equal(["Beast", "DRAGON"], Types.Entries.Select(entry => entry.Name));
        Assert.Equal("DRAGON", Types.SelectedEntry!.Name);
    }

    [Fact]
    public void Renaming_into_another_entrys_name_is_refused()
    {
        Types.SelectedEntry = Types.Entries.Single(entry => entry.Name == "Dragon");
        Types.Name = "beast";

        Types.RenameCommand.Execute(null);

        Assert.Equal(["Beast", "Dragon"], Types.Entries.Select(entry => entry.Name));
        Assert.NotEqual("", Types.Problem);
    }

    [Fact]
    public async Task Deleting_asks_first_and_says_how_many_monsters_use_the_name()
    {
        Types.SelectedEntry = Types.Entries.Single(entry => entry.Name == "Beast");
        _dialogs.Confirmations.Enqueue(true);

        await Types.DeleteCommand.ExecuteAsync(null);

        Assert.Contains("2 monsters use it", _dialogs.Asked[^1], StringComparison.Ordinal);
        Assert.Equal(["Dragon"], Types.Entries.Select(entry => entry.Name));
        Assert.Equal("beast", _monsters.FindStatBlock(_monsters.SearchByName("Wolf")[0].Id)!.Monster.Type);
    }

    [Fact]
    public void Rename_and_delete_need_a_selection()
    {
        Assert.False(Types.RenameCommand.CanExecute(null));
        Assert.False(Types.DeleteCommand.CanExecute(null));
    }
}
