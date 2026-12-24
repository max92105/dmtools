using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.HouseRules;
using DMTools.Core.Persistence;
using DMTools.Domain.HouseRules;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;

namespace DMTools.Presentation.HouseRules;

/// <summary>House Rules: the table's own rules, searched, shown, edited, deleted and put in order.</summary>
public sealed partial class HouseRulesViewModel : PageViewModel
{
    private readonly IHouseRuleRepository _rules;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private readonly IClipboardService _clipboard;
    private IReadOnlyList<HouseRule> _allRules = [];

    /// <summary>The rule to select when the page is shown again (the one the editor saved).</summary>
    private Guid? _ruleToSelect;

    public HouseRulesViewModel(
        IHouseRuleRepository rules,
        INavigationService navigation,
        IDialogService dialogs,
        INoticeService notices,
        IClipboardService clipboard)
    {
        _rules = rules;
        _navigation = navigation;
        _dialogs = dialogs;
        _notices = notices;
        _clipboard = clipboard;
        SearchText = "";
        Rules = [];
        SelectedBlocks = [];
    }

    public override string Title => "House Rules";

    /// <summary>Part of a title or a text; empty shows every rule.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand), nameof(MoveDownCommand))]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<HouseRule> Rules { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeleteCommand), nameof(MoveUpCommand), nameof(MoveDownCommand), nameof(CopyTextCommand))]
    public partial HouseRule? SelectedRule { get; set; }

    /// <summary>The selected rule's text, as headings, paragraphs and tables.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<RuleBlock> SelectedBlocks { get; private set; }

    public override void OnShown()
    {
        Guid? keep = _ruleToSelect ?? SelectedRule?.Id;
        _ruleToSelect = null;
        _allRules = _rules.GetAll();
        if (keep is { } id && !Matches(_allRules.FirstOrDefault(rule => rule.Id == id)))
        {
            SearchText = "";
        }

        Filter(keep);
    }

    partial void OnSearchTextChanged(string value) => Filter(SelectedRule?.Id);

    partial void OnSelectedRuleChanged(HouseRule? value) => SelectedBlocks = value is null ? [] : RuleText.Parse(value.Content);

    [RelayCommand]
    private async Task NewRuleAsync() =>
        await _navigation.NavigateToAsync<HouseRuleEditorViewModel>(editor => editor.StartNew(SelectAfterSave));

    private bool HasSelection() => SelectedRule is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task EditAsync()
    {
        HouseRule rule = SelectedRule!;
        await _navigation.NavigateToAsync<HouseRuleEditorViewModel>(editor => editor.Open(rule, SelectAfterSave));
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteAsync()
    {
        HouseRule rule = SelectedRule!;
        if (!await _dialogs.ConfirmAsync("Delete house rule", $"Delete the house rule \"{rule.Title}\"?", "Delete"))
        {
            return;
        }

        _rules.Delete(rule.Id);
        _notices.Show(rule.Title + " deleted.");
        SelectedRule = null;
        OnShown();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task CopyTextAsync() =>
        _notices.Show(await _clipboard.CopyTextAsync(SelectedRule!.Content) ? "Text copied." : "The system gave no clipboard.");

    // Moving needs the whole list in sight: with a search, a rule would swap places with one that is hidden.
    private bool CanMoveUp() => SearchText.Length == 0 && SelectedRule is { } rule && IndexOf(rule) > 0;

    private bool CanMoveDown() => SearchText.Length == 0 && SelectedRule is { } rule && IndexOf(rule) < _allRules.Count - 1;

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => Move(-1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => Move(+1);

    private void Move(int offset)
    {
        HouseRule rule = SelectedRule!;
        List<HouseRule> ordered = [.. _allRules];
        int from = ordered.FindIndex(found => found.Id == rule.Id);
        ordered.RemoveAt(from);
        ordered.Insert(from + offset, rule);
        _rules.SaveOrder(ordered);
        OnShown();
    }

    private void SelectAfterSave(Guid ruleId) => _ruleToSelect = ruleId;

    private int IndexOf(HouseRule rule) => _allRules.ToList().FindIndex(found => found.Id == rule.Id);

    private bool Matches(HouseRule? rule) =>
        rule is not null && (SearchText.Trim().Length == 0
            || rule.Title.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase)
            || rule.Content.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase));

    private void Filter(Guid? select)
    {
        Rules = [.. _allRules.Where(Matches)];
        SelectedRule = Rules.FirstOrDefault(rule => rule.Id == select) ?? (Rules.Count > 0 ? Rules[0] : null);
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }
}
