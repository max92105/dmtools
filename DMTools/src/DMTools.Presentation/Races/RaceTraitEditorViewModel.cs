using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Books;
using DMTools.Core.Persistence;
using DMTools.Domain.Races;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Editing;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Races;

/// <summary>
/// The trait editor: the trait's name, cost, race and effect, with its guide; a live preview of its row in its race's
/// table as the PDF prints it; what may not print as meant (asked about before saving); the tidying of what was changed
/// (the effect's lines joined: a table cell holds one paragraph); and the leave guard.
/// </summary>
public sealed partial class RaceTraitEditorViewModel : PageViewModel, INavigationGuard, IDisposable
{
    public const string NoName = "Give the trait a name.";
    public const string CostNotANumber = "The cost must be a whole number of Race Points, e.g. 3, or -2 for a drawback.";

    /// <summary>The cost of a new trait (as in DM Tools 1.x).</summary>
    public const int NewTraitCost = 2;

    /// <summary>How to write a trait so it prints properly.</summary>
    public static readonly IReadOnlyList<string> Guide =
    [
        "One or two sentences, speaking to the player: \u201CYou have advantage on saving throws against being frightened.\u201D",
        "Limits last: \u201CYou can take this trait only once.\u201D or \u201C...multiple times.\u201D",
        "Spells: between asterisks, in lowercase: *misty step* prints in italics, as in the book (Italic button).",
        "Drawbacks: a negative cost (-2) gives Race Points back.",
        "Wording: \u201C30 feet\u201D, \u201Conce per short rest\u201D, \u201CDexterity (Stealth) check\u201D, \u201CDC 8 + your proficiency bonus + your Charisma modifier\u201D.",
    ];

    private const string PlaceholderName = "Trait Name";
    private const string EntryKind = "trait";

    private readonly IRaceRepository _races;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private RaceTrait _loaded = new();
    private IReadOnlyList<Race> _allRaces = [];
    private Action<Guid, Guid>? _onSaved;
    private bool _loading = true;

    public RaceTraitEditorViewModel(IRaceRepository races, IDialogService dialogs, INoticeService notices, TimeProvider time)
    {
        _races = races;
        _dialogs = dialogs;
        _notices = notices;
        Preview = new LivePreview(time, DrawPreview);
        Effect.TextChanged += (_, _) => OnFieldChanged();
        TraitName = CostText = "";
        RaceChoices = [RaceChoice.Common];
        SelectedRace = RaceChoice.Common;
        Checks = PrintChecks.None;
        _loading = false;
    }

    public override string Title => IsNew ? "New Trait" : TraitName.Trim() is { Length: > 0 } name ? name : "Trait";

    public LivePreview Preview { get; }

    [ObservableProperty]
    public partial string TraitName { get; set; }

    /// <summary>Race Points: "3", "+3", "-2" or "−2" (a drawback).</summary>
    [ObservableProperty]
    public partial string CostText { get; set; }

    /// <summary>"Common (all races)", then every race.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<RaceChoice> RaceChoices { get; private set; }

    [ObservableProperty]
    public partial RaceChoice SelectedRace { get; set; }

    /// <summary>Printed in one cell of the race's table.</summary>
    public FormattedText Effect { get; } = new();

