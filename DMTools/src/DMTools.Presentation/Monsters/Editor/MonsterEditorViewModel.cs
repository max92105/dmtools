using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Core.StatBlocks;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Editing;
using DMTools.Presentation.Files;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Threading;

namespace DMTools.Presentation.Monsters.Editor;

/// <summary>
/// The monster editor: one stat block, loaded whole and saved whole, with a live preview of the stat block, the problems
/// that stop a save, and a question before unsaved changes are lost.
/// </summary>
public sealed partial class MonsterEditorViewModel : PageViewModel, INavigationGuard, IDisposable
{
    /// <summary>How long editing must pause before the preview is drawn again.</summary>
    public static readonly TimeSpan PreviewPause = TimeSpan.FromMilliseconds(400);

    private readonly IMonsterRepository _monsters;
    private readonly IMonsterTypeRepository _monsterTypes;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private readonly INavigationService _navigation;
    private readonly IFilePickerService _files;
    private readonly MonsterArchive _archive;
    private readonly DelayedAction _previewRefresh;

    /// <summary>The stat block as last saved (its text): differing from it means unsaved changes.</summary>
    private string _savedText = "";
    private bool _loading;
    private bool _deleted;

    public MonsterEditorViewModel(
        IMonsterRepository monsters,
        IMonsterTypeRepository monsterTypes,
        IDialogService dialogs,
        INoticeService notices,
        INavigationService navigation,
        IFilePickerService files,
        MonsterArchive archive,
        TimeProvider time)
    {
        _monsters = monsters;
        _monsterTypes = monsterTypes;
        _dialogs = dialogs;
        _notices = notices;
        _navigation = navigation;
        _files = files;
        _archive = archive;
        _previewRefresh = new DelayedAction(time, PreviewPause, DrawPreview);

        ArmorClasses = Watched(new EditableList<ArmorClassRow>(ArmorClassRow.New));
        Speeds = Watched(new EditableList<SpeedRow>(SpeedRow.New));
        Senses = Watched(new EditableList<SenseRow>(SenseRow.New));
        DamageModifiers = Watched(new EditableList<DamageModifierRow>(DamageModifierRow.New));
        Traits = Watched(new EditableList<TraitRow>(TraitRow.New));
        Actions = Watched(new EditableList<ActionRow>(() => ActionRow.New(AttackBonusFor)));
        InitializeFields();
    }

    public override string Title => IsNew && Name.Length == 0 ? "New Monster" : Name;

    /// <summary>Opens a saved monster.</summary>
    /// <exception cref="InvalidOperationException">The monster no longer exists.</exception>
    public void Open(Guid monsterId) =>
        Load(_monsters.FindStatBlock(monsterId) ?? throw new InvalidOperationException("This monster no longer exists."), isUnsaved: false);

    /// <summary>Starts a new monster: unsaved, and not "changed" until something is typed.</summary>
    public void StartNew()
    {
        Load(NewMonster(), isUnsaved: true);
        _savedText = Copies.TextOf(Build());
        RefreshState();
    }

    /// <summary>Starts an unsaved copy of a monster, "… (copy)", under new ids.</summary>
    public void StartCopyOf(MonsterStatBlock source)
    {
        ArgumentNullException.ThrowIfNull(source);
        MonsterStatBlock copy = StatBlockCopies.WithNewIds(source);
        copy.Monster.Name = source.Monster.Name + " (copy)";
        Load(copy, isUnsaved: true);
    }

    public async Task<bool> CanLeaveAsync()
    {
        if (!IsDirty || _deleted)
        {
            return true;
        }

        switch (await _dialogs.AskAboutUnsavedChangesAsync(Title))
        {
            case UnsavedChangesAnswer.Discard:
                return true;
            case UnsavedChangesAnswer.Save when Problems.Count > 0:
                await _dialogs.ShowMessageAsync("Not saved", string.Join(Environment.NewLine, Problems));
                return false;
            case UnsavedChangesAnswer.Save:
                SaveNow();
                return true;
            default:
                return false;
        }
    }

    public void Dispose() => _previewRefresh.Dispose();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!_loading && e.PropertyName is { } name && !IsStateProperty(name))
        {
            OnEdited();
        }
    }

    private bool CanSave() => IsDirty && Problems.Count == 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => SaveNow();

    private bool CanDelete() => !IsNew;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (!await _dialogs.ConfirmAsync("Delete monster", "Delete " + Title + "? This cannot be undone.", "Delete"))
        {
            return;
        }

        _monsters.Delete(MonsterId);
        _deleted = true;
        _notices.Show(Title + " deleted.");
        await _navigation.GoBackAsync();
    }

    /// <summary>Opens an unsaved copy of the monster as it is edited now.</summary>
    [RelayCommand]
    private async Task CopyAsync()
    {
        MonsterStatBlock current = Build();
        await _navigation.NavigateToAsync<MonsterEditorViewModel>(copy => copy.StartCopyOf(current));
    }

    private bool CanExport() => !IsNew && !IsDirty;

    /// <summary>Writes the saved monster to a .dmtm archive, which DM Tools 1.x and 2 import.</summary>
    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        // Made in memory first: a failure never leaves a half-written file over an existing one.
        using var archive = new MemoryStream();
        _archive.Export([MonsterId], archive);
        await using Stream? file = await _files.CreateFileAsync(
            "Export monster", FileNames.From(Title, "Monster") + FileKind.MonsterArchive.Extension, FileKind.MonsterArchive);
        if (file is null)
        {
            return;
        }

        archive.Position = 0;
        await archive.CopyToAsync(file);
        _notices.Show(Title + " exported.");
    }

    private void SaveNow()
    {
        MonsterStatBlock statBlock = Build();
        _monsters.Save(statBlock);
        _notices.Show(statBlock.Monster.Name + " saved.");
        // Read back: the repository numbers the parts and copies the main armor class.
        Open(statBlock.Monster.Id);
    }

    private void OnEdited()
    {
        RefreshState();
        _previewRefresh.Restart();
    }

    private void RefreshState()
    {
        MonsterStatBlock current = Build();
        IsDirty = Copies.TextOf(current) != _savedText;
        Problems = MonsterProblems.Of(current);
        SaveCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
        ExportCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Title));
    }

    private void DrawPreview() => PreviewHtml = StatBlockRenderer.Render(Build(), StatBlockFonts.Embedded);

    private EditableList<TRow> Watched<TRow>(EditableList<TRow> list)
        where TRow : class, INotifyPropertyChanged
    {
        list.Changed += (_, _) =>
        {
            if (!_loading)
            {
                OnEdited();
            }
        };
        return list;
    }
}
