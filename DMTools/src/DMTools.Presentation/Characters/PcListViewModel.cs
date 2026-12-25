using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Persistence;
using DMTools.Domain.Characters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Characters;

/// <summary>
/// The PC Manager, as DM Tools 1.x has it: the player characters of the table with their fight numbers, filtered; New
/// and Edit open the character dialog, Delete asks first. The characters are read again each time the page is shown,
/// keeping the one chosen.
/// </summary>
public sealed partial class PcListViewModel : PageViewModel
{
    private readonly IPlayerCharacterRepository _characters;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private IReadOnlyList<PlayerCharacter> _all = [];

    public PcListViewModel(IPlayerCharacterRepository characters, IDialogService dialogs, INoticeService notices)
    {
        _characters = characters;
        _dialogs = dialogs;
        _notices = notices;
        Filters.Changed += (_, _) => Refresh();
        Characters = [];
        CountText = "";
    }

    public override string Title => "PC Manager";

    public PcFilters Filters { get; } = new();

    /// <summary>The characters the filters keep, by name.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<PlayerCharacter> Characters { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand), nameof(DeleteCommand))]
    public partial PlayerCharacter? SelectedCharacter { get; set; }

    /// <summary>"1 player character", "5 player characters", "2 of 5 player characters".</summary>
    [ObservableProperty]
    public partial string CountText { get; private set; }

    public override void OnShown()
    {
        _all = _characters.GetAll();
        Refresh();
    }

    [RelayCommand]
    private async Task NewCharacterAsync() => await EditAsync(PcEditorForm.NewCharacter(), isNew: true);

    private bool CanOpen(PlayerCharacter? character) => (character ?? SelectedCharacter) is not null;

    /// <summary>Opens a character in the dialog: the card's (its Edit) or the one chosen (Enter, a double click).</summary>
    [RelayCommand(CanExecute = nameof(CanOpen))]
    private async Task OpenAsync(PlayerCharacter? character) => await EditAsync((character ?? SelectedCharacter)!, isNew: false);

    private bool CanDelete() => SelectedCharacter is not null;

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        PlayerCharacter character = SelectedCharacter!;
        if (!await _dialogs.ConfirmAsync("Delete player character", "Delete " + character.Name + "? This cannot be undone.", "Delete"))
        {
            return;
        }

        _characters.Delete(character.Id);
        _notices.Show(character.Name + " deleted.");
        OnShown();
    }

    private async Task EditAsync(PlayerCharacter character, bool isNew)
    {
        var form = new PcEditorForm(character, isNew);
        if (!await _dialogs.ShowFormAsync(form))
        {
            return;
        }

        PlayerCharacter saved = form.ToCharacter();
        _characters.Save(saved);
        _notices.Show(saved.Name + " saved.");
        OnShown();
        SelectedCharacter = Characters.FirstOrDefault(shown => shown.Id == saved.Id);
    }

    private void Refresh()
    {
        Guid? selectedId = SelectedCharacter?.Id;
        Characters = [.. _all.Where(Filters.Passes)];
        SelectedCharacter = Characters.FirstOrDefault(character => character.Id == selectedId);
        CountText = CountOf(Characters.Count, _all.Count);
    }

    private static string CountOf(int shown, int all)
    {
        string noun = all == 1 ? "player character" : "player characters";
        return shown == all ? $"{all} {noun}" : $"{shown} of {all} {noun}";
    }
}
