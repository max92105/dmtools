using CommunityToolkit.Mvvm.ComponentModel;
using DMTools.Core.Monsters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Threading;

namespace DMTools.Presentation.Monsters.Library;

/// <summary>
/// The library of actions or of traits, as DM Tools 1.x has it: every monster's, filtered by monster, name and text,
/// with what the chosen one becomes on this monster (its name replaced, and its numbers computed with an ability when
/// one is chosen). The monster and name filters apply at once; the text filter, slower, once typing pauses.
/// </summary>
public abstract partial class PartLibraryForm : ObservableObject, ISizedDialogForm, IDisposable
{
    /// <summary>How long typing in the text filter must pause before the list is filtered.</summary>
    public static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(200);

    private readonly IReadOnlyList<LibraryRow> _rows;
    private readonly DelayedAction _textFilter;
    private readonly bool _isReady;

    protected PartLibraryForm(string title, IReadOnlyList<LibraryRow> rows, IReadOnlyList<AbilityChoice> abilities, string startAbility, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(abilities);
        Title = title;
        _rows = rows;
        _textFilter = new DelayedAction(time, TypingPause, Filter);
        MonsterFilter = NameFilter = TextFilter = Preview = "";
        Abilities = [AbilityItem.KeepNumbers, .. abilities.Select(AbilityItem.For)];
        Ability = Abilities.FirstOrDefault(item => string.Equals(item.Choice?.Ability, startAbility.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? AbilityItem.KeepNumbers;
        Shown = rows;
        _isReady = true;
    }

    public string Title { get; }

    public string AcceptText => "Apply";

    public double Width => 980;

    public double Height => 680;

    public bool CanAccept => Selected is not null;

    /// <summary>"Keep its numbers", then the monster's abilities with their modifiers.</summary>
    public IReadOnlyList<AbilityItem> Abilities { get; }

    [ObservableProperty]
    public partial string MonsterFilter { get; set; }

    [ObservableProperty]
    public partial string NameFilter { get; set; }

    [ObservableProperty]
    public partial string TextFilter { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    public partial IReadOnlyList<LibraryRow> Shown { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAccept))]
    public partial LibraryRow? Selected { get; set; }

    /// <summary>The ability the numbers of the text are computed with; "Keep its numbers" for none.</summary>
    [ObservableProperty]
    public partial AbilityItem Ability { get; set; }

    /// <summary>What the chosen one becomes on this monster.</summary>
    [ObservableProperty]
    public partial string Preview { get; private set; }

    /// <summary>"12 of 9,843".</summary>
    public string CountText => $"{Shown.Count:#,0} of {_rows.Count:#,0}";

    public void Dispose()
    {
        _textFilter.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>What the row becomes on this monster, as text.</summary>
    protected abstract string PreviewOf(LibraryRow row, AbilityChoice? ability);

    partial void OnMonsterFilterChanged(string value) => Filter();

    partial void OnNameFilterChanged(string value) => Filter();

    partial void OnTextFilterChanged(string value) => _textFilter.Restart();

    partial void OnSelectedChanged(LibraryRow? value) => ShowPreview();

    partial void OnAbilityChanged(AbilityItem value) => ShowPreview();

    private void Filter()
    {
        if (!_isReady)
        {
            return;
        }

        LibraryRow? selected = Selected;
        Shown = [.. _rows.Where(Passes)];
        Selected = selected is not null && Passes(selected) ? selected : null;
    }

    private bool Passes(LibraryRow row) =>
        Contains(row.MonsterName, MonsterFilter) && Contains(row.Name, NameFilter) && Contains(row.Description, TextFilter);

    private static bool Contains(string text, string filter) => text.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase);

    private void ShowPreview() => Preview = Selected is null ? "" : PreviewOf(Selected, Ability?.Choice);
}

/// <summary>The library of one kind of part: actions or traits.</summary>
/// <typeparam name="TPart">An action or a trait.</typeparam>
public sealed class PartLibraryForm<TPart> : PartLibraryForm
    where TPart : class
{
    private readonly IReadOnlyList<LibraryEntry<TPart>> _entries;
    private readonly PartLibraryRules<TPart> _rules;

    /// <param name="title">"Actions library".</param>
    /// <param name="entries">The library, by monster and name.</param>
    /// <param name="rules">How a part is shown and applied.</param>
    /// <param name="abilities">The monster's abilities and modifiers, to compute the numbers with.</param>
    /// <param name="startAbility">The ability chosen at first ("STR"); empty to keep the numbers.</param>
    /// <param name="time">For the text filter's pause.</param>
    public PartLibraryForm(
        string title,
        IReadOnlyList<LibraryEntry<TPart>> entries,
        PartLibraryRules<TPart> rules,
        IReadOnlyList<AbilityChoice> abilities,
        string startAbility,
        TimeProvider time)
        : base(title, RowsOf(entries, rules), abilities, startAbility, time)
    {
        _entries = entries;
        _rules = rules;
    }

    /// <summary>The chosen part as it becomes on this monster; null when none is chosen.</summary>
    public TPart? Applied => Selected is null ? null : _rules.Apply(_entries[Selected.Index], Ability?.Choice);

    protected override string PreviewOf(LibraryRow row, AbilityChoice? ability)
    {
        ArgumentNullException.ThrowIfNull(row);
        TPart applied = _rules.Apply(_entries[row.Index], ability);
        return _rules.NameOf(applied) + ". " + _rules.DescriptionOf(applied);
    }

    private static List<LibraryRow> RowsOf(IReadOnlyList<LibraryEntry<TPart>> entries, PartLibraryRules<TPart> rules)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(rules);
        return [.. entries.Select((entry, index) => new LibraryRow(index, entry.MonsterName, rules.NameOf(entry.Part), rules.DescriptionOf(entry.Part)))];
    }
}

/// <summary>How the library shows a part and applies it to the monster edited.</summary>
/// <param name="NameOf">The part's name.</param>
/// <param name="DescriptionOf">The part's text.</param>
/// <param name="Apply">The part as it becomes on the monster, with its numbers computed with the ability (null to keep them).</param>
public sealed record PartLibraryRules<TPart>(Func<TPart, string> NameOf, Func<TPart, string> DescriptionOf, Func<LibraryEntry<TPart>, AbilityChoice?, TPart> Apply);
