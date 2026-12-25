using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Encounters;

namespace DMTools.Presentation.Encounters;

/// <summary>The saved encounters, by name, searched by part of the name; the Encounter Builder's and Load Encounter's.</summary>
public sealed partial class SavedEncounterList : ObservableObject
{
    private IReadOnlyList<Encounter> _all = [];

    public SavedEncounterList()
    {
        Search = "";
        Shown = [];
    }

    [ObservableProperty]
    public partial string Search { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<Encounter> Shown { get; private set; }

    [ObservableProperty]
    public partial Encounter? Selected { get; set; }

    /// <summary>Every encounter, by name; the one chosen stays chosen when it is still there and shown.</summary>
    public IReadOnlyList<Encounter> All => _all;

    public void Load(IReadOnlyList<Encounter> encounters)
    {
        ArgumentNullException.ThrowIfNull(encounters);
        _all = encounters;
        Filter();
    }

    partial void OnSearchChanged(string value) => Filter();

    private void Filter()
    {
        Guid? selectedId = Selected?.Id;
        string search = Search.Trim();
        Shown = [.. _all.Where(encounter => (encounter.Name ?? "").Contains(search, StringComparison.OrdinalIgnoreCase))];
        Selected = Shown.FirstOrDefault(encounter => encounter.Id == selectedId);
    }
}
