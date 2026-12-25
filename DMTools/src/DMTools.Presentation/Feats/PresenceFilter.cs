namespace DMTools.Presentation.Feats;

/// <summary>A filter on an optional field of a feat (its prerequisite, its ability score increase).</summary>
/// <param name="Label">What the list of choices shows.</param>
public sealed record PresenceFilter(string Label)
{
    public static readonly PresenceFilter Any = new("Any");
    public static readonly PresenceFilter None = new("None");
    public static readonly PresenceFilter HasOne = new("Has one");

    public static IReadOnlyList<PresenceFilter> All { get; } = [Any, None, HasOne];

    /// <summary>Whether a feat whose field holds <paramref name="value"/> passes.</summary>
    public bool Passes(string value) =>
        this == None ? string.IsNullOrWhiteSpace(value)
        : this != HasOne || !string.IsNullOrWhiteSpace(value);

    public override string ToString() => Label;
}
