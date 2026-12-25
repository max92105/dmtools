using DMTools.Domain.Combat;
using DMTools.Persistence.Repositories;

namespace DMTools.Persistence.Tests.Repositories;

public sealed class InitiativeRepositoryTests : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CreateEmpty();
    private readonly InitiativeRepository _repository;

    public InitiativeRepositoryTests() => _repository = new InitiativeRepository(_database.Connection);

    [Fact]
    public void The_fight_reads_highest_initiative_first_then_by_tie_breaker()
    {
        _repository.Save(
        [
            new InitiativeEntry { Name = "B", Initiative = 12, TieBreaker = 1 },
            new InitiativeEntry { Name = "C", Initiative = 8 },
            new InitiativeEntry { Name = "A", Initiative = 12, TieBreaker = 0 },
        ]);

        Assert.Equal(["A", "B", "C"], _repository.Load().Select(entry => entry.Name));
    }

    [Fact]
    public void A_number_the_WPF_app_keeps_in_16_bits_that_does_not_fit_is_refused_and_the_fight_kept()
    {
        _repository.Save([new InitiativeEntry { Name = "Old" }]);

        ArgumentException refused = Assert.Throws<ArgumentException>(() => _repository.Save([new InitiativeEntry { Name = "Tarrasque", HitPoints = 40_000 }]));

        Assert.Contains("Tarrasque: hit points (40000)", refused.Message, StringComparison.Ordinal);
        Assert.Equal("Old", Assert.Single(_repository.Load()).Name);
    }

    [Fact]
    public void Saving_replaces_the_previous_fight()
    {
        _repository.Save([new InitiativeEntry { Name = "Old" }]);

        _repository.Save([new InitiativeEntry { Name = "New" }]);

        Assert.Equal("New", Assert.Single(_repository.Load()).Name);
    }

    [Fact]
    public void Clearing_forgets_the_fight()
    {
        _repository.Save([new InitiativeEntry { Name = "Goblin" }]);

        _repository.Clear();

        Assert.Empty(_repository.Load());
    }

    public void Dispose() => _database.Dispose();
}
