using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Domain.Characters;
using DMTools.Presentation.Filtering;

namespace DMTools.Presentation.Characters;

/// <summary>
/// The filters of the PC Manager, as DM Tools 1.x has them: the name by part of the text; level, armor class,
/// initiative bonus, passive perception and max HP each from–to. They apply at once; a limit that is not a number is
/// pointed out.
/// </summary>
public sealed partial class PcFilters : ObservableObject
{
    private bool _isClearing = true;

    public PcFilters()
    {
        Name = LevelFrom = LevelTo = AcFrom = AcTo = InitiativeFrom = InitiativeTo = PerceptionFrom = PerceptionTo = HpFrom = HpTo = RangeProblem = "";
        _isClearing = false;
    }

    /// <summary>A filter changed.</summary>
    public event EventHandler? Changed;

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string LevelFrom { get; set; }

    [ObservableProperty]
    public partial string LevelTo { get; set; }

    [ObservableProperty]
    public partial string AcFrom { get; set; }

    [ObservableProperty]
    public partial string AcTo { get; set; }

    [ObservableProperty]
    public partial string InitiativeFrom { get; set; }

    [ObservableProperty]
    public partial string InitiativeTo { get; set; }

    [ObservableProperty]
    public partial string PerceptionFrom { get; set; }

    [ObservableProperty]
    public partial string PerceptionTo { get; set; }

    [ObservableProperty]
    public partial string HpFrom { get; set; }

    [ObservableProperty]
    public partial string HpTo { get; set; }

    /// <summary>"“abc” is not a number: that limit is not applied."; empty when every limit is a number.</summary>
    [ObservableProperty]
    public partial string RangeProblem { get; private set; }

    /// <summary>Whether a character passes every filter (a limit that is not a number is not applied).</summary>
    public bool Passes(PlayerCharacter character)
    {
        ArgumentNullException.ThrowIfNull(character);
        return (Name.Trim().Length == 0 || character.Name.Contains(Name.Trim(), StringComparison.OrdinalIgnoreCase))
            && TypedRange.Contains(character.Level, LevelFrom, LevelTo, TypedRange.Whole)
            && TypedRange.Contains(character.ArmorClass, AcFrom, AcTo, TypedRange.Whole)
            && TypedRange.Contains(character.InitiativeBonus, InitiativeFrom, InitiativeTo, TypedRange.Whole)
            && TypedRange.Contains(character.PassivePerception, PerceptionFrom, PerceptionTo, TypedRange.Whole)
            && TypedRange.Contains(character.MaxHp, HpFrom, HpTo, TypedRange.Whole);
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!_isClearing && e.PropertyName != nameof(RangeProblem))
        {
            OnChanged();
        }
    }

    /// <summary>Every filter emptied (Clear Filters).</summary>
    [RelayCommand]
    private void Clear()
    {
        _isClearing = true;
        try
        {
            Name = LevelFrom = LevelTo = AcFrom = AcTo = InitiativeFrom = InitiativeTo = PerceptionFrom = PerceptionTo = HpFrom = HpTo = "";
        }
        finally
        {
            _isClearing = false;
        }

        OnChanged();
    }

    private void OnChanged()
    {
        RangeProblem = TypedRange.Problem(
        [
            (LevelFrom, TypedRange.Whole), (LevelTo, TypedRange.Whole), (AcFrom, TypedRange.Whole), (AcTo, TypedRange.Whole),
            (InitiativeFrom, TypedRange.Whole), (InitiativeTo, TypedRange.Whole), (PerceptionFrom, TypedRange.Whole),
            (PerceptionTo, TypedRange.Whole), (HpFrom, TypedRange.Whole), (HpTo, TypedRange.Whole),
        ]);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
