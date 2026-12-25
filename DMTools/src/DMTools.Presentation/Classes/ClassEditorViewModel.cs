using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Persistence;
using DMTools.Domain.Classes;
using DMTools.Domain.Sources;
using DMTools.Presentation.Books;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Editing;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Classes;

/// <summary>
/// The editor of a class or a subclass: general information, the class table (columns of 20 levels, spell slots) and the
/// features by level, with the description's buttons and guide, a live preview of the part of the open tab as the PDF
/// prints it, wording hints, the tidying of what was changed, and the leave guard.
/// </summary>
public sealed partial class ClassEditorViewModel : PageViewModel, INavigationGuard, IDisposable
{
    public const string NoClassName = "Give the class a name.";
    public const string NoSubclassName = "Give the subclass a name.";
    public const string NoClassChosen = "Choose the class this subclass belongs to.";
    public const string NewFeatureName = "New feature";

    /// <summary>The hit die of a new class (as in DM Tools 1.x).</summary>
    public const int NewClassHitDie = 8;

    private static readonly string[] TypedFields =
    [
        nameof(EntryName), nameof(ShortName), nameof(Source), nameof(HitDie), nameof(SubclassTitle), nameof(SavingThrows),
        nameof(ArmorProficiencies), nameof(WeaponProficiencies), nameof(ToolProficiencies), nameof(Skills),
        nameof(SpellcastingAbility), nameof(CasterProgression), nameof(StartingEquipment), nameof(Multiclassing), nameof(SelectedClass),
    ];

    private readonly ICharacterClassRepository _classes;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private CharacterClass _loadedClass = new();
    private Subclass _loadedSubclass = new();
    private string _newTitle = "";
    private Action<Guid, Guid?>? _onSaved;
    private bool _loading = true;

    /// <summary>A copy not saved yet: a change to save even before anything is typed.</summary>
    private bool _isUnsavedCopy;

    /// <summary>The class a homebrew copy of a class was made from: its subclasses are offered at the first save.</summary>
    private CharacterClass? _copiedFrom;

    /// <summary>What the editor showed when it was loaded: differing from it means unsaved changes.</summary>
    private string _loadedSnapshot = "";

    /// <summary>The table and the features as loaded, written out: unchanged, they are saved as they were.</summary>
    private string _loadedColumns = "";
    private string _loadedFeatures = "";

    /// <summary>The classes a subclass can be given to.</summary>
    private IReadOnlyList<CharacterClass> _parentClasses = [];

    public ClassEditorViewModel(ICharacterClassRepository classes, IDialogService dialogs, INoticeService notices, TimeProvider time)
    {
        _classes = classes;
        _dialogs = dialogs;
        _notices = notices;
        Preview = new LivePreview(time, DrawPreview);
        Table = new ClassTableEditor(dialogs);
        Table.Changed += (_, _) => OnEdited();
        Description.TextChanged += (_, _) => OnEdited();
        EntryName = ShortName = Source = HitDie = SubclassTitle = SavingThrows = ArmorProficiencies = WeaponProficiencies = "";
        ToolProficiencies = Skills = SpellcastingAbility = CasterProgression = StartingEquipment = Multiclassing = "";
        ClassChoices = [];
        SourceChoices = [SourceKinds.Homebrew];
        Checks = PrintChecks.None;
        _loading = false;
    }

    public override string Title => IsNew ? _newTitle : EntryName.Trim() is { Length: > 0 } name ? name : IsSubclass ? "Subclass" : "Class";

    /// <summary>Opens a class.</summary>
    /// <param name="characterClass">The class (the editor changes a copy).</param>
    /// <param name="onSaved">Told the class's id after each save (the page selects it).</param>
    public void Open(CharacterClass characterClass, Action<Guid, Guid?>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        LoadClass(Copies.Of(characterClass), isNew: false, onSaved);
    }

    /// <summary>Opens a subclass.</summary>
    /// <param name="subclass">The subclass (the editor changes a copy).</param>
    /// <param name="onSaved">Told its class's and its own id after each save (the page selects them).</param>
    public void Open(Subclass subclass, Action<Guid, Guid?>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(subclass);
        LoadSubclass(Copies.Of(subclass), isNew: false, onSaved);
    }

    /// <summary>Starts a new homebrew class (d8 hit die).</summary>
    public void StartNewClass(Action<Guid, Guid?>? onSaved = null)
    {
        _newTitle = "New Class";
        LoadClass(new CharacterClass { Source = SourceKinds.Homebrew, HitDie = NewClassHitDie }, isNew: true, onSaved);
    }

