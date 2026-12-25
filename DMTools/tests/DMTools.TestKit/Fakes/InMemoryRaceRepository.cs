using DMTools.Core.Persistence;
using DMTools.Domain.Races;

namespace DMTools.TestKit.Fakes;

/// <summary>Races and traits kept in memory, in the real repository's order (sort order, then name), as copies.</summary>
public sealed class InMemoryRaceRepository : IRaceRepository
{
    private readonly Dictionary<Guid, Race> _races = [];
    private readonly Dictionary<Guid, RaceTrait> _traits = [];

    public IReadOnlyList<Race> GetRaces() =>
        [.. _races.Values.OrderBy(race => race.SortOrder).ThenBy(race => race.Name, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public IReadOnlyList<RaceTrait> GetTraits() =>
        [.. _traits.Values.OrderBy(trait => trait.SortOrder).ThenBy(trait => trait.Name, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public void SaveRace(Race race) => _races[race.Id] = Copy(race);

    public void DeleteRace(Guid raceId)
    {
        foreach (RaceTrait trait in _traits.Values.Where(trait => trait.RaceId == raceId).ToList())
        {
            _traits.Remove(trait.Id);
        }

        _races.Remove(raceId);
    }

    public void SaveTrait(RaceTrait trait) => _traits[trait.Id] = Copy(trait);

    public void DeleteTrait(Guid traitId) => _traits.Remove(traitId);

    /// <summary>The trait as stored; null when there is none with this id.</summary>
    public RaceTrait? FindTrait(Guid traitId) => _traits.TryGetValue(traitId, out RaceTrait? trait) ? Copy(trait) : null;

    private static Race Copy(Race race) => new() { Id = race.Id, Name = race.Name, Description = race.Description, SortOrder = race.SortOrder };

    private static RaceTrait Copy(RaceTrait trait) => new()
    {
        Id = trait.Id,
        RaceId = trait.RaceId,
        Name = trait.Name,
        Cost = trait.Cost,
        Description = trait.Description,
        SortOrder = trait.SortOrder,
    };
}
