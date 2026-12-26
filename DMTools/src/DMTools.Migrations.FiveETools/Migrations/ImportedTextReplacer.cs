using System.Diagnostics.CodeAnalysis;
using DMTools.Domain.Classes;

namespace DMTools.Migrations.FiveETools.Migrations;

/// <summary>
/// Replaces a text only while it is still exactly as the import wrote it: a text edited in DM Tools is kept.
/// Counts what it did, for the log.
/// </summary>
internal sealed class ImportedTextReplacer
{
    /// <summary>The texts of a class or subclass the import wrote: its description and its features.</summary>
    public sealed record ClassTexts(string Description, IReadOnlyList<ClassFeature> Features);

    public int Updated { get; private set; }

    /// <summary>Texts that already were the replacement.</summary>
    public int Same { get; private set; }

    /// <summary>Texts edited in DM Tools, kept as they are.</summary>
    public int Kept { get; private set; }

    /// <summary>The description and features of a class or subclass with their texts replaced; null when none is.</summary>
    public ClassTexts? Replace(ClassTexts stored, ClassTexts imported, ClassTexts replacement)
    {
        bool descriptionReplaced = TryReplace(stored.Description, imported.Description, replacement.Description, out string? description);
        bool featuresReplaced = TryReplaceFeatures(stored.Features, imported.Features, replacement.Features, out List<ClassFeature>? features);
        return descriptionReplaced || featuresReplaced ? new ClassTexts(description ?? stored.Description, features ?? stored.Features) : null;
    }

    /// <summary>True, with the replacement, when the stored text is still the imported one (null and empty are the same).</summary>
    public bool TryReplace(string? stored, string? imported, string? replacement, [NotNullWhen(true)] out string? replaced)
    {
        replaced = null;
        string storedText = stored ?? "";
        string replacementText = replacement ?? "";
        if (storedText == replacementText)
        {
            Same++;
            return false;
        }

        if (storedText != (imported ?? ""))
        {
            Kept++;
            return false;
        }

        replaced = replacementText;
        Updated++;
        return true;
    }

    /// <summary>
    /// The features are matched one by one, as the import added them (same level and name, in the same order);
    /// true, with the features, when the text of at least one is replaced.
    /// </summary>
    public bool TryReplaceFeatures(
        IReadOnlyList<ClassFeature> stored,
        IReadOnlyList<ClassFeature> imported,
        IReadOnlyList<ClassFeature> replacement,
        [NotNullWhen(true)] out List<ClassFeature>? replaced)
    {
        List<ClassFeature> updated = [.. stored];
        bool changed = false;
        int count = Math.Min(stored.Count, Math.Min(imported.Count, replacement.Count));
        for (int index = 0; index < count; index++)
        {
            if (stored[index].Level != imported[index].Level || stored[index].Name != imported[index].Name)
            {
                Kept++;
            }
            else if (TryReplace(stored[index].Description, imported[index].Description, replacement[index].Description, out string? description))
            {
                updated[index] = stored[index] with { Description = description };
                changed = true;
            }
        }

        replaced = changed ? updated : null;
        return changed;
    }
}
