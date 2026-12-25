using DMTools.Core.Encounters;

namespace DMTools.Presentation.Encounters;

/// <summary>
/// The encounter being built, kept while DM Tools is open (as the rolled loot): leaving the Encounter Builder and
/// coming back finds it as it was, saved or not.
/// </summary>
public sealed class EncounterSession
{
    public EncounterDraft Draft { get; set; } = EncounterDraft.New();
}
