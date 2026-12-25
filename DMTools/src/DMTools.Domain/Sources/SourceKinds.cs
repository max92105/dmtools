namespace DMTools.Domain.Sources;

/// <summary>The kind of a source, as DM Tools 1.x tells them apart.</summary>
public static class SourceKinds
{
    /// <summary>The source of what the user creates.</summary>
    public const string Homebrew = "Homebrew";

    /// <summary>Every kind, in the order the source boxes show them.</summary>
    public static IReadOnlyList<SourceKind> All { get; } = Enum.GetValues<SourceKind>();

    /// <summary>"Homebrew"; "UA..." is Unearthed Arcana; "Twitter" and "Stream" are tweets and streams; any other is a book.</summary>
    public static SourceKind Of(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        string trimmed = source.Trim();
        if (trimmed.Equals(Homebrew, StringComparison.OrdinalIgnoreCase))
        {
            return SourceKind.Homebrew;
        }

        if (trimmed.StartsWith("UA", StringComparison.OrdinalIgnoreCase))
        {
            return SourceKind.UnearthedArcana;
        }

        return trimmed.Equals("Twitter", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Stream", StringComparison.OrdinalIgnoreCase)
            ? SourceKind.TweetsAndStreams
            : SourceKind.Official;
    }

    public static bool IsHomebrew(string source) => Of(source) == SourceKind.Homebrew;

    /// <summary>The kind in a sentence: "official", "homebrew", "Unearthed Arcana", "tweets &amp; streams".</summary>
    public static string Label(SourceKind kind) => kind switch
    {
        SourceKind.Homebrew => "homebrew",
        SourceKind.UnearthedArcana => "Unearthed Arcana",
        SourceKind.TweetsAndStreams => "tweets & streams",
        _ => "official",
    };
}
