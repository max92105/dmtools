using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Books;
using DMTools.Core.Persistence;
using DMTools.Domain.Classes;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Sources;

namespace DMTools.Presentation.Classes;

/// <summary>
/// Classes and subclasses, read like the rules (information, class table, features by level); created, edited, copied
/// as homebrew, deleted, and exported to PDF one class at a time or all together.
/// </summary>
public sealed partial class ClassesViewModel : PageViewModel, INavigationGuard
{
    public const string NoClassYet = "No class yet: + New Class creates one.";
    public const string NoClassMatches = "No class matches the search.";
    public const string ClassesFooter = "Part 1 | Classes";

    private readonly ICharacterClassRepository _classes;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private IReadOnlyList<CharacterClass> _allClasses = [];
    private IReadOnlyList<Subclass> _allSubclasses = [];
    private bool _isRefreshing;

    /// <summary>What to select when the page is shown again (what the editor saved).</summary>
    private (Guid ClassId, Guid? SubclassId)? _toSelect;

    public ClassesViewModel(ICharacterClassRepository classes, INavigationService navigation, IDialogService dialogs, INoticeService notices, BookPdfExport export)
    {
        _classes = classes;
        _navigation = navigation;
        _dialogs = dialogs;
        _notices = notices;
        Export = export;
        Export.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(BookPdfExport.IsRunning))
            {
                ExportPdfCommand.NotifyCanExecuteChanged();
                ExportAllPdfCommand.NotifyCanExecuteChanged();
            }
        };
        SourceFilter.Changed += (_, _) => Refresh(SelectedClass?.Id, SelectedSubclass?.Id);
        ClassList = [];
        Subclasses = [];
        Details = [];
        DetailsName = DetailsMeta = SubclassesLabel = EmptyMessage = "";
        SearchText = "";
    }

    public override string Title => "Classes";

    public BookPdfExport Export { get; }

    /// <summary>The kinds of classes and subclasses listed, and exported.</summary>
    public SourceFilter SourceFilter { get; } = new();

    /// <summary>Part of a class's or a subclass's name.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; }

    /// <summary>The classes the search and the source boxes keep.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<CharacterClass> ClassList { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NewSubclassCommand), nameof(EditCommand), nameof(EditClassCommand), nameof(CopyAsHomebrewCommand), nameof(DeleteCommand), nameof(DeleteClassCommand), nameof(ExportPdfCommand))]
    public partial CharacterClass? SelectedClass { get; set; }

    /// <summary>The selected class's subclasses the source boxes keep (while searching by subclass, the matching ones).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<Subclass> Subclasses { get; private set; }

    /// <summary>The subclass shown; null when the class is.</summary>
    [ObservableProperty]
    public partial Subclass? SelectedSubclass { get; set; }

    /// <summary>"PRIMAL PATHS (5)".</summary>
    [ObservableProperty]
    public partial string SubclassesLabel { get; private set; }

    /// <summary>The name of the class or subclass shown.</summary>
    [ObservableProperty]
    public partial string DetailsName { get; private set; }

    /// <summary>"PHB · d12 hit die · 5 primal paths".</summary>
    [ObservableProperty]
    public partial string DetailsMeta { get; private set; }

    /// <summary>What is shown of it: headings, fields, texts, the table, features (<see cref="ClassDetails"/>).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<object> Details { get; private set; }

    /// <summary>What the page says when no class is listed; empty when one is.</summary>
    [ObservableProperty]
    public partial string EmptyMessage { get; private set; }

    private string Search => SearchText.Trim();

    public override void OnShown()
    {
        bool isBackFromEditor = _toSelect is not null;
        (Guid ClassId, Guid? SubclassId) select = _toSelect ?? (SelectedClass?.Id ?? Guid.Empty, SelectedSubclass?.Id);
        _toSelect = null;
        _allClasses = _classes.GetClasses();
        _allSubclasses = _classes.GetSubclasses();
        // What the editor saved is shown, even when the search or the source boxes would hide it.
        if (isBackFromEditor && _allClasses.FirstOrDefault(found => found.Id == select.ClassId) is { } kept && !IsListed(kept, select.SubclassId))
        {
            ClearFilters();
        }

        Refresh(select.ClassId, select.SubclassId);
    }

    public Task<bool> CanLeaveAsync() => Export.CanLeaveAsync();

    partial void OnSearchTextChanged(string value) => Refresh(SelectedClass?.Id, null);

    partial void OnSelectedClassChanged(CharacterClass? value)
    {
        if (!_isRefreshing)
        {
            RefreshSubclasses(subclassId: null);
        }
    }

    partial void OnSelectedSubclassChanged(Subclass? value)
    {
        if (!_isRefreshing)
        {
            ShowSelection();
        }
    }

    /// <summary>Edits the class chosen in the classes list, even while one of its subclasses is shown (Enter in that list).</summary>
    [RelayCommand(CanExecute = nameof(HasClass))]
    private async Task EditClassAsync()
    {
        SelectedSubclass = null;
        await EditAsync();
    }

    /// <summary>Deletes the class chosen in the classes list, even while one of its subclasses is shown (Delete in that list).</summary>
    [RelayCommand(CanExecute = nameof(HasClass))]
    private async Task DeleteClassAsync()
    {
        SelectedSubclass = null;
        await DeleteAsync();
    }

    /// <summary>Shows the selected class again while one of its subclasses is shown (choosing the class again in the list).</summary>
    [RelayCommand]
    private void ShowClass() => SelectedSubclass = null;

    [RelayCommand]
    private async Task NewClassAsync() =>
        await _navigation.NavigateToAsync<ClassEditorViewModel>(editor => editor.StartNewClass(SelectAfterSave));

    private bool HasClass() => SelectedClass is not null;

    [RelayCommand(CanExecute = nameof(HasClass))]
    private async Task NewSubclassAsync()
    {
        Guid classId = SelectedClass!.Id;
        await _navigation.NavigateToAsync<ClassEditorViewModel>(editor => editor.StartNewSubclass(classId, SelectAfterSave));
    }

    [RelayCommand(CanExecute = nameof(HasClass))]
    private async Task EditAsync()
    {
        if (SelectedSubclass is { } subclass)
        {
            await _navigation.NavigateToAsync<ClassEditorViewModel>(editor => editor.Open(subclass, SelectAfterSave));
        }
        else
        {
            CharacterClass characterClass = SelectedClass!;
            await _navigation.NavigateToAsync<ClassEditorViewModel>(editor => editor.Open(characterClass, SelectAfterSave));
        }
    }

    [RelayCommand(CanExecute = nameof(HasClass))]
    private async Task CopyAsHomebrewAsync()
    {
        if (SelectedSubclass is { } subclass)
        {
            await _navigation.NavigateToAsync<ClassEditorViewModel>(editor => editor.StartHomebrewCopyOf(subclass, SelectAfterSave));
        }
        else
        {
            CharacterClass characterClass = SelectedClass!;
            await _navigation.NavigateToAsync<ClassEditorViewModel>(editor => editor.StartHomebrewCopyOf(characterClass, SelectAfterSave));
        }
    }

    [RelayCommand(CanExecute = nameof(HasClass))]
    private async Task DeleteAsync()
    {
        if (SelectedSubclass is { } subclass)
        {
            if (await _dialogs.ConfirmAsync("Delete subclass", $"Delete the subclass \"{subclass.Name}\"?", "Delete"))
            {
                _classes.DeleteSubclass(subclass.Id);
                _notices.Show(subclass.Name + " deleted.");
                OnShownAfterDelete(subclass.ClassId);
            }

            return;
        }

        CharacterClass characterClass = SelectedClass!;
        int count = _allSubclasses.Count(found => found.ClassId == characterClass.Id);
        string subclasses = count == 0 ? "" : $"{Environment.NewLine}{Environment.NewLine}Its {Counted(count, "subclass")} will be deleted too.";
        if (await _dialogs.ConfirmAsync("Delete class", $"Delete the class \"{characterClass.Name}\" ({characterClass.Source})?{subclasses}", "Delete"))
        {
            _classes.DeleteClass(characterClass.Id);
            _notices.Show(characterClass.Name + " deleted.");
            OnShownAfterDelete(Guid.Empty);
        }
    }

    private bool CanExportClass() => SelectedClass is not null && !Export.IsRunning;

    /// <summary>The class and the subclasses the source boxes show, laid out like the Player's Handbook.</summary>
    [RelayCommand(CanExecute = nameof(CanExportClass))]
    private async Task ExportPdfAsync()
    {
        ClassChapter chapter = ChapterOf(SelectedClass!);
        CharacterClass characterClass = chapter.Class;
        string subclasses = Counted(chapter.Subclasses.Count, ClassDetails.SubclassWord(characterClass));
        await Export.ExportAsync(new BookExportRequest(
            characterClass.Name,
            $"{characterClass.Name}: its lore, the class table and features, then its {subclasses} one after another "
                + $"({SourceFilter.Description}: the source boxes of the page choose which). The opening of the lore starts the "
                + "document; an introduction typed here comes before it instead.",
            (exporter, choice, path, cancellation) => exporter.ExportClassAsync(chapter, choice.Options, path, cancellation))
        {
            Footer = ClassesFooter,
            DoneNotice = _ => $"{characterClass.Name} and {subclasses} exported.",
        });
    }

    private bool CanExportAll() => !Export.IsRunning;

    /// <summary>Every class the source boxes show, each with its subclasses, in one PDF.</summary>
    [RelayCommand(CanExecute = nameof(CanExportAll))]
    private async Task ExportAllPdfAsync()
    {
        List<ClassChapter> chapters = [.. _allClasses.Where(found => SourceFilter.Shows(found.Source)).Select(ChapterOf)];
        if (chapters.Count == 0)
        {
            await _dialogs.ShowMessageAsync("Export to PDF", "No class matches the source boxes: tick at least one.");
            return;
        }

        string what = $"{Counted(chapters.Count, "class")} and their {Counted(chapters.Sum(chapter => chapter.Subclasses.Count), "subclass")}";
        await Export.ExportAsync(new BookExportRequest(
            "Classes",
            $"{what} ({SourceFilter.Description}: the source boxes of the page choose which), each class starting a new page: "
                + "its lore, table and features, then its subclasses. This is a long document: creating it takes a minute or two.",
            (exporter, choice, path, cancellation) => exporter.ExportAllClassesAsync(chapters, choice.Options, path, cancellation))
        {
            Footer = ClassesFooter,
            DoneNotice = _ => what + " exported.",
            ProgressMessage = "Creating the PDF of every class (a minute or two)…",
        });
    }

    /// <summary>"1 class", "3 classes", "2 primal paths".</summary>
    private static string Counted(int count, string word) =>
        count + " " + word + (count == 1 ? "" : word.EndsWith('s') ? "es" : "s");

    private void SelectAfterSave(Guid classId, Guid? subclassId) => _toSelect = (classId, subclassId);

    /// <summary>A class with the subclasses the source boxes show, in print order.</summary>
    private ClassChapter ChapterOf(CharacterClass characterClass) =>
        ClassChapter.InPrintOrder(characterClass, _allSubclasses.Where(subclass => SourceFilter.Shows(subclass.Source)));

    private void OnShownAfterDelete(Guid classId)
    {
        _allClasses = _classes.GetClasses();
        _allSubclasses = _classes.GetSubclasses();
        Refresh(classId, null);
    }

    private void ClearFilters()
    {
        _isRefreshing = true;
        try
        {
            SearchText = "";
            SourceFilter.ShowAll();
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private bool NameMatches(string name) => Search.Length == 0 || name.Contains(Search, StringComparison.OrdinalIgnoreCase);

    /// <summary>A class is listed when its name, or the name of one of its subclasses, matches the search.</summary>
    private bool IsListed(CharacterClass characterClass) =>
        SourceFilter.Shows(characterClass.Source)
        && (NameMatches(characterClass.Name) || SubclassesOf(characterClass).Any(subclass => NameMatches(subclass.Name)));

    private bool IsListed(CharacterClass characterClass, Guid? subclassId) =>
        IsListed(characterClass) && (subclassId is null || SubclassesShownOf(characterClass).Any(subclass => subclass.Id == subclassId));

    private IEnumerable<Subclass> SubclassesOf(CharacterClass characterClass) =>
        _allSubclasses.Where(subclass => subclass.ClassId == characterClass.Id && SourceFilter.Shows(subclass.Source));

    /// <summary>While searching, a class found through its subclasses lists only those.</summary>
    private IEnumerable<Subclass> SubclassesShownOf(CharacterClass characterClass) =>
        NameMatches(characterClass.Name) ? SubclassesOf(characterClass) : SubclassesOf(characterClass).Where(subclass => NameMatches(subclass.Name));

    private void Refresh(Guid? classId, Guid? subclassId)
    {
        if (_isRefreshing || SearchText is null)
        {
            return;
        }

        ClassList = [.. _allClasses.Where(IsListed)];
        EmptyMessage = ClassList.Count > 0 ? "" : _allClasses.Count == 0 ? NoClassYet : NoClassMatches;
        _isRefreshing = true;
        try
        {
            SelectedClass = ClassList.FirstOrDefault(found => found.Id == classId) ?? (ClassList.Count > 0 ? ClassList[0] : null);
        }
        finally
        {
            _isRefreshing = false;
        }

        RefreshSubclasses(subclassId);
    }

    private void RefreshSubclasses(Guid? subclassId)
    {
        CharacterClass? characterClass = SelectedClass;
        _isRefreshing = true;
        try
        {
            Subclasses = characterClass is null ? [] : [.. SubclassesShownOf(characterClass)];
            SelectedSubclass = Subclasses.FirstOrDefault(subclass => subclass.Id == subclassId);
        }
        finally
        {
            _isRefreshing = false;
        }

        SubclassesLabel = characterClass is null ? "SUBCLASSES"
            : (string.IsNullOrWhiteSpace(characterClass.SubclassTitle) ? "SUBCLASSES" : characterClass.SubclassTitle.Trim().ToUpperInvariant()) + $"  ({Subclasses.Count})";
        ShowSelection();
    }

    private void ShowSelection()
    {
        if (SelectedSubclass is { } subclass)
        {
            CharacterClass? owner = _allClasses.FirstOrDefault(found => found.Id == subclass.ClassId);
            (DetailsName, DetailsMeta, Details) = (subclass.Name, ClassDetails.MetaOf(subclass, owner), ClassDetails.Of(subclass));
        }
        else if (SelectedClass is { } characterClass)
        {
            int count = _allSubclasses.Count(found => found.ClassId == characterClass.Id);
            (DetailsName, DetailsMeta, Details) = (characterClass.Name, ClassDetails.MetaOf(characterClass, count), ClassDetails.Of(characterClass));
        }
        else
        {
            (DetailsName, DetailsMeta, Details) = ("", "", []);
        }

        EditCommand.NotifyCanExecuteChanged();
    }
}
