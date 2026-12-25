using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DMTools.App.Controls;
using DMTools.Presentation.Combat;

namespace DMTools.App.Views.Combat;

/// <summary>
/// The Initiative Manager. A combatant's initiative or name is committed on Enter or when its box is left (the order does
/// not move while a number is typed); Enter in the amount box applies it as damage. The Left / Right arrows move the turn
/// when no box, list or choice has the keyboard; the combatant whose turn it is is brought into view; a double click on a
/// player edits it.
/// </summary>
internal sealed partial class InitiativeManagerView : UserControl
{
    private InitiativeManagerViewModel? _page;

    public InitiativeManagerView()
    {
        InitializeComponent();
        CombatantList.AddHandler(KeyDownEvent, OnFieldKeyDown, RoutingStrategies.Tunnel);
        CombatantList.AddHandler(LostFocusEvent, (_, e) => Commit(e.Source as TextBox), RoutingStrategies.Bubble);
        AddHandler(KeyDownEvent, OnPageKeyDown, RoutingStrategies.Bubble);
        ListKeys.Attach(PlayerList, () => _page?.OpenPlayerCommand, () => null);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        _page?.PropertyChanged -= OnPageChanged;
        _page = DataContext as InitiativeManagerViewModel;
        _page?.PropertyChanged += OnPageChanged;
    }

    /// <summary>The arrows move the turn, unless the keyboard is in a box, a list or a choice.</summary>
    private void OnPageKeyDown(object? sender, KeyEventArgs e)
    {
        if (_page is null || e.KeyModifiers != KeyModifiers.None || IsTypingIn(TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement()))
        {
            return;
        }

        if (e.Key == Key.Right)
        {
            _page.NextTurnCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Left)
        {
            _page.PreviousTurnCommand.Execute(null);
            e.Handled = true;
        }
    }

    private static bool IsTypingIn(object? focused) => focused is TextBox or NumericUpDown or ListBox or ListBoxItem or ComboBox;

    private void OnFieldKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.Source is not TextBox { DataContext: CombatantRow row } box || _page is null)
        {
            return;
        }

        if (Equals(box.Tag, "amount"))
        {
            _page.DamageCommand.Execute(row);
        }
        else
        {
            Commit(box);
        }

        // Back to the fight, so the arrows move the turn again.
        Focus();
        e.Handled = true;
    }

    /// <summary>Gives a row's initiative or name box to the page, then shows what was kept.</summary>
    private void Commit(TextBox? box)
    {
        if (_page is null || box is not { DataContext: CombatantRow row } || !box.Classes.Contains("combatField"))
        {
            return;
        }

        if (Equals(box.Tag, "initiative"))
        {
            _page.CommitInitiative(row, box.Text ?? "");
            box.Text = row.InitiativeText;
        }
        else if (Equals(box.Tag, "name"))
        {
            _page.CommitName(row, box.Text ?? "");
            box.Text = row.Name;
        }
    }

    private void OnPageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(InitiativeManagerViewModel.CurrentRow) && _page?.CurrentRow is { } current)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() => CombatantList.ContainerFromItem(current)?.BringIntoView());
        }
    }
}
