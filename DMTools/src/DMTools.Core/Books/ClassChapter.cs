using DMTools.Domain.Classes;
using DMTools.Domain.Sources;

namespace DMTools.Core.Books;

/// <summary>A class and the subclasses to print with it, in print order.</summary>
public sealed record ClassChapter(CharacterClass Class, IReadOnlyList<Subclass> Subclasses)
{
    private const string PlayersHandbook = "PHB";

    /// <summary>
    /// The class with the subclasses given that are its own, in the order the book prints them: the Player's Handbook's,
    /// the other books', then homebrew, Unearthed Arcana, tweets and streams; by name within each.
    /// </summary>
    public static ClassChapter InPrintOrder(CharacterClass characterClass, IEnumerable<Subclass> subclasses)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        return new ClassChapter(characterClass,
        [
            .. subclasses
                .Where(subclass => subclass.ClassId == characterClass.Id)
                .OrderBy(subclass => subclass.Source == PlayersHandbook ? -1 : (int)SourceKinds.Of(subclass.Source))
                .ThenBy(subclass => subclass.Name, StringComparer.OrdinalIgnoreCase),
        ]);
    }
}
