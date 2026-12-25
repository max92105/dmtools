using System.ComponentModel;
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
/// The race editor: the race's name and description with its formatting buttons and guide, a live preview of its section
/// of the PDF (with its traits), the wording hints, the tidying of what was changed, and the leave guard. Nothing is asked
/// before saving (as in DM Tools 1.x).
/// </summary>
public sealed partial class RaceEditorViewModel : PageViewModel, INavigationGuard, IDisposable
{
    public const string NoName = "Give the race a name.";

    /// <summary>How to write a race so it prints properly.</summary>
    public static readonly IReadOnlyList<string> Guide =
    [
        "Name: singular, as a tag: Elf, Half-Orc. The PDF titles the section \u201CElf Traits\u201D.",
        "Description: a few sentences about the race, one paragraph per line. Without one, the PDF says who can buy the traits.",
        "Sidebar: a blank line, then \u201CNote: ...\u201D.",
    ];

    private const string PlaceholderName = "Race";

    private readonly IRaceRepository _races;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private Race _loaded = new();
    private IReadOnlyList<RaceTrait> _traits = [];
    private Action<Guid>? _onSaved;
    private bool _loading = true;

    public RaceEditorViewModel(IRaceRepository races, IDialogService dialogs, INoticeService notices, TimeProvider time)
    {
        _races = races;
        _dialogs = dialogs;
        _notices = notices;
        Preview = new LivePreview(time, DrawPreview);
        Description.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FormattedText.Text))
            {
                OnFieldChanged();
            }
        };
        RaceName = "";
        Checks = PrintChecks.None;
        _loading = false;
    }

    public override string Title => IsNew ? "New Race" : RaceName.Trim() is { Length: > 0 } name ? name : PlaceholderName;

    public LivePreview Preview { get; }

    /// <summary>Singular, as a tag: "Elf".</summary>
    [ObservableProperty]
    public partial string RaceName { get; set; }

    /// <summary>Printed under the race's header; optional.</summary>
    public FormattedText Description { get; } = new();

    [ObservableProperty]
    public partial PrintChecks Checks { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    [ObservableProperty]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial bool IsGuideVisible { get; set; }

    /// <summary>Opens a race.</summary>
    /// <param name="race">The race to edit (the editor changes a copy).</param>
    /// <param name="onSaved">Told the race's id after each save (the page selects it).</param>
    public void Open(Race race, Action<Guid>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(race);
        Load(Copies.Of(race), isNew: false, onSaved);
    }

    /// <summary>Starts a new race (saved last in the list).</summary>
    public void StartNew(Action<Guid>? onSaved = null) => Load(new Race(), isNew: true, onSaved);

    public Task<bool> CanLeaveAsync() => UnsavedChanges.CanLeaveAsync(_dialogs, Title, IsDirty, Checks.Blocking, SaveNow);

    public void Dispose() => Preview.Dispose();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(RaceName))
        {
            OnFieldChanged();
        }
    }

    private bool CanSave() => IsDirty && Checks.Blocking.Count == 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => SaveNow();

    [RelayCommand]
    private void ToggleGuide() => IsGuideVisible = !IsGuideVisible;

    private void OnFieldChanged()
    {
        if (!_loading)
        {
            Refresh();
            Preview.DrawSoon();
        }
    }

    private void Load(Race race, bool isNew, Action<Guid>? onSaved)
    {
        _loaded = race;
        _onSaved = onSaved;
        _traits = [.. _races.GetTraits().Where(trait => trait.RaceId == race.Id && !trait.IsCommon())];
        _loading = true;
        try
        {
            IsNew = isNew;
            RaceName = race.Name;
            Description.Text = race.Description;
        }
        finally
        {
            _loading = false;
        }

        Refresh();
        Preview.DrawNow();
    }

    private void SaveNow()
    {
        Race race = AsSaved();
        if (IsNew)
        {
            IReadOnlyList<Race> existing = _races.GetRaces();
            race.SortOrder = existing.Count == 0 ? 0 : existing.Max(found => found.SortOrder) + 1;
        }

        _races.SaveRace(race);
        _onSaved?.Invoke(race.Id);
        _notices.Show(race.Name + " saved.");
        Load(race, isNew: false, _onSaved);
    }

    /// <summary>The race as it will be saved: each field changed since it was loaded is tidied.</summary>
    private Race AsSaved()
    {
        Race race = Copies.Of(_loaded);
        race.Name = EntryTidying.IfChanged(RaceName, _loaded.Name, EntryTextCleaner.Name);
        race.Description = EntryTidying.IfChanged(Description.Text, _loaded.Description, EntryTextCleaner.Description);
        return race;
    }

    private void Refresh()
    {
        Race race = AsSaved();
        IsDirty = (RaceName, Description.Text) != (_loaded.Name, _loaded.Description);
        Checks = new PrintChecks(Blocking: race.Name.Length == 0 ? [NoName] : [], Asked: [], Shown: StyleHints.Check(race.Description));
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Title));
    }

    private string DrawPreview()
    {
        Race race = AsSaved();
        if (race.Name.Length == 0)
        {
            race.Name = PlaceholderName;
        }

        return BookDocument.PreviewPage(RaceBook.SectionBlocks(new RaceBookSection(race, _traits)));
    }
}
