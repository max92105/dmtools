using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;

namespace DMTools.Presentation.Loot;

/// <summary>The rolled loot of the session: its lines, the total, Clear and Copy (as text).</summary>
public sealed partial class RolledLootPanel : ObservableObject, IDisposable
{
    private readonly LootSession _session;
    private readonly IClipboardService _clipboard;
    private readonly INoticeService _notices;

    public RolledLootPanel(LootSession session, IClipboardService clipboard, INoticeService notices)
    {
        _session = session;
        _clipboard = clipboard;
        _notices = notices;
        Rows = [];
        TotalText = "";
        _session.Changed += OnSessionChanged;
        Refresh();
    }

    /// <summary>A line was chosen (the details show it).</summary>
    public event EventHandler<RolledLootRow>? Chosen;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand), nameof(CopyCommand))]
    public partial IReadOnlyList<RolledLootRow> Rows { get; private set; }

    [ObservableProperty]
    public partial RolledLootRow? SelectedRow { get; set; }

    /// <summary>"3 items · coins worth 1,250 gp · known value 2,050 gp".</summary>
    [ObservableProperty]
    public partial string TotalText { get; private set; }

    public void Dispose() => _session.Changed -= OnSessionChanged;

    partial void OnSelectedRowChanged(RolledLootRow? value)
    {
        if (value is not null)
        {
            Chosen?.Invoke(this, value);
        }
    }

    private bool HasRows() => Rows.Count > 0;

    [RelayCommand(CanExecute = nameof(HasRows))]
    private void Clear() => _session.ClearLoot();

    [RelayCommand(CanExecute = nameof(HasRows))]
    private async Task CopyAsync()
    {
        IEnumerable<string> lines = Rows.Select(row => row.AsText());
        string text = string.Join(Environment.NewLine, TotalText.Length > 0 ? lines.Append(TotalText) : lines) + Environment.NewLine;
        _notices.Show(await _clipboard.CopyTextAsync(text) ? "Rolled loot copied." : "The system gave no clipboard.");
    }

    private void OnSessionChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        Rows = [.. _session.Loot.Select(kept => new RolledLootRow(kept))];
        decimal total = _session.Loot.Sum(kept => kept.TotalValueGp ?? 0);
        decimal coins = _session.Loot.Where(kept => kept.Loot.IsCoins()).Sum(kept => kept.TotalValueGp ?? 0);
        int items = _session.Loot.Where(kept => !kept.Loot.IsCoins()).Sum(kept => kept.Quantity);
        List<string> parts = [];
        if (items > 0)
        {
            parts.Add(LootText.Counted(items, "item"));
        }

        if (coins > 0)
        {
            parts.Add("coins worth " + LootText.Gold(coins));
        }

        if (total > coins)
        {
            parts.Add("known value " + LootText.Gold(total));
        }

        TotalText = string.Join(" · ", parts);
    }
}
