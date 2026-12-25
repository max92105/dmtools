using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using DMTools.Core.StatBlocks;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Files;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Threading;

namespace DMTools.Presentation.Monsters;

/// <summary>
/// The Monster Manager: every monster, filtered as DM Tools 1.x does; the stat block of the monster chosen; New and Edit;
/// ticks to export monsters to a .dmtm file; import from one. The monsters are read once each time the page is shown and
/// filtered in memory; the ticks are kept by monster.
/// </summary>
public sealed partial class MonsterListViewModel : PageViewModel, IDisposable
{
    /// <summary>How long the choice must stay before its stat block is drawn (arrow keys through the list draw none).</summary>
    public static readonly TimeSpan StatBlockPause = TimeSpan.FromMilliseconds(200);

    public const string NothingTicked = "Tick the monsters to export first.";
    private const string ArchiveDialogTitle = "Monsters";

    private readonly IMonsterRepository _monsters;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IFilePickerService _files;
    private readonly INoticeService _notices;
    private readonly MonsterArchive _archive;
    private readonly DelayedAction _statBlock;
    private readonly HashSet<Guid> _ticked = [];
    private HashSet<Guid> _shown = [];
    private bool _isTickingMany;
    private IReadOnlyList<Monster> _all = [];

    public MonsterListViewModel(
        IMonsterRepository monsters,
        INavigationService navigation,
        IDialogService dialogs,
        IFilePickerService files,
        INoticeService notices,
        MonsterArchive archive,
        TimeProvider time)
    {
        _monsters = monsters;
        _navigation = navigation;
        _dialogs = dialogs;
        _files = files;
        _notices = notices;
        _archive = archive;
        _statBlock = new DelayedAction(time, StatBlockPause, DrawStatBlock);
        Filters = new MonsterFilters(time);
        Filters.Changed += (_, _) => Refresh();
        Monsters = [];
        CountText = TickedText = StatBlockHtml = "";
    }

    public override string Title => "Monster Manager";

    public MonsterFilters Filters { get; }

    /// <summary>The monsters the filters keep, by name.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<MonsterRow> Monsters { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    public partial MonsterRow? SelectedMonster { get; set; }

    /// <summary>"1 monster", "412 monsters".</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    /// <summary>"3 ticked (1 hidden by the filters)"; empty when none is.</summary>
    [ObservableProperty]
    public partial string TickedText { get; private set; }

    /// <summary>The stat block of the monster chosen; empty when none is.</summary>
    [ObservableProperty]
    public partial string StatBlockHtml { get; private set; }

    /// <summary>Reads the monsters again (a monster saved or deleted elsewhere shows as it is now), keeping the choice and the ticks.</summary>
    public override void OnShown()
    {
        _all = _monsters.GetAll();
        _ticked.IntersectWith(_all.Select(monster => monster.Id));
        Filters.Load(_all);
        Refresh();
    }

    public void Dispose()
    {
        _statBlock.Dispose();
        Filters.Dispose();
    }

    // The rows are made anew on each filtering: the stat block is drawn again only for another monster.
    partial void OnSelectedMonsterChanged(MonsterRow? oldValue, MonsterRow? newValue)
    {
        if (oldValue?.Id != newValue?.Id)
        {
            _statBlock.Restart();
        }
    }

