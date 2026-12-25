using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DMTools.App.Controls;
using DMTools.Presentation.Combat;

namespace DMTools.App.Views.Combat;

/// <summary>
/// The Initiative Manager. A combatant's initiative or name is committed on Enter or when its box is left (the order does
/// not move while a number is typed); Enter in the amount box applies it as damage. The Left / Right arrows move the turn
/// and Ctrl+Z takes back a change, from anywhere in the window (a click on a row's button leaves no focus), unless a box,
/// list or choice has the keyboard; the combatant whose turn it is is brought into view when the turn moves; a double click
/// on a player edits it.
/// </summary>
internal sealed partial class InitiativeManagerView : UserControl
{
    private InitiativeManagerViewModel? _page;
    private bool _isPointerDown;
    private (TextBox Box, string Text)? _waitingCommit;

    public InitiativeManagerView()
    {
        InitializeComponent();
        CombatantList.AddHandler(KeyDownEvent, OnFieldKeyDown, RoutingStrategies.Tunnel);
        CombatantList.AddHandler(LostFocusEvent, (_, e) => CommitOrWait(e.Source as TextBox), RoutingStrategies.Bubble);
        ListKeys.Attach(PlayerList, () => _page?.OpenPlayerCommand, () => null);
    }

    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is { } window)
        {
            window.AddHandler(KeyDownEvent, OnPageKeyDown, RoutingStrategies.Bubble);
            window.AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            window.AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        }
    }

    protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is { } window)
        {
            window.RemoveHandler(KeyDownEvent, OnPageKeyDown);
            window.RemoveHandler(PointerPressedEvent, OnPointerPressed);
            window.RemoveHandler(PointerReleasedEvent, OnPointerReleased);
        }

        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        Focus();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        _page?.PropertyChanged -= OnPageChanged;
        _page = DataContext as InitiativeManagerViewModel;
        _page?.PropertyChanged += OnPageChanged;
    }

    /// <summary>The arrows move the turn and Ctrl+Z takes back a change, unless the keyboard is in a box, a list or a choice.</summary>
    private void OnPageKeyDown(object? sender, KeyEventArgs e)
    {
        if (_page is null || e.Handled || IsTypingIn(TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement()))
        {
            return;
        }

        KeyModifiers undoModifier = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
        if (e.Key == Key.Z && e.KeyModifiers == undoModifier)
        {
            _page.UndoCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.KeyModifiers != KeyModifiers.None)
        {
            return;
        }
        else if (e.Key == Key.Right)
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
            Commit(box, box.Text ?? "");
        }

        // Back to the fight, so the arrows move the turn again.
        Focus();
        e.Handled = true;
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e) => _isPointerDown = true;

    /// <summary>After the click (the button pressed has run its command), the box it took the keyboard from is committed.</summary>
    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isPointerDown = false;
        if (_waitingCommit is { } waiting)
        {
            _waitingCommit = null;
            Commit(waiting.Box, waiting.Text);
        }
    }

    /// <summary>
    /// A box left by a mouse press waits for the release: the fight reordering at once would move the row under the
    /// pointer and lose the click (✕ or DMG on another row).
    /// </summary>
    private void CommitOrWait(TextBox? box)
    {
        if (box is null)
        {
            return;
        }

        // The text as it was left: the click may show the rows again before the release.
        if (_isPointerDown)
        {
            _waitingCommit = (box, box.Text ?? "");
        }
        else
        {
            Commit(box, box.Text ?? "");
        }
    }

    /// <summary>Gives a row's initiative or name typed to the page, then shows what was kept.</summary>
    private void Commit(TextBox box, string text)
    {
        if (_page is null || box is not { DataContext: CombatantRow row } || !box.Classes.Contains("combatField"))
        {
            return;
        }

        if (Equals(box.Tag, "initiative"))
        {
            _page.CommitInitiative(row, text);
            box.Text = row.InitiativeText;
        }
        else if (Equals(box.Tag, "name"))
        {
            _page.CommitName(row, text);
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
