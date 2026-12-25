using DMTools.Presentation.Dialogs;

namespace DMTools.Presentation.Books;

/// <summary>
/// What an editor says about an entry before it is saved: what stops the save (no name), what may not print the way the
/// author means (asked about before saving), and what is only pointed out.
/// </summary>
/// <param name="Blocking">Stops the save.</param>
/// <param name="Asked">Shown under the preview, and asked about before saving: "Save anyway?".</param>
/// <param name="Shown">Shown under the preview only.</param>
public sealed record PrintChecks(IReadOnlyList<string> Blocking, IReadOnlyList<string> Asked, IReadOnlyList<string> Shown)
{
    public static PrintChecks None { get; } = new([], [], []);

    /// <summary>What is listed under the preview: what is asked about, then what is only pointed out.</summary>
    public IReadOnlyList<string> Listed => [.. Asked, .. Shown];

    /// <summary>Nothing to say under the preview: "✓ Ready to print".</summary>
    public bool IsReadyToPrint => Listed.Count == 0;

    /// <summary>Whether to save: asks when something may not print the way the author means.</summary>
    /// <param name="dialogs">Asks the question.</param>
    /// <param name="entryKind">What is saved, as a word: "feat", "trait".</param>
    public async Task<bool> ConfirmSaveAsync(IDialogService dialogs, string entryKind)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        if (Asked.Count == 0)
        {
            return true;
        }

        string message = $"This {entryKind} may not print the way you mean:{Environment.NewLine}{Environment.NewLine}• "
            + string.Join(Environment.NewLine + "• ", Asked) + $"{Environment.NewLine}{Environment.NewLine}Save it anyway?";
        return await dialogs.ConfirmAsync("Save " + entryKind, message, "Save anyway");
    }
}
