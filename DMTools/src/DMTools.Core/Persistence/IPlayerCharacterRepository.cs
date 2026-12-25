using DMTools.Domain.Characters;

namespace DMTools.Core.Persistence;

/// <summary>The player characters of the table.</summary>
public interface IPlayerCharacterRepository
{
    /// <summary>Every player character, by name.</summary>
    IReadOnlyList<PlayerCharacter> GetAll();

    /// <summary>The player character, or null when there is none with this id.</summary>
    PlayerCharacter? Find(Guid playerCharacterId);

    /// <summary>Creates or updates a player character.</summary>
    /// <exception cref="ArgumentException">A number does not fit 16 bits (<see cref="Monsters.DmTools1NumberLimits"/>).</exception>
    void Save(PlayerCharacter playerCharacter);

    void Delete(Guid playerCharacterId);
}
