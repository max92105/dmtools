using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Domain;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Configuration;

/// <summary>
/// A list of names kept in the database (monster types, monster subtypes), edited as in DM Tools 1.x: a name box with
/// Add, Rename (the selected entry) and Delete. Monsters keep the name they have: the type of a monster is free text.
/// </summary>
public sealed partial class LookupListViewModel : ObservableObject
{
    private readonly LookupListStore _store;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;

    /// <param name="noun">What an entry is, for the messages ("type").</param>
    /// <param name="store">Where the entries are kept, and how many monsters use a name.</param>
    /// <param name="dialogs">Asks before a delete.</param>
    /// <param name="notices">Says what was saved.</param>
    public LookupListViewModel(string noun, LookupListStore store, IDialogService dialogs, INoticeService notices)
    {
        Noun = noun;
        _store = store;
        _dialogs = dialogs;
        _notices = notices;
        Name = "";
        Problem = "";
        Entries = store.Load();
    }

    public string Noun { get; }

    [ObservableProperty]
    public partial IReadOnlyList<LookupEntry> Entries { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RenameCommand), nameof(DeleteCommand))]
    public partial LookupEntry? SelectedEntry { get; set; }

    /// <summary>The name box: a new name, or the selected entry's new name.</summary>
    [ObservableProperty]
    public partial string Name { get; set; }

    /// <summary>Why the last Add or Rename was refused; empty when it was not.</summary>
    [ObservableProperty]
    public partial string Problem { get; private set; }

    partial void OnSelectedEntryChanged(LookupEntry? value)
    {
        Name = value?.Name ?? "";
        Problem = "";
    }

    partial void OnNameChanged(string value) => Problem = "";

    [RelayCommand]
    private void Add()
    {
        if (RefusedName(entryRenamed: null) is { } problem)
        {
            Problem = problem;
            return;
        }

        var entry = new LookupEntry { Name = Name.Trim() };
        _store.Save(entry);
        Reload(select: entry.Id);
        _notices.Show($"{entry.Name} added.");
    }

    private bool HasSelection() => SelectedEntry is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Rename()
    {
        LookupEntry selected = SelectedEntry!;
        if (RefusedName(selected) is { } problem)
        {
            Problem = problem;
            return;
        }

        string oldName = selected.Name;
        if (Name.Trim() == oldName)
        {
            return;
        }

        var renamed = new LookupEntry { Id = selected.Id, Name = Name.Trim() };
        _store.Save(renamed);
        Reload(select: renamed.Id);
        _notices.Show($"{oldName} renamed {renamed.Name}. Monsters with this {Noun} keep \"{oldName}\".");
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteAsync()
    {
        LookupEntry selected = SelectedEntry!;
        int users = _store.MonstersUsing(selected.Name);
        string monsters = users switch
        {
            0 => "No monster uses it.",
            1 => "1 monster uses it: it keeps it as text.",
            _ => $"{users} monsters use it: they keep it as text.",
        };
        if (!await _dialogs.ConfirmAsync($"Delete {Noun}", $"Delete the {Noun} \"{selected.Name}\"? {monsters}", "Delete"))
        {
            return;
        }

        _store.Delete(selected.Id);
        Reload(select: null);
        _notices.Show($"{selected.Name} deleted.");
    }

    /// <param name="entryRenamed">The entry being renamed (its own name, in other letters, is allowed); null for a new one.</param>
    private string? RefusedName(LookupEntry? entryRenamed)
    {
        string name = Name.Trim();
        if (name.Length == 0)
        {
            return $"Type the {Noun}'s name.";
        }

        bool taken = Entries.Any(entry => entry.Id != entryRenamed?.Id && string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase));
        return taken ? $"\"{name}\" is already in the list." : null;
    }

    private void Reload(Guid? select)
    {
        Entries = _store.Load();
        SelectedEntry = select is { } id ? Entries.FirstOrDefault(entry => entry.Id == id) : null;
        if (select is null)
        {
            Name = "";
        }

        Problem = "";
    }
}
