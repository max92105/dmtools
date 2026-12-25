using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;
using DMTools.Presentation.Threading;

namespace DMTools.Presentation.Monsters;

/// <summary>
/// The filters of the Monster Manager, as DM Tools 1.x has them: name, subtype and alignment by part of the text; type,
/// size and source chosen among the values found; challenge rating, hit points and armor class each from–to. What is
/// typed is applied once typing pauses; a range that is not a number is pointed out.
/// </summary>
public sealed partial class MonsterFilters : ObservableObject, IDisposable
{
    public const string All = "All";

    /// <summary>How long typing must pause before the list is filtered.</summary>
    public static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(150);

    private static readonly string[] TypedFilters =
    [
        nameof(Name), nameof(Subtype), nameof(CrFrom), nameof(CrTo), nameof(HpFrom), nameof(HpTo), nameof(AcFrom), nameof(AcTo),
    ];

    private static readonly string[] ChosenFilters = [nameof(Type), nameof(Size), nameof(Alignment), nameof(Source)];

    private readonly DelayedAction _typed;
    private bool _isResetting = true;

    public MonsterFilters(TimeProvider time)
    {
        _typed = new DelayedAction(time, TypingPause, OnChanged);
        Name = Subtype = CrFrom = CrTo = HpFrom = HpTo = AcFrom = AcTo = RangeProblem = "";
        Types = Sizes = Alignments = Sources = [All];
        Type = Size = Alignment = Source = All;
        _isResetting = false;
    }

    /// <summary>A filter changed (a typed one once typing paused).</summary>
    public event EventHandler? Changed;

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string Subtype { get; set; }

    [ObservableProperty]
    public partial string Type { get; set; }

    [ObservableProperty]
    public partial string Size { get; set; }

    /// <summary>A value found; monsters whose alignment contains it pass ("neutral" also keeps "chaotic neutral").</summary>
    [ObservableProperty]
    public partial string Alignment { get; set; }

    [ObservableProperty]
    public partial string Source { get; set; }

    /// <summary>A challenge rating: "1/4", "0.5", "2".</summary>
    [ObservableProperty]
    public partial string CrFrom { get; set; }

    [ObservableProperty]
    public partial string CrTo { get; set; }

    [ObservableProperty]
    public partial string HpFrom { get; set; }

    [ObservableProperty]
    public partial string HpTo { get; set; }

    [ObservableProperty]
    public partial string AcFrom { get; set; }

    [ObservableProperty]
    public partial string AcTo { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> Types { get; private set; }

    /// <summary>The sizes found, smallest first.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Sizes { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> Alignments { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> Sources { get; private set; }

    /// <summary>"“abc” is not a number: that limit is not applied."; empty when every range is a number.</summary>
    [ObservableProperty]
    public partial string RangeProblem { get; private set; }

    /// <summary>The choices found in the monsters, keeping what is chosen when it is still there.</summary>
    public void Load(IReadOnlyList<Monster> monsters)
    {
        ArgumentNullException.ThrowIfNull(monsters);
        _isResetting = true;
        try
        {
            Types = Found(monsters.Select(monster => monster.Type), Type, StringComparer.OrdinalIgnoreCase, out string type);
            Type = type;
            // Read before the list changes: a list given new choices clears the one chosen.
            string size = Size;
            Sizes = [All, .. monsters.Select(monster => monster.Size).Where(size => size.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(SizeOrder).ThenBy(size => size, StringComparer.OrdinalIgnoreCase)];
            Size = Sizes.Contains(size) ? size : All;
            Alignments = Found(monsters.Select(monster => monster.Alignment), Alignment, StringComparer.OrdinalIgnoreCase, out string alignment);
            Alignment = alignment;
            Sources = Found(monsters.Select(monster => monster.Source), Source, StringComparer.OrdinalIgnoreCase, out string source);
            Source = source;
        }
        finally
        {
            _isResetting = false;
        }
    }

    /// <summary>Whether a monster passes every filter (a range that is not a number is not applied).</summary>
    public bool Passes(Monster monster)
    {
        ArgumentNullException.ThrowIfNull(monster);
        return Contains(monster.Name, Name)
            && Contains(monster.Subtype, Subtype)
            && Contains(monster.Alignment, Alignment == All ? "" : Alignment)
            && Is(monster.Type, Type) && Is(monster.Size, Size) && Is(monster.Source, Source)
            && InRange(monster.ChallengeRating, CrFrom, CrTo, ChallengeRatings.TryParse)
            && InRange(monster.HitPoints, HpFrom, HpTo, TryParseWhole)
            && InRange(monster.ArmorClass, AcFrom, AcTo, TryParseWhole);
    }

    public void Dispose() => _typed.Dispose();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_isResetting || e.PropertyName is not { } name)
        {
            return;
        }

        if (TypedFilters.Contains(name))
        {
            _typed.Restart();
        }
        else if (ChosenFilters.Contains(name))
        {
            OnChanged();
        }
    }

    /// <summary>Every filter back to all (Clear Filters).</summary>
    [RelayCommand]
    private void Clear()
    {
        _isResetting = true;
        try
        {
            Name = Subtype = CrFrom = CrTo = HpFrom = HpTo = AcFrom = AcTo = "";
            Type = Size = Alignment = Source = All;
        }
        finally
        {
            _isResetting = false;
        }

        OnChanged();
    }

    private delegate bool Parser(string typed, out decimal value);

    private static bool TryParseWhole(string typed, out decimal value)
    {
        bool isNumber = int.TryParse(typed.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int whole);
        value = whole;
        return isNumber;
    }

    private static List<string> Found(IEnumerable<string> values, string chosen, StringComparer comparer, out string kept)
    {
        List<string> found = [All, .. values.Where(value => value.Length > 0).Distinct(comparer).Order(comparer)];
        kept = found.Contains(chosen) ? chosen : All;
        return found;
    }

    private static int SizeOrder(string size)
    {
        int position = MonsterSizes.All.ToList().FindIndex(known => known.Equals(size, StringComparison.OrdinalIgnoreCase));
        return position < 0 ? MonsterSizes.All.Count : position;
    }

    private static bool Contains(string value, string part) => part.Trim().Length == 0 || value.Contains(part.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool Is(string value, string chosen) => chosen == All || value.Equals(chosen, StringComparison.OrdinalIgnoreCase);

    private static bool InRange(decimal value, string from, string to, Parser parse) =>
        (from.Trim().Length == 0 || !parse(from, out decimal low) || value >= low)
        && (to.Trim().Length == 0 || !parse(to, out decimal high) || value <= high);

    private void OnChanged()
    {
        RangeProblem = Problem();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private string Problem()
    {
        (string Text, Parser Parse)[] ranges =
        [
            (CrFrom, ChallengeRatings.TryParse), (CrTo, ChallengeRatings.TryParse),
            (HpFrom, TryParseWhole), (HpTo, TryParseWhole), (AcFrom, TryParseWhole), (AcTo, TryParseWhole),
        ];
        foreach ((string text, Parser parse) in ranges)
        {
            if (text.Trim().Length > 0 && !parse(text, out _))
            {
                return $"\u201C{text.Trim()}\u201D is not a number: that limit is not applied.";
            }
        }

        return "";
    }
}
