using DMTools.Domain.Encounters;
using DMTools.Persistence.Repositories;

namespace DMTools.Persistence.Tests.Repositories;

public sealed class EncounterRepositoryTests : IDisposable
{
    private readonly TemporaryDatabase _database = TemporaryDatabase.CreateEmpty();
    private readonly EncounterRepository _repository;

    public EncounterRepositoryTests() => _repository = new EncounterRepository(_database.Connection);

    [Fact]
    public void Entries_come_in_their_order_and_old_ones_by_name()
    {
        var ordered = new Encounter { Name = "Ambush" };
        var old = new Encounter { Name = "Old" };
        _repository.Save(ordered, [Entry(ordered, "Goblin", 1), Entry(ordered, "Wolf", 0), Entry(ordered, "Bugbear", 2)]);
        _repository.Save(old, [Entry(old, "Wolf", 0), Entry(old, "Bugbear", 0)]);

        Assert.Equal(["Wolf", "Goblin", "Bugbear"], _repository.GetEntries(ordered.Id).Select(entry => entry.MonsterName));
        Assert.Equal(["Bugbear", "Wolf"], _repository.GetEntries(old.Id).Select(entry => entry.MonsterName));
    }

    public void Dispose() => _database.Dispose();

    private static EncounterEntry Entry(Encounter encounter, string monster, int order) =>
        new() { EncounterId = encounter.Id, MonsterId = Guid.NewGuid(), MonsterName = monster, Quantity = 2, SortOrder = order };
}
