using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.HouseRules;
using DMTools.Core.Persistence;
using DMTools.Domain.HouseRules;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.HouseRules;

/// <summary>
/// The editor of a house rule: its title and text with a live preview, the guide to the text's two rules, buttons that
/// write a heading or a table, warnings that do not stop a save (an uneven table), and the question before unsaved
/// changes are lost.
/// </summary>
public sealed partial class HouseRuleEditorViewModel : PageViewModel, INavigationGuard
{
    public const string NoTitle = "Give the rule a title.";

    /// <summary>The syntax of a rule's text, shown beside it.</summary>
    public static readonly IReadOnlyList<string> Guide =
    [
        "A line starting with ## is a heading.",
        "Lines holding | make a table; its first line is the header.",
        "Each other line is a paragraph; an empty line only makes space.",
        "A line of dashes under a header (|---|---|) is skipped.",
    ];

    private const string HeadingExample = "## Heading";
    private const string TableExample = "Column | Column\nValue | Value";

    private readonly IHouseRuleRepository _rules;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private HouseRule _loaded = new();
    private Action<Guid>? _onSaved;
    private (string Title, string Content) _saved = ("", "");
    private readonly bool _isConstructed;

    public HouseRuleEditorViewModel(IHouseRuleRepository rules, IDialogService dialogs, INoticeService notices)
    {
        _rules = rules;
        _dialogs = dialogs;
        _notices = notices;
        RuleTitle = "";
        Content = "";
        Blocks = [];
        Warnings = [];
        Problems = [];
        _isConstructed = true;
    }

    public override string Title => IsNew && RuleTitle.Trim().Length == 0 ? "New House Rule" : RuleTitle.Trim();

    [ObservableProperty]
    public partial string RuleTitle { get; set; }

    [ObservableProperty]
    public partial string Content { get; set; }

    /// <summary>The text as it shows: the live preview.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<RuleBlock> Blocks { get; private set; }

    /// <summary>What may not show as meant; never stops a save.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Warnings { get; private set; }

    /// <summary>What stops a save.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> Problems { get; private set; }

    [ObservableProperty]
    public partial bool IsDirty { get; private set; }

    /// <summary>Not saved yet.</summary>
    [ObservableProperty]
    public partial bool IsNew { get; private set; }

    /// <summary>Opens a rule.</summary>
    /// <param name="rule">The rule to edit.</param>
    /// <param name="onSaved">Told the rule's id after each save (the list selects it).</param>
    public void Open(HouseRule rule, Action<Guid>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(rule);
        Load(rule, isNew: false, onSaved);
    }

    /// <summary>Starts a new rule (saved last in the order).</summary>
    public void StartNew(Action<Guid>? onSaved = null) => Load(new HouseRule(), isNew: true, onSaved);

    public async Task<bool> CanLeaveAsync()
    {
        if (!IsDirty)
        {
            return true;
        }

        switch (await _dialogs.AskAboutUnsavedChangesAsync(Title))
        {
            case UnsavedChangesAnswer.Discard:
                return true;
            case UnsavedChangesAnswer.Save when Problems.Count > 0:
                await _dialogs.ShowMessageAsync("Not saved", string.Join(Environment.NewLine, Problems));
                return false;
            case UnsavedChangesAnswer.Save:
                SaveNow();
                return true;
            default:
                return false;
        }
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_isConstructed && e.PropertyName is nameof(RuleTitle) or nameof(Content))
        {
            Refresh();
        }
    }

    private bool CanSave() => IsDirty && Problems.Count == 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => SaveNow();

    [RelayCommand]
    private void InsertHeading() => Append(HeadingExample);

    [RelayCommand]
    private void InsertTable() => Append(TableExample);

    // After a blank line: written right under a table, a new table would join it.
    private void Append(string block)
    {
        string text = Content.TrimEnd();
        Content = text.Length == 0 ? block : text + "\n\n" + block;
    }

    private void Load(HouseRule rule, bool isNew, Action<Guid>? onSaved)
    {
        // A copy: the list's own rule never changes under it.
        _loaded = new HouseRule { Id = rule.Id, Title = rule.Title, Content = rule.Content, SortOrder = rule.SortOrder };
        _onSaved = onSaved;
        _saved = (rule.Title, rule.Content);
        IsNew = isNew;
        RuleTitle = rule.Title;
        Content = rule.Content;
        Refresh();
    }

    private void SaveNow()
    {
        HouseRule rule = _loaded;
        rule.Title = RuleTitle.Trim();
        rule.Content = Content;
        if (IsNew)
        {
            IReadOnlyList<HouseRule> existing = _rules.GetAll();
            rule.SortOrder = existing.Count == 0 ? 0 : existing.Max(found => found.SortOrder) + 1;
        }

        _rules.Save(rule);
        _onSaved?.Invoke(rule.Id);
        _notices.Show(rule.Title + " saved.");
        Load(rule, isNew: false, _onSaved);
    }

    private void Refresh()
    {
        Blocks = RuleText.Parse(Content);
        Warnings = RuleText.Warnings(Content);
        Problems = RuleTitle.Trim().Length == 0 ? [NoTitle] : [];
        IsDirty = (RuleTitle.Trim(), Content) != (_saved.Title.Trim(), _saved.Content);
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Title));
    }
}
