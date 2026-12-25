namespace DMTools.Domain.Sources;

/// <summary>Where a feat, class or subclass comes from: a book, the table's homebrew, a playtest, a tweet or a stream.</summary>
public enum SourceKind
{
    Official,
    Homebrew,
    UnearthedArcana,
    TweetsAndStreams,
}
