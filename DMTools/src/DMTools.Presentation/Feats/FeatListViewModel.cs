using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Persistence;
using DMTools.Domain.Feats;
using DMTools.Domain.Sources;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Sources;

namespace DMTools.Presentation.Feats;

/// <summary>
/// Feats: the imported feats and the table's own, filtered, shown, created, edited, copied as homebrew, deleted, and
/// exported to a PDF in the style of the Player's Handbook (the list as filtered).
/// </summary>
public sealed partial class FeatListViewModel : PageViewModel, INavigationGuard
{
    public const string AllSources = "All";
    public const string NoFeatYet = "No feat yet: + New Feat creates one.";

    /// <summary>From this length, the search also looks in the descriptions (shorter, it would find almost every feat).</summary>
    public const int DescriptionSearchMinimum = 3;

    private readonly IFeatRepository _feats;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private IReadOnlyList<Feat> _allFeats = [];
    private bool _isClearing;

    /// <summary>The feat to select when the page is shown again (the one the editor saved).</summary>
    private Guid? _featToSelect;

    public FeatListViewModel(IFeatRepository feats, INavigationService navigation, IDialogService dialogs, INoticeService notices, BookPdfExport export)
    {
        _feats = feats;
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
        SourceFilter.Changed += (_, _) => Filter();
        Feats = [];
        CountText = "";
        Sources = [AllSources];
        SelectedSource = AllSources;
        Prerequisite = PresenceFilter.Any;
        AbilityIncrease = PresenceFilter.Any;
        SearchText = "";
    }

    public override string Title => "Feats";

    /// <summary>The PDF export of the list, and its progress.</summary>
    public BookPdfExport Export { get; }

    public SourceFilter SourceFilter { get; } = new();

    /// <summary>Part of a name or prerequisite; from 3 letters, of a description too.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; }

    /// <summary>"All", then every source of the feats.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Sources { get; private set; }

    [ObservableProperty]
    public partial string SelectedSource { get; set; }

    [ObservableProperty]
    public partial PresenceFilter Prerequisite { get; set; }

    [ObservableProperty]
    public partial PresenceFilter AbilityIncrease { get; set; }

    /// <summary>The feats that pass the filters, by name.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<Feat> Feats { get; private set; }

    /// <summary>"37 feats", or what to do when there is none.</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(CopyAsHomebrewCommand), nameof(DeleteCommand))]
    [NotifyPropertyChangedFor(nameof(SelectedDescription))]
    public partial Feat? SelectedFeat { get; set; }

    /// <summary>The selected feat's description, or "No description.".</summary>
    public string SelectedDescription =>
        SelectedFeat is null ? "" : string.IsNullOrWhiteSpace(SelectedFeat.Description) ? "No description." : SelectedFeat.Description;

    public override void OnShown()
    {
        Guid? keep = _featToSelect ?? SelectedFeat?.Id;
        _featToSelect = null;
        _allFeats = _feats.GetAll();
        RefreshSources();
        // The feat just saved is shown, even when the filters would hide it.
        if (keep is { } id && _allFeats.FirstOrDefault(feat => feat.Id == id) is { } kept && !Passes(kept))
        {
            ClearFilters();
        }

        Filter(keep);
    }

    public Task<bool> CanLeaveAsync() => Export.CanLeaveAsync();

    partial void OnSearchTextChanged(string value) => Filter();

    partial void OnSelectedSourceChanged(string value) => Filter();

    partial void OnPrerequisiteChanged(PresenceFilter value) => Filter();

    partial void OnAbilityIncreaseChanged(PresenceFilter value) => Filter();

    [RelayCommand]
    private void ClearFilters()
    {
        _isClearing = true;
        try
        {
            SearchText = "";
            SelectedSource = AllSources;
            Prerequisite = PresenceFilter.Any;
            AbilityIncrease = PresenceFilter.Any;
            SourceFilter.ShowAll();
        }
        finally
        {
            _isClearing = false;
        }

        Filter();
    }

    [RelayCommand]
    private async Task NewFeatAsync() =>
        await _navigation.NavigateToAsync<FeatEditorViewModel>(editor => editor.StartNew(SourcesOfAllFeats(), SelectAfterSave));

