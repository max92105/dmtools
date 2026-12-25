using DMTools.Domain.Characters;
using DMTools.Persistence.Repositories;

namespace DMTools.Persistence.Tests.Repositories;

public sealed class PlayerCharacterRepositoryTests : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CreateEmpty();
    private readonly PlayerCharacterRepository _repository;

    public PlayerCharacterRepositoryTests() => _repository = new PlayerCharacterRepository(_database.Connection);

    [Fact]
    public void A_number_too_large_for_the_WPF_app_is_refused_and_nothing_is_saved()
    {
        var aria = new PlayerCharacter { Name = "Aria", MaxHp = 40_000 };

        ArgumentException refused = Assert.Throws<ArgumentException>(() => _repository.Save(aria));

        Assert.Contains("Aria: max HP (40000)", refused.Message, StringComparison.Ordinal);
        Assert.Empty(_repository.GetAll());
    }

    public void Dispose() => _database.Dispose();
}
