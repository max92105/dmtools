using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Books;
using DMTools.Core.Persistence;
using DMTools.Domain.Feats;
using DMTools.Domain.Sources;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Editing;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Feats;

/// <summary>
/// The feat editor: the feat's fields with the description's formatting buttons and guide, a live preview of the feat as
/// the PDF prints it, what may not print as meant (asked about before saving), the tidying of what was changed, and the
/// question before unsaved changes are lost.
/// </summary>
public sealed partial class FeatEditorViewModel : PageViewModel, INavigationGuard, IDisposable
{
    public const string NoName = "Give the feat a name.";
    public const string IncreaseExamples = "e.g. +1 Strength  ·  +1 to Strength or Dexterity  ·  +1 to any ability score  ·  +2 Wisdom (max 22)";

    /// <summary>How to write a feat so it prints properly, shown beside the description.</summary>
    public static readonly IReadOnlyList<string> Guide =
    [
        "One line = one benefit. With an ability score increase, or two benefits or more, the lines print as \u201CYou gain the following benefits:\u201D and a bulleted list, the increase first. No need to type bullets.",
        "Keep a rule on one line: a sentence that explains the previous one (a limit, a save DC) stays on the same line.",
        "Options: end a line with \u201C:\u201D and start each option with \u201C• \u201D (Options button).",
        "Titles: start a line with a short title and a period, e.g. \u201CAcid. The creature is Corroded...\u201D",
        "Sidebar: a blank line, then \u201CNote: ...\u201D. The box runs to the next blank line.",
        "Wording: capitalize abilities, skills and house-rule conditions (Strength, Athletics, Corroded); write \u201C30 feet\u201D, \u201Conce per short rest\u201D, \u201CDC 8 + your proficiency bonus + your Strength modifier\u201D.",
    ];

    private const string PlaceholderName = "Feat Name";
    private const string EntryKind = "feat";

    private readonly IFeatRepository _feats;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private Feat _loaded = new();
    private string _newTitle = "New Feat";
    private Action<Guid>? _onSaved;
    private bool _loading = true;

    /// <summary>A copy not saved yet: a change to save even before anything is typed.</summary>
    private bool _isUnsavedCopy;

    public FeatEditorViewModel(IFeatRepository feats, IDialogService dialogs, INoticeService notices, TimeProvider time)
    {
        _feats = feats;
        _dialogs = dialogs;
        _notices = notices;
        Preview = new LivePreview(time, DrawPreview);
        FeatName = Source = Prerequisite = AbilityIncrease = Description = AbilityHint = "";
        SourceChoices = [SourceKinds.Homebrew];
        Checks = PrintChecks.None;
        _loading = false;
    }

    public override string Title => IsNew ? _newTitle : FeatName.Trim() is { Length: > 0 } name ? name : "Feat";

    public LivePreview Preview { get; }

    [ObservableProperty]
    public partial string FeatName { get; set; }

    /// <summary>A book code (PHB, XGE...) or anything; "Homebrew" when left empty.</summary>
    [ObservableProperty]
    public partial string Source { get; set; }

    [ObservableProperty]
    public partial string Prerequisite { get; set; }

    [ObservableProperty]
    public partial string AbilityIncrease { get; set; }

    [ObservableProperty]
    public partial string Description { get; set; }

    /// <summary>Where the description's selection starts (the formatting buttons work on it).</summary>
    [ObservableProperty]
    public partial int DescriptionSelectionStart { get; set; }

    [ObservableProperty]
    public partial int DescriptionSelectionEnd { get; set; }

    /// <summary>Every source of the feats, with "Homebrew".</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> SourceChoices { get; private set; }

    /// <summary>What the ability score increase prints as, or examples while there is none.</summary>
    [ObservableProperty]
    public partial string AbilityHint { get; private set; }

