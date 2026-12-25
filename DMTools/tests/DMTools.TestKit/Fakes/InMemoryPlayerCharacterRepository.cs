using System.Text.Json;
using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Domain.Characters;

namespace DMTools.TestKit.Fakes;

/// <summary>Player characters kept in memory, by name as the real repository gives them, as copies.</summary>
public sealed class InMemoryPlayerCharacterRepository : IPlayerCharacterRepository
{
    private readonly Dictionary<Guid, PlayerCharacter> _characters = [];

    public IReadOnlyList<PlayerCharacter> GetAll() =>
        [.. _characters.Values.OrderBy(character => character.Name, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public PlayerCharacter? Find(Guid playerCharacterId) =>
        _characters.TryGetValue(playerCharacterId, out PlayerCharacter? character) ? Copy(character) : null;

    public void Save(PlayerCharacter playerCharacter)
    {
        DmTools1NumberLimits.EnsureFits(playerCharacter);
        _characters[playerCharacter.Id] = Copy(playerCharacter);
    }

    public void Delete(Guid playerCharacterId) => _characters.Remove(playerCharacterId);

    private static PlayerCharacter Copy(PlayerCharacter character) =>
        JsonSerializer.Deserialize<PlayerCharacter>(JsonSerializer.Serialize(character))!;
}
