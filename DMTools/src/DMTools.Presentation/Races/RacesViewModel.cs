using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Books;
using DMTools.Core.Persistence;
using DMTools.Domain.Races;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Races;

/// <summary>
/// Races (the Race Points system): the common traits and the traits of each race, with their cost; races and traits
/// created, edited and deleted; the traits searched across every race, put in order, and exported to a PDF.
/// </summary>
public sealed partial class RacesViewModel : PageViewModel, INavigationGuard
{
    public const string NoTraitYet = "No traits yet: + New Race and + New Trait create them.";
    public const string NoTraitForRace = "No traits for this race yet: + New Trait adds one.";
    public const string NoTraitMatches = "No trait matches the search.";

    /// <summary>The introduction the export proposes.</summary>
    public const string DefaultIntro =
        "Instead of choosing a race with fixed traits, you build your character's ancestry with Race Points (RP). "
        + "Spend them on the common traits, open to every character, and on the traits of your race's tag (Elf, Dwarf...), "
        + "which only that race can take. A trait with a negative cost is a drawback that gives points back. "
        + "Ask your DM how many Race Points you have.";

    private const string CommonName = "Common";

    private readonly IRaceRepository _races;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private IReadOnlyList<Race> _allRaces = [];
    private IReadOnlyList<RaceTrait> _allTraits = [];

    /// <summary>What to select when the page is shown again (what an editor saved).</summary>
    private (Guid RaceId, Guid? TraitId)? _toSelect;

