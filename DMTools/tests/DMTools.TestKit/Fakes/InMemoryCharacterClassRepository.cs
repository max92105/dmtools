using System.Text.Json;
using DMTools.Core.Persistence;
using DMTools.Domain.Classes;

namespace DMTools.TestKit.Fakes;

/// <summary>Classes and subclasses kept in memory, in the real repository's order, as copies (through JSON: they hold lists).</summary>
public sealed class InMemoryCharacterClassRepository : ICharacterClassRepository
{
    private readonly Dictionary<Guid, CharacterClass> _classes = [];
    private readonly Dictionary<Guid, Subclass> _subclasses = [];

    public IReadOnlyList<CharacterClass> GetClasses() =>
        [.. _classes.Values.OrderBy(found => found.Name, StringComparer.OrdinalIgnoreCase).ThenBy(found => found.Source, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public IReadOnlyList<Subclass> GetSubclasses() =>
        [.. _subclasses.Values.OrderBy(found => found.Name, StringComparer.OrdinalIgnoreCase).Select(Copy)];

    public void SaveClass(CharacterClass characterClass) => _classes[characterClass.Id] = Copy(characterClass);

    public void DeleteClass(Guid classId)
    {
        foreach (Subclass subclass in _subclasses.Values.Where(found => found.ClassId == classId).ToList())
        {
            _subclasses.Remove(subclass.Id);
        }

        _classes.Remove(classId);
    }

    public void SaveSubclass(Subclass subclass) => _subclasses[subclass.Id] = Copy(subclass);

    public void DeleteSubclass(Guid subclassId) => _subclasses.Remove(subclassId);

    private static T Copy<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;
}
