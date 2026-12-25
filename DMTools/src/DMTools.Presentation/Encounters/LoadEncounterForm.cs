using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Encounters;
using DMTools.Presentation.Dialogs;

namespace DMTools.Presentation.Encounters;

/// <summary>The Load Encounter dialog, as 1.x's window: the saved encounters, searched; Load (or a double click) adds the one chosen.</summary>
public sealed class LoadEncounterForm : ObservableObject, IDialogForm
{
    public LoadEncounterForm(IReadOnlyList<Encounter> encounters)
    {
        Encounters.Load(encounters);
        Encounters.PropertyChanged += OnEncountersChanged;
    }

    public string Title => "Load Encounter";

    public string AcceptText => "Load";

    public bool CanAccept => Encounters.Selected is not null;

    public SavedEncounterList Encounters { get; } = new();

    /// <summary>The encounter chosen; null when none is.</summary>
    public Encounter? Chosen => Encounters.Selected;

    private void OnEncountersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SavedEncounterList.Selected))
        {
            OnPropertyChanged(nameof(CanAccept));
        }
    }
}
