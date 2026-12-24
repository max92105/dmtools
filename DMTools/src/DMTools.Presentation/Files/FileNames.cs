namespace DMTools.Presentation.Files;

/// <summary>File names made from what the user typed.</summary>
public static class FileNames
{
    private const char Replacement = '_';

    // Also the separators of the other systems: a name made here may be saved anywhere.
    private static readonly HashSet<char> NotAllowed = [.. Path.GetInvalidFileNameChars(), '/', '\\', ':', '*', '?', '"', '<', '>', '|'];

    /// <summary>The text with every character a file name cannot hold replaced by "_".</summary>
    /// <param name="text">What the user typed ("Goblin: Boss").</param>
    /// <param name="fallback">The name when nothing is left.</param>
    public static string From(string text, string fallback)
    {
        ArgumentNullException.ThrowIfNull(text);
        string name = new string([.. text.Select(character => NotAllowed.Contains(character) ? Replacement : character)]).Trim();
        return name.Length == 0 ? fallback : name;
    }
}
