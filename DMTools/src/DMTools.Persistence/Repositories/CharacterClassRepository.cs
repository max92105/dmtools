using DMTools.Core.Persistence;
using DMTools.Domain.Classes;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class CharacterClassRepository(DatabaseConnection connection) : ICharacterClassRepository
{
    public IReadOnlyList<CharacterClass> GetClasses() =>
        connection.Read(database => database.CharacterClasses().FindAll()
            .OrderBy(characterClass => characterClass.Name, TextOrder.Names)
            .ThenBy(characterClass => characterClass.Source, TextOrder.Names)
            .ToList());

    public IReadOnlyList<Subclass> GetSubclasses() =>
        connection.Read(database => database.Subclasses().FindAll().OrderBy(subclass => subclass.Name, TextOrder.Names).ToList());

    public void SaveClass(CharacterClass characterClass) =>
        connection.Write(database => database.CharacterClasses().Upsert(characterClass));

    public void DeleteClass(Guid classId) =>
        connection.Write(database =>
        {
            database.Subclasses().DeleteMany(subclass => subclass.ClassId == classId);
            database.CharacterClasses().Delete(classId);
        });

    public void SaveSubclass(Subclass subclass) => connection.Write(database => database.Subclasses().Upsert(subclass));

    public void DeleteSubclass(Guid subclassId) => connection.Write(database => database.Subclasses().Delete(subclassId));
}
