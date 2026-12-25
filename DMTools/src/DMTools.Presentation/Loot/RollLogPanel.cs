using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DMTools.Presentation.Loot;

/// <summary>The roll log of the session: every die rolled, to check or narrate a result; Clear.</summary>
public sealed partial class RollLogPanel : ObservableObject, IDisposable
{
    private readonly LootSession _session;

    public RollLogPanel(LootSession session)
    {
        _session = session;
        Text = session.Log;
        _session.Changed += OnSessionChanged;
    }

    [ObservableProperty]
    public partial string Text { get; private set; }

    public void Dispose() => _session.Changed -= OnSessionChanged;

    [RelayCommand]
    private void Clear() => _session.ClearLog();

    private void OnSessionChanged(object? sender, EventArgs e) => Text = _session.Log;
}
