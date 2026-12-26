using DMTools.Domain;
using DMTools.Domain.Characters;
using DMTools.Persistence.Repositories;

namespace DMTools.Persistence.Tests.Repositories;

public sealed class PlayerCharacterRepositoryTests : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CreateEmpty();
    private readonly PlayerCharacterRepository _repository;

    public PlayerCharacterRepositoryTests() => _repository = new PlayerCharacterRepository(_database.Connection);

    [Fact]
    public void A_character_is_saved_found_changed_and_deleted()
    {
        var aria = new PlayerCharacter { Name = "Aria", Level = 5, ArmorClass = 16, MaxHp = WholeNumbers.Max, InitiativeBonus = WholeNumbers.Min, PassivePerception = 14 };

        _repository.Save(aria);
        PlayerCharacter found = Assert.IsType<PlayerCharacter>(_repository.Find(aria.Id));
        Assert.Equal(
            ("Aria", 5, 16, WholeNumbers.Max, WholeNumbers.Min, 14),
            (found.Name, found.Level, found.ArmorClass, found.MaxHp, found.InitiativeBonus, found.PassivePerception));

        found.Level = 6;
        _repository.Save(found);
        Assert.Equal(6, Assert.Single(_repository.GetAll()).Level);

        _repository.Delete(aria.Id);
        Assert.Null(_repository.Find(aria.Id));
        Assert.Empty(_repository.GetAll());
    }

    [Fact]
    public void Characters_come_by_name()
    {
        _repository.Save(new PlayerCharacter { Name = "Zed" });
        _repository.Save(new PlayerCharacter { Name = "aria" });
        _repository.Save(new PlayerCharacter { Name = "Bran" });

        Assert.Equal(["aria", "Bran", "Zed"], _repository.GetAll().Select(character => character.Name));
    }

    public void Dispose() => _database.Dispose();
}
