using DMTools.Domain.Classes;

namespace DMTools.Core.Persistence;

/// <summary>The character classes and subclasses: imported and homebrew.</summary>
public interface ICharacterClassRepository
{
    /// <summary>Every class, by name then source.</summary>
    IReadOnlyList<CharacterClass> GetClasses();

    /// <summary>Every subclass, by name.</summary>
    IReadOnlyList<Subclass> GetSubclasses();

    /// <summary>Creates or updates a class.</summary>
    void SaveClass(CharacterClass characterClass);

    /// <summary>Deletes the class and all its subclasses.</summary>
    void DeleteClass(Guid classId);

    /// <summary>Creates or updates a subclass.</summary>
    void SaveSubclass(Subclass subclass);

    void DeleteSubclass(Guid subclassId);
}
