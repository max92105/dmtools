using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Encounters;
using DMTools.Core.Persistence;
using DMTools.Domain.Encounters;
using DMTools.Presentation.Combat;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Encounters;

/// <summary>
/// The Encounter Builder, as DM Tools 1.x has it: the monsters (filtered by name, type and challenge rating) added with a
/// quantity to the encounter being built; its name, Save (or Save as new) and Clear; the saved encounters, loaded and
/// deleted; Run opens the Initiative Manager with it. The encounter being built is kept while DM Tools is open (<see cref="EncounterSession"/>): leaving never asks;
/// dropping unsaved changes (Load, Clear) does.
/// </summary>
public sealed partial class EncounterBuilderViewModel : PageViewModel, IDisposable
{
    public const string NoName = "Please enter an encounter name.";
    public const string NoMonster = "Add at least one monster to the encounter.";
    public const int MaxAddQuantity = 99;

    private readonly IMonsterRepository _monsters;
    private readonly IEncounterRepository _encounters;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private readonly EncounterSession _session;
    private readonly INavigationService _navigation;
    private HashSet<Guid> _monsterIds = [];
    private bool _isLoadingDraft = true;

    public EncounterBuilderViewModel(
        IMonsterRepository monsters,
        IEncounterRepository encounters,
        IDialogService dialogs,
        INoticeService notices,
        INavigationService navigation,
        EncounterSession session,
        TimeProvider time)
    {
        _monsters = monsters;
        _encounters = encounters;
        _dialogs = dialogs;
        _notices = notices;
        _navigation = navigation;
        _session = session;
        Picker = new MonsterPicker(time);
        Picker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MonsterPicker.Selected))
            {
                AddCommand.NotifyCanExecuteChanged();
            }
        };
        Saved.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SavedEncounterList.Selected))
            {
                LoadCommand.NotifyCanExecuteChanged();
                DeleteCommand.NotifyCanExecuteChanged();
            }
        };
        Problems = [];
        EncounterName = SameNameWarning = "";
        AddQuantity = 1;
        _isLoadingDraft = false;
    }

    public override string Title => "Encounter Builder";

    /// <summary>The monsters to add, filtered.</summary>
    public MonsterPicker Picker { get; }

    /// <summary>How many of the monster chosen Add puts in (back to 1 after).</summary>
    [ObservableProperty]
    public partial int AddQuantity { get; set; }

    [ObservableProperty]
    public partial string EncounterName { get; set; }

    public ObservableCollection<EncounterLineRow> Lines { get; } = [];

    /// <summary>What stops a save (1.x's two messages); empty for an empty encounter, which there is nothing to save of.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Problems { get; private set; }

    /// <summary>"Another encounter is named Ambush."; empty when none is.</summary>
    [ObservableProperty]
    public partial string SameNameWarning { get; private set; }

    [ObservableProperty]
    public partial bool IsChanged { get; private set; }

    /// <summary>Saved, so it can be saved again as a new one.</summary>
    [ObservableProperty]
    public partial bool IsSaved { get; private set; }

    public SavedEncounterList Saved { get; } = new();

    private EncounterDraft Draft => _session.Draft;

    /// <summary>Reads the monsters and saved encounters again; the encounter being built shows its monsters' current names.</summary>
    public override void OnShown()
    {
        Picker.Load(_monsters.GetAll());
        _monsterIds = [.. Picker.All.Select(monster => monster.Id)];
        Saved.Load(_encounters.GetAll());
        ShowDraftWithCurrentNames();
    }

    public void Dispose() => Picker.Dispose();

    partial void OnEncounterNameChanged(string value)
    {
        if (!_isLoadingDraft)
        {
            Draft.Name = value;
            RefreshState();
        }
    }

    private bool CanAdd() => Picker.Selected is not null;

    /// <summary>Adds the monster chosen with the quantity typed (also a double click or Enter on it).</summary>
    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add()
    {
        MonsterChoice monster = Picker.Selected!;
        if (Draft.Add(monster.Id, monster.Name, Math.Clamp(AddQuantity, 1, MaxAddQuantity)))
        {
            _notices.Show($"A line holds at most {EncounterDraft.MaxQuantity} of a monster.");
        }

        AddQuantity = 1;
        ShowDraft();
    }

    private bool CanRun() => Draft.Lines.Count > 0;

    /// <summary>Opens the Initiative Manager with the encounter's monsters added to the fight, saved or not, as 1.x.</summary>
    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task RunAsync()
    {
        List<EncounterLine> lines = [.. Draft.Lines];
        await _navigation.NavigateToAsync<InitiativeManagerViewModel>(fight => fight.AddEncounter(lines));
    }

    [RelayCommand]
    private void RemoveLine(EncounterLineRow line)
    {
        Draft.Remove(line.MonsterId);
        ShowDraft();
    }

    private bool CanSave() => Problems.Count == 0 && !Draft.IsEmpty && (IsChanged || Draft.EncounterId is null);

    /// <summary>Saves, replacing the encounter loaded (a new one after Clear).</summary>
    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => SaveDraft(asNew: false);

    private bool CanSaveAsNew() => Problems.Count == 0 && !Draft.IsEmpty && Draft.EncounterId is not null;

    /// <summary>Saves as another encounter; the one loaded stays as it was.</summary>
    [RelayCommand(CanExecute = nameof(CanSaveAsNew))]
    private void SaveAsNew() => SaveDraft(asNew: true);

    /// <summary>Starts a new encounter (asks first when the current one has changes not saved).</summary>
    [RelayCommand]
    private async Task ClearAsync()
    {
        if (await CanDropChangesAsync())
        {
            ReplaceDraft(EncounterDraft.New());
        }
    }

    private bool CanUseSaved() => Saved.Selected is not null;

    /// <summary>Loads the saved encounter chosen (asks first when the current one has changes not saved).</summary>
    [RelayCommand(CanExecute = nameof(CanUseSaved))]
    private async Task LoadAsync()
    {
        Encounter encounter = Saved.Selected!;
        if (await CanDropChangesAsync())
        {
            _session.Draft = EncounterDraft.From(encounter, _encounters.GetEntries(encounter.Id));
            ShowDraftWithCurrentNames();
        }
    }

    /// <summary>Deletes the saved encounter chosen after asking; when it is the one loaded, the current one is cleared, as 1.x.</summary>
    [RelayCommand(CanExecute = nameof(CanUseSaved))]
    private async Task DeleteAsync()
    {
        Encounter encounter = Saved.Selected!;
        if (!await _dialogs.ConfirmAsync("Delete encounter", $"Delete encounter \u2018{encounter.Name}\u2019?", "Delete"))
        {
            return;
        }

        _encounters.Delete(encounter.Id);
        if (Draft.EncounterId == encounter.Id)
        {
            ReplaceDraft(EncounterDraft.New());
        }

        _notices.Show(encounter.Name + " deleted.");
        Saved.Load(_encounters.GetAll());
        RefreshState();
    }

    private async Task<bool> CanDropChangesAsync() =>
        !Draft.IsChanged || Draft.IsEmpty
        || await _dialogs.ConfirmAsync("Unsaved changes", $"Drop the changes to {NameOrThisEncounter()}?", "Drop changes");

    private string NameOrThisEncounter() => Draft.Name.Trim() is { Length: > 0 } name ? name : "this encounter";

    private void SaveDraft(bool asNew)
    {
        (Encounter encounter, IReadOnlyList<EncounterEntry> entries) = Draft.ToSave(asNew);
        _encounters.Save(encounter, entries);
        Draft.MarkSaved(encounter);
        _notices.Show(encounter.Name + " saved.");
        Saved.Load(_encounters.GetAll());
        Saved.Selected = Saved.Shown.FirstOrDefault(shown => shown.Id == encounter.Id);
        ShowDraft();
    }

    private void ReplaceDraft(EncounterDraft draft)
    {
        _session.Draft = draft;
        ShowDraft();
    }

    /// <summary>Shows the encounter being built with each monster's current name (one renamed since).</summary>
    private void ShowDraftWithCurrentNames()
    {
        Dictionary<Guid, string> names = Picker.All.ToDictionary(monster => monster.Id, monster => monster.Name);
        Draft.RefreshNames(id => names.GetValueOrDefault(id));
        ShowDraft();
    }

    /// <summary>Shows the encounter being built: its name and lines.</summary>
    private void ShowDraft()
    {
        _isLoadingDraft = true;
        try
        {
            EncounterName = Draft.Name;
        }
        finally
        {
            _isLoadingDraft = false;
        }

        Lines.Clear();
        foreach (EncounterLine line in Draft.Lines)
        {
            Lines.Add(new EncounterLineRow(line, !_monsterIds.Contains(line.MonsterId), OnQuantityTyped));
        }

        RefreshState();
    }

    private void OnQuantityTyped(Guid monsterId, int quantity)
    {
        Draft.SetQuantity(monsterId, quantity);
        RefreshState();
    }

    private void RefreshState()
    {
        IsChanged = Draft.IsChanged;
        IsSaved = Draft.EncounterId is not null;
        Problems = Draft.IsEmpty ? [] : [.. ProblemsOf(Draft)];
        string name = Draft.Name.Trim();
        SameNameWarning = name.Length > 0 && Saved.All.Any(other => other.Id != Draft.EncounterId && string.Equals(other.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase))
            ? $"Another encounter is named {name}."
            : "";
        SaveCommand.NotifyCanExecuteChanged();
        SaveAsNewCommand.NotifyCanExecuteChanged();
        RunCommand.NotifyCanExecuteChanged();
    }

    private static IEnumerable<string> ProblemsOf(EncounterDraft draft)
    {
        if (draft.Name.Trim().Length == 0)
        {
            yield return NoName;
        }

        if (draft.Lines.Count == 0)
        {
            yield return NoMonster;
        }
    }
}
