using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Encounters;

namespace DMTools.Presentation.Monsters;

/// <summary>
/// The monsters to choose from, filtered by the Monster Manager's filters (a page shows name, type and challenge rating):
/// the Encounter Builder's and the Initiative Manager's.
/// </summary>
public sealed partial class MonsterPicker : ObservableObject, IDisposable
{
    private IReadOnlyList<Monster> _all = [];

    public MonsterPicker(TimeProvider time)
    {
        Filters = new MonsterFilters(time);
        Filters.Changed += (_, _) => Refresh();
        Monsters = [];
    }

    public MonsterFilters Filters { get; }

    [ObservableProperty]
    public partial IReadOnlyList<MonsterChoice> Monsters { get; private set; }

    [ObservableProperty]
    public partial MonsterChoice? Selected { get; set; }

    /// <summary>The monster chosen, as read; null when none is.</summary>
    public Monster? SelectedMonster => _all.FirstOrDefault(monster => monster.Id == Selected?.Id);

    /// <summary>Every monster, by name: the choice stays when the monster is still there and shown.</summary>
    public IReadOnlyList<Monster> All => _all;

    public void Load(IReadOnlyList<Monster> monsters)
    {
        ArgumentNullException.ThrowIfNull(monsters);
        _all = monsters;
        Filters.Load(monsters);
        Refresh();
    }

    public void Dispose() => Filters.Dispose();

    private void Refresh()
    {
        Guid? selectedId = Selected?.Id;
        Monsters = [.. _all.Where(Filters.Passes).Select(MonsterChoice.From)];
        Selected = Monsters.FirstOrDefault(monster => monster.Id == selectedId);
    }
}
