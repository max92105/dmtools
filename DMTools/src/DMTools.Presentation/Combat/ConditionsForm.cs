using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Combat;
using DMTools.Domain.Combat;
using DMTools.Presentation.Dialogs;

namespace DMTools.Presentation.Combat;

/// <summary>
/// The conditions dialog, as 1.x's window: the 14 conditions as toggles and exhaustion 0–6. A condition the monster is
/// immune to is marked, and pointed out when it is turned on (1.x asked in a second window).
/// </summary>
public sealed partial class ConditionsForm : ObservableObject, IDialogForm
{
    private readonly InitiativeEntry _entry;

    public ConditionsForm(InitiativeEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entry = entry;
        Title = "Conditions \u2014 " + entry.Name;
        Toggles = [.. Conditions.All.Select(condition => new ConditionToggle(condition.Name, condition.IsOn(entry), Conditions.IsImmune(entry, condition.Name)))];
        foreach (ConditionToggle toggle in Toggles)
        {
            toggle.PropertyChanged += OnToggleChanged;
        }

        ImmunityWarning = "";
        Exhaustion = entry.ExhaustionLevel;
        ImmunityWarning = Warning();
    }

    public string Title { get; }

    public string AcceptText => "Apply";

    public bool CanAccept => true;

    public IReadOnlyList<ConditionToggle> Toggles { get; }

    /// <summary>0 to 6.</summary>
    [ObservableProperty]
    public partial int Exhaustion { get; set; }

    /// <summary>"Goblin is immune to Poisoned."; empty when no condition turned on is one it is immune to.</summary>
    [ObservableProperty]
    public partial string ImmunityWarning { get; private set; }

    /// <summary>Writes the conditions and exhaustion chosen on the combatant.</summary>
    public void ApplyTo(InitiativeEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        foreach (ConditionToggle toggle in Toggles)
        {
            Conditions.Named(toggle.Name)!.Set(entry, toggle.IsOn);
        }

        InitiativeTracker.SetExhaustion(entry, Exhaustion);
    }

    [RelayCommand]
    private void IncreaseExhaustion() => Exhaustion = Math.Min(InitiativeEntry.MaxExhaustionLevel, Exhaustion + 1);

    [RelayCommand]
    private void DecreaseExhaustion() => Exhaustion = Math.Max(0, Exhaustion - 1);

    private void OnToggleChanged(object? sender, PropertyChangedEventArgs e) => ImmunityWarning = Warning();

    partial void OnExhaustionChanged(int value) => ImmunityWarning = Warning();

    private string Warning()
    {
        List<string> immune = [.. Toggles.Where(toggle => toggle.IsOn && toggle.IsImmune).Select(toggle => toggle.Name)];
        if (Exhaustion > 0 && Conditions.IsImmune(_entry, "exhaustion"))
        {
            immune.Add("Exhaustion");
        }

        return immune.Count == 0 ? "" : $"{_entry.Name} is immune to {string.Join(", ", immune)}.";
    }
}

/// <summary>A condition of the dialog: on or off, and whether the monster is immune to it.</summary>
public sealed partial class ConditionToggle(string name, bool isOn, bool isImmune) : ObservableObject
{
    /// <summary>"Immune (its stat block says so)" for a condition the monster is immune to; none for the others.</summary>
    public string? Tip => IsImmune ? "Immune (its stat block says so)" : null;

    public string Name { get; } = name;

    public bool IsImmune { get; } = isImmune;

    [ObservableProperty]
    public partial bool IsOn { get; set; } = isOn;
}