    [ObservableProperty]
    public partial PrintChecks Checks { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    [ObservableProperty]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial bool IsGuideVisible { get; set; }

    /// <summary>Opens a trait.</summary>
    /// <param name="trait">The trait to edit (the editor changes a copy).</param>
    /// <param name="onSaved">Told the trait's race and id after each save (the page selects them).</param>
    public void Open(RaceTrait trait, Action<Guid, Guid>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(trait);
        Load(Copies.Of(trait), isNew: false, onSaved);
    }

    /// <summary>Starts a new trait of a race (<see cref="Guid.Empty"/>: a common trait), saved last in its race.</summary>
    public void StartNew(Guid raceId, Action<Guid, Guid>? onSaved = null) =>
        Load(new RaceTrait { RaceId = raceId, Cost = NewTraitCost }, isNew: true, onSaved);

    public Task<bool> CanLeaveAsync() => UnsavedChanges.CanLeaveAsync(_dialogs, Title, IsDirty, Checks.Blocking, SaveNowAsync);

    public void Dispose() => Preview.Dispose();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(TraitName) or nameof(CostText) or nameof(SelectedRace))
        {
            OnFieldChanged();
        }
    }

    private bool CanSave() => IsDirty && Checks.Blocking.Count == 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync() => await SaveNowAsync();

    [RelayCommand]
    private void ToggleGuide() => IsGuideVisible = !IsGuideVisible;

    /// <summary>"3", "+3", "-2" and "−2" (a typographic minus); "1+1" is not a cost.</summary>
    private static bool TryParseCost(string text, out int cost) =>
        int.TryParse(text.Trim().Replace('\u2212', '-'), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out cost);

    private static string CostTextOf(int cost) => cost.ToString(CultureInfo.InvariantCulture);

    private void OnFieldChanged()
    {
        if (!_loading)
        {
            Refresh();
            Preview.DrawSoon();
        }
    }

    private void Load(RaceTrait trait, bool isNew, Action<Guid, Guid>? onSaved)
    {
        _loaded = trait;
        _onSaved = onSaved;
        _allRaces = _races.GetRaces();
        _loading = true;
        try
        {
            IsNew = isNew;
            RaceChoices = [RaceChoice.Common, .. _allRaces.Select(race => new RaceChoice(race.Id, race.Name))];
            SelectedRace = RaceChoices.FirstOrDefault(choice => choice.Id == trait.RaceId) ?? RaceChoice.Common;
            TraitName = trait.Name;
            CostText = CostTextOf(trait.Cost);
            Effect.Text = trait.Description;
        }
        finally
        {
            _loading = false;
        }

        Refresh();
        Preview.DrawNow();
    }

    /// <summary>Saves, unless the user decides not to after the print checks.</summary>
    /// <returns>Whether the trait was saved.</returns>
    private async Task<bool> SaveNowAsync()
    {
        if (!await Checks.ConfirmSaveAsync(_dialogs, EntryKind))
        {
            return false;
        }

        RaceTrait trait = AsSaved();
        if (IsNew || trait.RaceId != _loaded.RaceId)
        {
            // Last in its race, as the traits are now (another page may have added one).
            trait.SortOrder = _races.GetTraits().Where(other => other.RaceId == trait.RaceId && other.Id != trait.Id)
                .Select(other => other.SortOrder).DefaultIfEmpty(-1).Max() + 1;
        }

        _races.SaveTrait(trait);
        _onSaved?.Invoke(trait.RaceId, trait.Id);
        _notices.Show(trait.Name + " saved.");
        Load(trait, isNew: false, _onSaved);
        return true;
    }

    /// <summary>
    /// The trait as it will be saved: each field changed since it was loaded is tidied, the effect's lines joined (one
    /// table cell); a cost that is not a number is 0 (it stops the save).
    /// </summary>
    private RaceTrait AsSaved()
    {
        RaceTrait trait = Copies.Of(_loaded);
        trait.RaceId = SelectedRace.Id;
        trait.Name = EntryTidying.IfChanged(TraitName, _loaded.Name, EntryTextCleaner.Name);
        trait.Cost = TryParseCost(CostText, out int cost) ? cost : 0;
        trait.Description = EntryTidying.IfChanged(Effect.Text, _loaded.Description, text => RaceBook.Effect(EntryTextCleaner.Description(text)));
        return trait;
    }

    private void Refresh()
    {
        RaceTrait trait = AsSaved();
        // "+2" or "02" for a cost of 2 is no change.
        bool costChanged = TryParseCost(CostText, out int cost) ? cost != _loaded.Cost : CostText != CostTextOf(_loaded.Cost);
        IsDirty = costChanged || (TraitName, SelectedRace.Id, Effect.Text) != (_loaded.Name, _loaded.RaceId, _loaded.Description);
        Checks = ChecksOf(trait);
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Title));
    }

    private PrintChecks ChecksOf(RaceTrait trait)
    {
        List<string> blocking = [];
        if (trait.Name.Length == 0)
        {
            blocking.Add(NoName);
        }

        if (!TryParseCost(CostText, out _))
        {
            blocking.Add(CostNotANumber);
        }

        // Checked before the lines are joined, to say they will be: that note is shown, not asked about.
        string effect = EntryTidying.IfChanged(Effect.Text, _loaded.Description, EntryTextCleaner.Description);
        IReadOnlyList<string> problems = RaceBook.Check(new RaceTrait { Description = effect });
        return new PrintChecks(
            blocking,
            Asked: [.. problems.Where(problem => problem != RaceBook.SeveralLines)],
            Shown: [.. problems.Where(problem => problem == RaceBook.SeveralLines)]);
    }

    private string DrawPreview()
    {
        RaceTrait trait = AsSaved();
        if (trait.Name.Length == 0)
        {
            trait.Name = PlaceholderName;
        }

        Race? race = _allRaces.FirstOrDefault(found => found.Id == trait.RaceId);
        return BookDocument.PreviewPage(RaceBook.SectionBlocks(new RaceBookSection(race, [trait])));
    }
}