    [ObservableProperty]
    public partial PrintChecks Checks { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    /// <summary>Not saved yet.</summary>
    [ObservableProperty]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial bool IsGuideVisible { get; set; }

    /// <summary>Opens a feat.</summary>
    /// <param name="feat">The feat to edit (the editor changes a copy).</param>
    /// <param name="sources">The sources of the feats, suggested in the source box.</param>
    /// <param name="onSaved">Told the feat's id after each save (the list selects it).</param>
    public void Open(Feat feat, IEnumerable<string> sources, Action<Guid>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(feat);
        Load(Copies.Of(feat), sources, isNew: false, onSaved);
    }

    /// <summary>Starts a new homebrew feat.</summary>
    public void StartNew(IEnumerable<string> sources, Action<Guid>? onSaved = null) =>
        Load(new Feat { Source = SourceKinds.Homebrew }, sources, isNew: true, onSaved);

    /// <summary>Starts a new homebrew feat filled from another one, which stays as it is.</summary>
    public void StartHomebrewCopyOf(Feat feat, IEnumerable<string> sources, Action<Guid>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(feat);
        Feat copy = Copies.Of(feat);
        copy.Id = Guid.NewGuid();
        copy.Source = SourceKinds.Homebrew;
        _newTitle = "New Homebrew Feat (from " + feat.Name + ")";
        Load(copy, sources, isNew: true, onSaved, isUnsavedCopy: true);
    }

    public Task<bool> CanLeaveAsync() => UnsavedChanges.CanLeaveAsync(_dialogs, Title, IsDirty, Checks.Blocking, SaveNowAsync);

    public void Dispose() => Preview.Dispose();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!_loading && e.PropertyName is nameof(FeatName) or nameof(Source) or nameof(Prerequisite) or nameof(AbilityIncrease) or nameof(Description))
        {
            Refresh();
            Preview.DrawSoon();
        }
    }

    private bool CanSave() => IsDirty && Checks.Blocking.Count == 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync() => await SaveNowAsync();

    [RelayCommand]
    private void ToggleBullets() => Apply(TextEdits.ToggleBullets(DescriptionAsEdited()));

    [RelayCommand]
    private void InsertOptions() => Apply(TextEdits.InsertOptions(DescriptionAsEdited()));

    [RelayCommand]
    private void InsertTable() => Apply(TextEdits.InsertTable(DescriptionAsEdited()));

    [RelayCommand]
    private void AddNote() => Apply(TextEdits.AppendNote(DescriptionAsEdited()));

    [RelayCommand]
    private void ToggleGuide() => IsGuideVisible = !IsGuideVisible;

    private EditedText DescriptionAsEdited()
    {
        int start = Math.Min(DescriptionSelectionStart, DescriptionSelectionEnd);
        return new EditedText(Description, start, Math.Abs(DescriptionSelectionEnd - DescriptionSelectionStart));
    }

    private void Apply(EditedText edited)
    {
        Description = edited.Text;
        DescriptionSelectionStart = edited.SelectionStart;
        DescriptionSelectionEnd = edited.SelectionEnd;
    }

    private void Load(Feat feat, IEnumerable<string> sources, bool isNew, Action<Guid>? onSaved, bool isUnsavedCopy = false)
    {
        _loaded = feat;
        _onSaved = onSaved;
        _isUnsavedCopy = isUnsavedCopy;
        _loading = true;
        try
        {
            IsNew = isNew;
            // The choices before the source: an editable box given a new list could change the text it shows.
            SourceChoices = [.. sources.Append(SourceKinds.Homebrew).Append(feat.Source).Where(source => source.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];
            FeatName = feat.Name;
            Source = feat.Source;
            Prerequisite = feat.Prerequisite;
            AbilityIncrease = feat.AbilityIncrease;
            Description = feat.Description;
        }
        finally
        {
            _loading = false;
        }

        Refresh();
        Preview.DrawNow();
    }

    /// <summary>Saves, unless the user decides not to after the print checks.</summary>
    /// <returns>Whether the feat was saved.</returns>
    private async Task<bool> SaveNowAsync()
    {
        if (!await Checks.ConfirmSaveAsync(_dialogs, EntryKind))
        {
            return false;
        }

        Feat feat = AsSaved();
        _feats.Save(feat);
        _onSaved?.Invoke(feat.Id);
        _notices.Show(feat.Name + " saved.");
        Load(feat, SourceChoices, isNew: false, _onSaved);
        return true;
    }

    /// <summary>
    /// The feat as it will be saved: each field changed since it was loaded is tidied (an untouched imported text stays
    /// as it was, so the migrations still see it as theirs); an empty source is "Homebrew".
    /// </summary>
    private Feat AsSaved()
    {
        Feat feat = Copies.Of(_loaded);
        feat.Name = Tidied(FeatName, _loaded.Name, EntryTextCleaner.Name);
        feat.Source = Tidied(Source, _loaded.Source, text => text.Trim()) is { Length: > 0 } source ? source : SourceKinds.Homebrew;
        feat.Prerequisite = Tidied(Prerequisite, _loaded.Prerequisite, EntryTextCleaner.Prerequisite);
        feat.AbilityIncrease = Tidied(AbilityIncrease, _loaded.AbilityIncrease, EntryTextCleaner.AbilityIncrease);
        feat.Description = Tidied(Description, _loaded.Description, EntryTextCleaner.Description);
        return feat;
    }

    private static string Tidied(string typed, string loaded, Func<string, string> tidy) => typed == loaded ? loaded : tidy(typed);

    private void Refresh()
    {
        Feat feat = AsSaved();
        IsDirty = (FeatName, Source, Prerequisite, AbilityIncrease, Description)
            != (_loaded.Name, _loaded.Source, _loaded.Prerequisite, _loaded.AbilityIncrease, _loaded.Description)
            || _isUnsavedCopy;
        Checks = new PrintChecks(
            Blocking: feat.Name.Length == 0 ? [NoName] : [],
            Asked: [.. FeatBook.Check(feat).Where(problem => problem != FeatBook.NeedsName)],
            Shown: []);
        IReadOnlyList<string> increases = FeatBook.DescribeIncrease(feat.AbilityIncrease, official: !SourceKinds.IsHomebrew(feat.Source));
        AbilityHint = increases.Count == 0 ? IncreaseExamples : "Prints as: " + string.Join(" ", increases);
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Title));
    }

    private string DrawPreview()
    {
        Feat feat = AsSaved();
        if (feat.Name.Length == 0)
        {
            feat.Name = PlaceholderName;
        }

        return BookDocument.PreviewPage(FeatBook.EntryBlocks(feat));
    }
}
