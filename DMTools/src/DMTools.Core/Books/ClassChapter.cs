using DMTools.Domain.Classes;

namespace DMTools.Core.Books;

/// <summary>A class and the subclasses to print with it, in print order.</summary>
public sealed record ClassChapter(CharacterClass Class, IReadOnlyList<Subclass> Subclasses);
