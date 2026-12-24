using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Persistence;
using DMTools.Presentation.Monsters.Editor;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Threading;

namespace DMTools.Presentation.Monsters;

/// <summary>
/// The monsters, searched by name, to open one in the editor or make a new one. (The full Monster Manager, with its
/// filters, import and export, comes with phase 5.)
/// </summary>
public sealed partial class MonsterListViewModel : PageViewModel, IDisposable
{
    /// <summary>How long typing must pause before the list is searched again.</summary>
    public static readonly TimeSpan SearchPause = TimeSpan.FromMilliseconds(300);

    private readonly IMonsterRepository _monsters;
    private readonly INavigationService _navigation;
    private readonly DelayedAction _search;

    public MonsterListViewModel(IMonsterRepository monsters, INavigationService navigation, TimeProvider time)
    {
        _monsters = monsters;
        _navigation = navigation;
        _search = new DelayedAction(time, SearchPause, Search);
        SearchText = "";
        Monsters = [];
    }

    public override string Title => "Monster Manager";

    /// <summary>Part of a name; empty shows every monster.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<MonsterListItem> Monsters { get; private set; }

    /// <summary>Searches again, so a monster saved or deleted elsewhere shows as it is now.</summary>
    public override void OnShown() => Search();

    public void Dispose() => _search.Dispose();

    [RelayCommand]
    private async Task NewMonsterAsync() => await _navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.StartNew());

    [RelayCommand]
    private async Task OpenAsync(MonsterListItem monster) =>
        await _navigation.NavigateToAsync<MonsterEditorViewModel>(editor => editor.Open(monster.Id));

    partial void OnSearchTextChanged(string oldValue, string newValue)
    {
        // Not when the constructor sets the first value: the page searches when it is shown.
        if (oldValue is not null)
        {
            _search.Restart();
        }
    }

    private void Search() =>
        Monsters = [.. _monsters.SearchByName(SearchText.Trim()).OrderBy(monster => monster.Name, StringComparer.CurrentCultureIgnoreCase).Select(MonsterListItem.From)];
}
