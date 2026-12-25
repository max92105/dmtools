using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Domain.Characters;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class PlayerCharacterRepository(DatabaseConnection connection) : IPlayerCharacterRepository
{
    public IReadOnlyList<PlayerCharacter> GetAll() =>
        connection.Read(database => database.PlayerCharacters().FindAll().OrderBy(character => character.Name, TextOrder.Names).ToList());

    public PlayerCharacter? Find(Guid playerCharacterId) =>
        connection.Read(database => database.PlayerCharacters().FindById(playerCharacterId));

    public void Save(PlayerCharacter playerCharacter)
    {
        // The WPF app shares the database until it is replaced, and keeps these numbers in 16 bits.
        DmTools1NumberLimits.EnsureFits(playerCharacter);
        connection.Write(database => database.PlayerCharacters().Upsert(playerCharacter));
    }

    public void Delete(Guid playerCharacterId) =>
        connection.Write(database => database.PlayerCharacters().Delete(playerCharacterId));
}
