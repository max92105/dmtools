namespace DMTools.Domain.Classes;

/// <summary>A class or subclass feature gained at a level.</summary>
public sealed record ClassFeature
{
    public int Level { get; init; }

    public string Name { get; init; } = "";

    public string Description { get; init; } = "";

    /// <summary>True for the class feature that is the subclass choice, or a level where the subclass grants features.</summary>
    public bool GainsSubclassFeature { get; init; }
}