    public RacesViewModel(IRaceRepository races, INavigationService navigation, IDialogService dialogs, INoticeService notices, BookPdfExport export)
    {
        _races = races;
        _navigation = navigation;
        _dialogs = dialogs;
        _notices = notices;
        Export = export;
        Export.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(BookPdfExport.IsRunning))
            {
                ExportPdfCommand.NotifyCanExecuteChanged();
            }
        };
        RaceEntries = [];
        Traits = [];
        Heading = RaceDescription = EmptyMessage = "";
        Order = TraitOrder.BookOrder;
        SearchText = "";
    }

    public override string Title => "Races";

    /// <summary>The PDF export, and its progress.</summary>
    public BookPdfExport Export { get; }

    /// <summary>"Common Traits", then every race, each with its number of traits.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<RaceListEntry> RaceEntries { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditRaceCommand), nameof(DeleteRaceCommand))]
    public partial RaceListEntry? SelectedRace { get; set; }

    /// <summary>Part of a trait's name or effect: the matching traits of every race.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial TraitOrder Order { get; set; }

    /// <summary>The selected race's traits; while searching, the matching traits of every race.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<TraitRow> Traits { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditTraitCommand), nameof(DeleteTraitCommand))]
    public partial TraitRow? SelectedTrait { get; set; }

    /// <summary>"Elf Traits", "Common Traits — available to all", or "3 traits matching "dark"".</summary>
    [ObservableProperty]
    public partial string Heading { get; private set; }

    /// <summary>The selected race's description; empty while searching.</summary>
    [ObservableProperty]
    public partial string RaceDescription { get; private set; }

    /// <summary>What the traits list says when it is empty; empty when it is not.</summary>
    [ObservableProperty]
    public partial string EmptyMessage { get; private set; }

    private bool IsSearching => SearchText.Trim().Length > 0;

    public override void OnShown()
    {
        (Guid RaceId, Guid? TraitId) select = _toSelect ?? (SelectedRace?.Id ?? Guid.Empty, SelectedTrait?.Trait.Id);
        _toSelect = null;
        Reload();
        if (select.TraitId is { } traitId && IsSearching && !Matches(_allTraits.FirstOrDefault(trait => trait.Id == traitId)))
        {
            SearchText = "";
        }

        Select(select.RaceId, select.TraitId);
    }

    public Task<bool> CanLeaveAsync() => Export.CanLeaveAsync();

    partial void OnSelectedRaceChanged(RaceListEntry? value) => RefreshTraits();

    partial void OnSearchTextChanged(string value) => RefreshTraits();

    partial void OnOrderChanged(TraitOrder value) => RefreshTraits();

    [RelayCommand]
    private async Task NewRaceAsync() =>
        await _navigation.NavigateToAsync<RaceEditorViewModel>(editor => editor.StartNew(raceId => SelectAfterSave(raceId, null)));

    private bool IsRaceSelected() => SelectedRace is { IsCommon: false };

    [RelayCommand(CanExecute = nameof(IsRaceSelected))]
    private async Task EditRaceAsync()
    {
        Race race = SelectedRace!.Race!;
        await _navigation.NavigateToAsync<RaceEditorViewModel>(editor => editor.Open(race, raceId => SelectAfterSave(raceId, null)));
    }

    [RelayCommand(CanExecute = nameof(IsRaceSelected))]
    private async Task DeleteRaceAsync()
    {
        RaceListEntry entry = SelectedRace!;
        string traits = entry.TraitCount switch
        {
            0 => "",
            1 => " and its trait",
            _ => $" and its {entry.TraitCount} traits",
        };
        if (!await _dialogs.ConfirmAsync("Delete race", $"Delete the race \"{entry.Name}\"{traits}?", "Delete"))
        {
            return;
        }

        _races.DeleteRace(entry.Id);
        _notices.Show(entry.Name + " deleted.");
        Reload();
        Select(Guid.Empty);
    }

    [RelayCommand]
    private async Task NewTraitAsync()
    {
        Guid raceId = SelectedRace?.Id ?? Guid.Empty;
        await _navigation.NavigateToAsync<RaceTraitEditorViewModel>(editor => editor.StartNew(raceId, (savedRace, savedTrait) => SelectAfterSave(savedRace, savedTrait)));
    }

    // The row's buttons give their row; the keys and the double click act on the selected trait.
    private bool HasTrait(TraitRow? row) => (row ?? SelectedTrait) is not null;

    [RelayCommand(CanExecute = nameof(HasTrait))]
    private async Task EditTraitAsync(TraitRow? row)
    {
        RaceTrait trait = (row ?? SelectedTrait)!.Trait;
        await _navigation.NavigateToAsync<RaceTraitEditorViewModel>(editor => editor.Open(trait, (savedRace, savedTrait) => SelectAfterSave(savedRace, savedTrait)));
    }

    [RelayCommand(CanExecute = nameof(HasTrait))]
    private async Task DeleteTraitAsync(TraitRow? row)
    {
        TraitRow deleted = (row ?? SelectedTrait)!;
        if (!await _dialogs.ConfirmAsync("Delete trait", $"Delete the trait \"{deleted.Name}\" ({deleted.RaceName})?", "Delete"))
        {
            return;
        }

        _races.DeleteTrait(deleted.Trait.Id);
        _notices.Show(deleted.Name + " deleted.");
        Guid raceId = SelectedRace?.Id ?? Guid.Empty;
        Reload();
        Select(raceId);
    }

    private bool CanExport() => !Export.IsRunning;

    /// <summary>The common traits, then each race in the list's order, each in a table, in a PDF like the Player's Handbook.</summary>
    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportPdfAsync()
    {
        if (_allTraits.Count == 0)
        {
            await _dialogs.ShowMessageAsync("Export to PDF", "There are no traits to export yet.");
            return;
        }

        RaceListEntry selected = SelectedRace ?? RaceEntries[0];
        string races = _allRaces.Count == 1 ? "1 race" : _allRaces.Count + " races";
        await Export.ExportAsync(new BookExportRequest(
            "Race Points",
            $"{CountOf(_allTraits.Count)}: the common traits, then {races}, each in a table.",
            (exporter, choice, path, cancellation) => exporter.ExportRacesAsync(Sections(choice.IsScoped ? selected.Id : null), choice.Options, path, cancellation))
        {
            Intro = DefaultIntro,
            // Only a race that has traits to print can be the only one printed.
            ScopeLabel = selected.TraitCount == 0 ? null : selected.IsCommon ? "Only the common traits" : $"Only the {selected.Name} traits",
            FileName = choice => choice.IsScoped && !selected.IsCommon ? selected.Name + " Traits" : choice.Options.Title,
            DoneNotice = choice => CountOf(Sections(choice.IsScoped ? selected.Id : null).Sum(section => section.Traits.Count)) + " exported.",
        });
    }

    private static string CountOf(int count) => count == 1 ? "1 trait" : count + " traits";

    /// <summary>The sections of the book: the common traits (when there are some), then every race, each with its traits in order.</summary>
    /// <param name="onlyRace">The one race to print (<see cref="Guid.Empty"/> for the common traits); null for every one.</param>
    private List<RaceBookSection> Sections(Guid? onlyRace)
    {
        List<RaceBookSection> sections = [];
        foreach (Race? race in _allRaces.Prepend(null))
        {
            Guid id = race?.Id ?? Guid.Empty;
            List<RaceTrait> traits = [.. _allTraits.Where(trait => trait.RaceId == id).OrderBy(trait => trait.SortOrder)];
            if ((onlyRace is null || onlyRace == id) && (race is not null || traits.Count > 0))
            {
                sections.Add(new RaceBookSection(race, traits));
            }
        }

        return sections;
    }

    private void SelectAfterSave(Guid raceId, Guid? traitId) => _toSelect = (raceId, traitId);

    /// <summary>Selects a race (the common traits when it is gone) and one of its traits, and shows its traits as read now.</summary>
    private void Select(Guid raceId, Guid? traitId = null)
    {
        SelectedRace = RaceEntries.FirstOrDefault(entry => entry.Id == raceId) ?? RaceEntries[0];
        // An entry equal to the one selected (the common traits, same count) changes nothing: the traits are read again here.
        RefreshTraits();
        SelectedTrait = Traits.FirstOrDefault(row => row.Trait.Id == traitId);
    }

    private void Reload()
    {
        _allRaces = _races.GetRaces();
        _allTraits = _races.GetTraits();
        RaceEntries =
        [
            new RaceListEntry(null, _allTraits.Count(trait => trait.IsCommon())),
            .. _allRaces.Select(race => new RaceListEntry(race, _allTraits.Count(trait => trait.RaceId == race.Id))),
        ];
    }

    private bool Matches(RaceTrait? trait) =>
        trait is not null && (!IsSearching
            || trait.Name.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase)
            || trait.Description.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));

    private void RefreshTraits()
    {
        // While the constructor gives the first values, the others are not set yet.
        if (SearchText is null || Order is null || RaceEntries is null)
        {
            return;
        }

        Guid raceId = SelectedRace?.Id ?? Guid.Empty;
        IEnumerable<RaceTrait> traits = IsSearching ? _allTraits.Where(Matches) : _allTraits.Where(trait => trait.RaceId == raceId);
        Traits = [.. InOrder(traits).Select(trait => new TraitRow(trait, RaceNameOf(trait.RaceId), ShowsRace: IsSearching))];
        Heading = IsSearching ? $"{CountOf(Traits.Count)} matching \"{SearchText.Trim()}\""
            : SelectedRace is { IsCommon: false } race ? race.Name + " Traits"
            : RaceBookSection.CommonTitle + " — available to all";
        RaceDescription = IsSearching ? "" : SelectedRace?.Race?.Description ?? "";
        EmptyMessage = Traits.Count > 0 ? ""
            : IsSearching ? NoTraitMatches
            : _allTraits.Count == 0 && _allRaces.Count == 0 ? NoTraitYet
            : NoTraitForRace;
    }

    private IEnumerable<RaceTrait> InOrder(IEnumerable<RaceTrait> traits)
    {
        if (Order == TraitOrder.Name)
        {
            return traits.OrderBy(trait => trait.Name, StringComparer.CurrentCultureIgnoreCase);
        }

        if (Order == TraitOrder.Cost)
        {
            return traits.OrderBy(trait => trait.Cost).ThenBy(trait => trait.Name, StringComparer.CurrentCultureIgnoreCase);
        }

        // Book order: the races in the list's order (the common traits first), each in its own order.
        return traits.OrderBy(trait => RacePosition(trait.RaceId)).ThenBy(trait => trait.SortOrder);
    }

    private int RacePosition(Guid raceId)
    {
        for (int index = 0; index < _allRaces.Count; index++)
        {
            if (_allRaces[index].Id == raceId)
            {
                return index;
            }
        }

        return -1;
    }

    private string RaceNameOf(Guid raceId) =>
        raceId == Guid.Empty ? CommonName : _allRaces.FirstOrDefault(race => race.Id == raceId)?.Name ?? "?";
}