    [RelayCommand]
    private async Task NewMonsterAsync() => await _navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.StartNew());

    private bool CanOpen(MonsterRow? row) => (row ?? SelectedMonster) is not null;

    /// <summary>Opens a monster in the editor: the row's (its ✎) or the one chosen (Enter, a double click).</summary>
    [RelayCommand(CanExecute = nameof(CanOpen))]
    private async Task OpenAsync(MonsterRow? row)
    {
        Guid id = (row ?? SelectedMonster)!.Id;
        await _navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.Open(id));
    }

    /// <summary>Ticks every monster shown; when they all are, unticks them (the hidden ones keep their tick).</summary>
    [RelayCommand]
    private void TickAllShown()
    {
        bool tick = Monsters.Any(row => !row.IsTicked);
        _isTickingMany = true;
        try
        {
            foreach (MonsterRow row in Monsters)
            {
                row.IsTicked = tick;
            }
        }
        finally
        {
            _isTickingMany = false;
        }

        RefreshTicked();
    }

    /// <summary>Writes every ticked monster (shown or not, as 1.x) to a .dmtm file.</summary>
    [RelayCommand]
    private async Task ExportTickedAsync()
    {
        List<Guid> ids = [.. _all.Where(monster => _ticked.Contains(monster.Id)).Select(monster => monster.Id)];
        if (ids.Count == 0)
        {
            await _dialogs.ShowMessageAsync(ArchiveDialogTitle, NothingTicked);
            return;
        }

        // Made in memory first, on this thread (the database takes one reader at a time), then the file is asked for:
        // a failure never leaves an empty or half-written file over an existing one.
        using var archive = new MemoryStream();
        int written = _archive.Export(ids, archive);
        if (written == 0)
        {
            _notices.Show("No monster was exported: they were deleted.");
            return;
        }

        string suggested = ids.Count == 1 ? _all.First(monster => monster.Id == ids[0]).Name : "Monsters";
        await using Stream? file = await _files.CreateFileAsync("Export monsters", FileNames.From(suggested, "Monsters") + FileKind.MonsterArchive.Extension, FileKind.MonsterArchive);
        if (file is null)
        {
            return;
        }

        archive.Position = 0;
        await archive.CopyToAsync(file);
        _notices.Show(Counted(written) + " exported.");
    }

    /// <summary>Adds the monsters of a .dmtm file, all of them or none; the first one is then chosen, the filters cleared.</summary>
    [RelayCommand]
    private async Task ImportAsync()
    {
        IReadOnlyList<Monster> imported;
        try
        {
            using var copy = new MemoryStream();
            await using (Stream? file = await _files.OpenFileAsync("Import monsters", FileKind.MonsterArchive))
            {
                if (file is null)
                {
                    return;
                }

                await file.CopyToAsync(copy);
            }

            copy.Position = 0;
            imported = _archive.Import(copy);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or ArgumentException)
        {
            await _dialogs.ShowMessageAsync(ArchiveDialogTitle, "Nothing was imported. " + exception.Message);
            return;
        }

        _notices.Show(Counted(imported.Count) + " imported.");
        Filters.ClearCommand.Execute(null);
        OnShown();
        SelectedMonster = Monsters.FirstOrDefault(row => row.Id == imported[0].Id);
    }

    private static string Counted(int count) => count == 1 ? "1 monster" : count.ToString(CultureInfo.InvariantCulture) + " monsters";

    private void Refresh()
    {
        Guid? chosen = SelectedMonster?.Id;
        Monsters = [.. _all.Where(Filters.Passes).Select(monster => new MonsterRow(monster, _ticked.Contains(monster.Id), OnTicked))];
        _shown = [.. Monsters.Select(row => row.Id)];
        CountText = Counted(Monsters.Count);
        SelectedMonster = Monsters.FirstOrDefault(row => row.Id == chosen);
        RefreshTicked();
    }

    private void OnTicked(Guid monsterId, bool isTicked)
    {
        if (isTicked)
        {
            _ticked.Add(monsterId);
        }
        else
        {
            _ticked.Remove(monsterId);
        }

        if (!_isTickingMany)
        {
            RefreshTicked();
        }
    }

    private void RefreshTicked()
    {
        int hidden = _ticked.Count(id => !_shown.Contains(id));
        TickedText = _ticked.Count == 0 ? ""
            : _ticked.Count + " ticked" + (hidden > 0 ? $" ({hidden} hidden by the filters)" : "");
    }

    private void DrawStatBlock() =>
        StatBlockHtml = SelectedMonster is { } row && _monsters.FindStatBlock(row.Id) is { } statBlock
            ? StatBlockRenderer.Render(statBlock, StatBlockFonts.Embedded)
            : "";
}
