using DMTools.Domain.Races;

namespace DMTools.Core.Persistence;

/// <summary>The races and traits of the Race Points system.</summary>
public interface IRaceRepository
{
    /// <summary>Every race, in list order then by name.</summary>
    IReadOnlyList<Race> GetRaces();

    /// <summary>Every trait (common and race-specific), in list order then by name.</summary>
    IReadOnlyList<RaceTrait> GetTraits();

    /// <summary>Creates or updates a race.</summary>
    void SaveRace(Race race);

    /// <summary>Deletes the race and all its traits.</summary>
    void DeleteRace(Guid raceId);

    /// <summary>Creates or updates a trait.</summary>
    void SaveTrait(RaceTrait trait);

    void DeleteTrait(Guid traitId);
}