    private bool HasSelection() => SelectedFeat is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task EditAsync()
    {
        Feat feat = SelectedFeat!;
        await _navigation.NavigateToAsync<FeatEditorViewModel>(editor => editor.Open(feat, SourcesOfAllFeats(), SelectAfterSave));
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task CopyAsHomebrewAsync()
    {
        Feat feat = SelectedFeat!;
        await _navigation.NavigateToAsync<FeatEditorViewModel>(editor => editor.StartHomebrewCopyOf(feat, SourcesOfAllFeats(), SelectAfterSave));
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteAsync()
    {
        Feat feat = SelectedFeat!;
        if (!await _dialogs.ConfirmAsync("Delete feat", $"Delete the feat \"{feat.Name}\"?", "Delete"))
        {
            return;
        }

        int position = Feats.ToList().FindIndex(found => found.Id == feat.Id);
        string source = SelectedSource;
        _feats.Delete(feat.Id);
        _notices.Show(feat.Name + " deleted.");
        _allFeats = _feats.GetAll();
        RefreshSources();
        // The feat that took its place, so the user keeps their place in the list (a new list starts at the top).
        List<Feat> left = [.. _allFeats.Where(Passes)];
        Filter(left.Count == 0 || SelectedSource != source ? null : left[Math.Min(position, left.Count - 1)].Id);
    }

    private bool CanExport() => !Export.IsRunning;

    /// <summary>The feats of the list, as filtered, in a PDF like the Player's Handbook's feats chapter.</summary>
    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportPdfAsync()
    {
        IReadOnlyList<Feat> feats = Feats;
        if (feats.Count == 0)
        {
            await _dialogs.ShowMessageAsync("Export to PDF", "There are no feats in the list to export. Change the filters first.");
            return;
        }

        string count = CountOf(feats.Count);
        bool homebrew = feats.All(feat => SourceKinds.IsHomebrew(feat.Source));
        await Export.ExportAsync(new BookExportRequest(
            homebrew ? "Homebrew Feats" : "Feats",
            count + ": the list as it is filtered now, in alphabetical order.",
            (exporter, choice, path, cancellation) => exporter.ExportFeatsAsync(feats, choice.Options, path, cancellation))
        {
            DoneNotice = _ => count + " exported.",
        });
    }

    private static string CountOf(int count) => count == 1 ? "1 feat" : count + " feats";

    private void SelectAfterSave(Guid featId) => _featToSelect = featId;

    private IReadOnlyList<string> SourcesOfAllFeats() =>
        [.. _allFeats.Select(feat => feat.Source).Where(source => source.Length > 0).Distinct().Order(StringComparer.OrdinalIgnoreCase)];

    private void RefreshSources()
    {
        string selected = SelectedSource;
        Sources = [AllSources, .. SourcesOfAllFeats()];
        SelectedSource = Sources.Contains(selected) ? selected : AllSources;
    }

    private bool Passes(Feat feat) =>
        (SelectedSource == AllSources || feat.Source == SelectedSource)
        && Prerequisite.Passes(feat.Prerequisite)
        && AbilityIncrease.Passes(feat.AbilityIncrease)
        && SourceFilter.Shows(feat.Source)
        && MatchesSearch(feat);

    private bool MatchesSearch(Feat feat)
    {
        string search = SearchText.Trim();
        return search.Length == 0
            || feat.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
            || feat.Prerequisite.Contains(search, StringComparison.OrdinalIgnoreCase)
            || (search.Length >= DescriptionSearchMinimum && feat.Description.Contains(search, StringComparison.OrdinalIgnoreCase));
    }

    private void Filter() => Filter(SelectedFeat?.Id);

    private void Filter(Guid? select)
    {
        if (_isClearing)
        {
            return;
        }

        Feats = [.. _allFeats.Where(Passes)];
        CountText = _allFeats.Count == 0 ? NoFeatYet : CountOf(Feats.Count);
        SelectedFeat = Feats.FirstOrDefault(feat => feat.Id == select) ?? (Feats.Count > 0 ? Feats[0] : null);
    }
}
