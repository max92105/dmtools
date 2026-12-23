using DMTools.Core.Persistence;
using DMTools.Domain.Races;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class RaceRepository(DatabaseConnection connection) : IRaceRepository
{
    public IReadOnlyList<Race> GetRaces() =>
        connection.Read(database => database.Races().FindAll()
            .OrderBy(race => race.SortOrder)
            .ThenBy(race => race.Name, TextOrder.Names)
            .ToList());

    public IReadOnlyList<RaceTrait> GetTraits() =>
        connection.Read(database => database.RaceTraits().FindAll()
            .OrderBy(trait => trait.SortOrder)
            .ThenBy(trait => trait.Name, TextOrder.Names)
            .ToList());

    public void SaveRace(Race race) => connection.Write(database => database.Races().Upsert(race));

    public void DeleteRace(Guid raceId) =>
        connection.Write(database =>
        {
            database.RaceTraits().DeleteMany(trait => trait.RaceId == raceId);
            database.Races().Delete(raceId);
        });

    public void SaveTrait(RaceTrait trait) => connection.Write(database => database.RaceTraits().Upsert(trait));

    public void DeleteTrait(Guid traitId) => connection.Write(database => database.RaceTraits().Delete(traitId));
}