    /// <summary>Starts a new homebrew subclass of a class.</summary>
    public void StartNewSubclass(Guid classId, Action<Guid, Guid?>? onSaved = null)
    {
        _newTitle = "New Subclass";
        LoadSubclass(new Subclass { ClassId = classId, Source = SourceKinds.Homebrew }, isNew: true, onSaved);
    }

    /// <summary>Starts a new homebrew class filled from another one; its first save offers to copy the other's subclasses.</summary>
    public void StartHomebrewCopyOf(CharacterClass characterClass, Action<Guid, Guid?>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        CharacterClass copy = Copies.Of(characterClass);
        copy.Id = Guid.NewGuid();
        copy.Source = SourceKinds.Homebrew;
        _newTitle = $"New Homebrew Class (from {characterClass.Name})";
        _copiedFrom = characterClass;
        LoadClass(copy, isNew: true, onSaved, isUnsavedCopy: true);
    }

    /// <summary>Starts a new homebrew subclass filled from another one, of the same class.</summary>
    public void StartHomebrewCopyOf(Subclass subclass, Action<Guid, Guid?>? onSaved = null)
    {
        ArgumentNullException.ThrowIfNull(subclass);
        Subclass copy = Copies.Of(subclass);
        copy.Id = Guid.NewGuid();
        copy.Source = SourceKinds.Homebrew;
        _newTitle = $"New Homebrew Subclass (from {subclass.Name})";
        LoadSubclass(copy, isNew: true, onSaved, isUnsavedCopy: true);
    }

    public Task<bool> CanLeaveAsync() => UnsavedChanges.CanLeaveAsync(_dialogs, Title, IsDirty, Checks.Blocking, SaveNowAsync);

    public void Dispose() => Preview.Dispose();

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is { } name && TypedFields.Contains(name))
        {
            OnEdited();
        }
        else if (e.PropertyName is nameof(SelectedTab) or nameof(SelectedFeature))
        {
            RefreshChecks();
            Preview.DrawSoon();
        }
    }

    private bool CanSave() => IsDirty && Checks.Blocking.Count == 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync() => await SaveNowAsync();

    [RelayCommand]
    private void ToggleGuide() => IsGuideVisible = !IsGuideVisible;

    /// <summary>A new feature at the level of the one selected (1st when none is), selected.</summary>
    [RelayCommand]
    private void AddFeature()
    {
        FeatureRow row = Watched(new FeatureRow(new ClassFeature { Level = SelectedFeature?.Level ?? 1, Name = NewFeatureName }));
        Features.Add(row);
        SortFeatures();
        SelectedFeature = row;
        OnEdited();
    }

    private bool HasFeature() => SelectedFeature is not null;

    /// <summary>Deletes the selected feature; the next one (or the last) is selected.</summary>
    [RelayCommand(CanExecute = nameof(HasFeature))]
    private void DeleteFeature()
    {
        int index = Features.IndexOf(SelectedFeature!);
        Features.RemoveAt(index);
        SelectedFeature = Features.Count == 0 ? null : Features[Math.Min(index, Features.Count - 1)];
        OnEdited();
    }

    partial void OnSelectedFeatureChanged(FeatureRow? value) => DeleteFeatureCommand.NotifyCanExecuteChanged();

    private void OnEdited()
    {
        if (!_loading)
        {
            Refresh();
            Preview.DrawSoon();
        }
    }

    private FeatureRow Watched(FeatureRow row)
    {
        row.Changed += (_, _) => OnEdited();
        row.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FeatureRow.Level))
            {
                SortFeatures();
            }
        };
        return row;
    }

    /// <summary>Keeps the list in level order; the features of a level keep their order.</summary>
    private void SortFeatures()
    {
        List<FeatureRow> sorted = [.. Features.Select((row, index) => (row, index)).OrderBy(item => item.row.Level).ThenBy(item => item.index).Select(item => item.row)];
        FeatureRow? selected = SelectedFeature;
        for (int index = 0; index < sorted.Count; index++)
        {
            int current = Features.IndexOf(sorted[index]);
            if (current != index)
            {
                Features.Move(current, index);
            }
        }

        SelectedFeature = selected;
    }

    private void LoadClass(CharacterClass characterClass, bool isNew, Action<Guid, Guid?>? onSaved, bool isUnsavedCopy = false)
    {
        _loadedClass = characterClass;
        Load(isSubclass: false, isNew, onSaved, isUnsavedCopy, () =>
        {
            EntryName = characterClass.Name;
            Source = characterClass.Source;
            HitDie = HitDieText(characterClass.HitDie);
            SubclassTitle = characterClass.SubclassTitle;
            SavingThrows = characterClass.SavingThrows;
            ArmorProficiencies = characterClass.ArmorProficiencies;
            WeaponProficiencies = characterClass.WeaponProficiencies;
            ToolProficiencies = characterClass.ToolProficiencies;
            Skills = characterClass.Skills;
            SpellcastingAbility = characterClass.SpellcastingAbility;
            CasterProgression = characterClass.CasterProgression;
            StartingEquipment = characterClass.StartingEquipment;
            Multiclassing = characterClass.Multiclassing;
            Description.Text = characterClass.Description;
            LoadTableAndFeatures(characterClass.Columns, characterClass.Features);
        });
    }

    private void LoadSubclass(Subclass subclass, bool isNew, Action<Guid, Guid?>? onSaved, bool isUnsavedCopy = false)
    {
        _loadedSubclass = subclass;
        Load(isSubclass: true, isNew, onSaved, isUnsavedCopy, () =>
        {
            _parentClasses = _classes.GetClasses();
            ClassChoices = [.. _parentClasses.Select(ClassOption.Of)];
            SelectedClass = ClassChoices.FirstOrDefault(choice => choice.Id == subclass.ClassId) ?? (ClassChoices.Count > 0 ? ClassChoices[0] : null);
            EntryName = subclass.Name;
            ShortName = subclass.ShortName;
            Source = subclass.Source;
            SpellcastingAbility = subclass.SpellcastingAbility;
            CasterProgression = subclass.CasterProgression;
            Description.Text = subclass.Description;
            LoadTableAndFeatures(subclass.Columns, subclass.Features);
        });
    }

    private void Load(bool isSubclass, bool isNew, Action<Guid, Guid?>? onSaved, bool isUnsavedCopy, Action setFields)
    {
        _onSaved = onSaved;
        _isUnsavedCopy = isUnsavedCopy;
        _loading = true;
        try
        {
            IsSubclass = isSubclass;
            IsNew = isNew;
            // The choices before the source: an editable box given a new list could change the text it shows.
            SourceChoices = SourcesOfAll();
            setFields();
        }
        finally
        {
            _loading = false;
        }

        _loadedSnapshot = Snapshot();
        _loadedColumns = ColumnsAsTyped();
        _loadedFeatures = FeaturesAsTyped();
        OnPropertyChanged(nameof(TableTabTitle));
        Refresh();
        Preview.DrawNow();
    }

    private void LoadTableAndFeatures(IEnumerable<ClassTableColumn> columns, IEnumerable<ClassFeature> features)
    {
        Table.Load(columns);
        Features.Clear();
        foreach (ClassFeature feature in features)
        {
            Features.Add(Watched(new FeatureRow(feature)));
        }

        SortFeatures();
        SelectedFeature = Features.FirstOrDefault();
    }

    private IReadOnlyList<string> SourcesOfAll() =>
    [
        .. _classes.GetClasses().Select(found => found.Source)
            .Concat(_classes.GetSubclasses().Select(found => found.Source))
            .Append(SourceKinds.Homebrew)
            .Where(source => source.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary>Saves; the first save of a homebrew copy of a class offers to copy the other class's subclasses.</summary>
    /// <returns>Whether it was saved (always: nothing is asked before a class is saved).</returns>
    private async Task<bool> SaveNowAsync()
    {
        if (IsSubclass)
        {
            Subclass subclass = SubclassAsSaved();
            _classes.SaveSubclass(subclass);
            _onSaved?.Invoke(subclass.ClassId, subclass.Id);
            _notices.Show(subclass.Name + " saved.");
            LoadSubclass(subclass, isNew: false, _onSaved);
            return true;
        }

        CharacterClass characterClass = ClassAsSaved();
        _classes.SaveClass(characterClass);
        await OfferToCopySubclassesAsync(characterClass);
        _onSaved?.Invoke(characterClass.Id, null);
        _notices.Show(characterClass.Name + " saved.");
        LoadClass(characterClass, isNew: false, _onSaved);
        return true;
    }

    private async Task OfferToCopySubclassesAsync(CharacterClass copy)
    {
        if (_copiedFrom is not { } original)
        {
            return;
        }

        _copiedFrom = null;
        List<Subclass> subclasses = [.. _classes.GetSubclasses().Where(subclass => subclass.ClassId == original.Id)];
        string count = subclasses.Count == 1 ? "subclass" : $"{subclasses.Count} subclasses";
        if (subclasses.Count == 0
            || !await _dialogs.ConfirmAsync("Copy class", $"Also copy the {count} of {original.Name} to {copy.Name}?", "Copy"))
        {
            return;
        }

        // Each keeps its own source: a book's subclass stays the book's.
        foreach (Subclass subclass in subclasses)
        {
            Subclass copied = Copies.Of(subclass);
            copied.Id = Guid.NewGuid();
            copied.ClassId = copy.Id;
            _classes.SaveSubclass(copied);
        }
    }
}
