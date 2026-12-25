using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using DMTools.Core.Books;
using DMTools.Domain.Classes;
using DMTools.Domain.Sources;
using DMTools.Presentation.Books;
using DMTools.Presentation.Editing;

namespace DMTools.Presentation.Classes;

/// <summary>The class or subclass as it will be saved, its checks and its preview.</summary>
public sealed partial class ClassEditorViewModel
{
    private const string PlaceholderName = "Name";

    /// <summary>The class shown in a subclass's preview when its class is not found.</summary>
    private static readonly CharacterClass UnknownClass = new() { Name = "Class" };

    private static string HitDieText(int hitDie) => hitDie > 0 ? "d" + hitDie.ToString(CultureInfo.InvariantCulture) : "";

    /// <summary>The number in what was typed ("d10" → 10); 0 when there is none.</summary>
    private static int ParseHitDie(string typed) =>
        FirstNumber().Match(typed) is { Success: true } number && int.TryParse(number.Value, CultureInfo.InvariantCulture, out int faces) ? faces : 0;

    private static string Trimmed(string text) => text.Trim();

    /// <summary>Every field as typed: differing from the one taken at loading means unsaved changes.</summary>
    private string Snapshot() => Copies.TextOf(new
    {
        EntryName,
        ShortName,
        Source,
        HitDie,
        SubclassTitle,
        SavingThrows,
        ArmorProficiencies,
        WeaponProficiencies,
        ToolProficiencies,
        Skills,
        SpellcastingAbility,
        CasterProgression,
        StartingEquipment = StartingEquipment.Text,
        Multiclassing = Multiclassing.Text,
        ClassId = SelectedClass?.Id,
        Description = Description.Text,
        Columns = ColumnsAsTyped(),
        Features = FeaturesAsTyped(),
    });

    private string ColumnsAsTyped() => Copies.TextOf(Table.ToColumns(trim: false));

    private string FeaturesAsTyped() => Copies.TextOf(Features.Select(row => row.AsTyped()).ToList());

    /// <summary>
    /// The class as it will be saved: each field changed since it was loaded is trimmed, an untouched one stays as it was
    /// (the migrations still see an imported class as theirs); an empty source is "Homebrew"; the table and the features
    /// as typed when they changed.
    /// </summary>
    private CharacterClass ClassAsSaved()
    {
        CharacterClass loaded = _loadedClass;
        CharacterClass saved = Copies.Of(loaded);
        saved.Name = EntryTidying.IfChanged(EntryName, loaded.Name, Trimmed);
        saved.Source = SourceAsSaved(loaded.Source);
        saved.HitDie = HitDie == HitDieText(loaded.HitDie) ? loaded.HitDie : ParseHitDie(HitDie);
        saved.SubclassTitle = EntryTidying.IfChanged(SubclassTitle, loaded.SubclassTitle, Trimmed);
        saved.SavingThrows = EntryTidying.IfChanged(SavingThrows, loaded.SavingThrows, Trimmed);
        saved.ArmorProficiencies = EntryTidying.IfChanged(ArmorProficiencies, loaded.ArmorProficiencies, Trimmed);
        saved.WeaponProficiencies = EntryTidying.IfChanged(WeaponProficiencies, loaded.WeaponProficiencies, Trimmed);
        saved.ToolProficiencies = EntryTidying.IfChanged(ToolProficiencies, loaded.ToolProficiencies, Trimmed);
        saved.Skills = EntryTidying.IfChanged(Skills, loaded.Skills, Trimmed);
        saved.SpellcastingAbility = EntryTidying.IfChanged(SpellcastingAbility, loaded.SpellcastingAbility, Trimmed);
        saved.CasterProgression = EntryTidying.IfChanged(CasterProgression, loaded.CasterProgression, Trimmed);
        saved.StartingEquipment = EntryTidying.IfChanged(StartingEquipment.Text, loaded.StartingEquipment, Trimmed);
        saved.Multiclassing = EntryTidying.IfChanged(Multiclassing.Text, loaded.Multiclassing, Trimmed);
        saved.Description = EntryTidying.IfChanged(Description.Text, loaded.Description, Trimmed);
        (saved.Columns, saved.Features) = TableAndFeaturesAsSaved(loaded.Columns, loaded.Features);
        return saved;
    }

    /// <summary>The subclass as it will be saved (as <see cref="ClassAsSaved"/>); a short name left empty is the name.</summary>
    private Subclass SubclassAsSaved()
    {
        Subclass loaded = _loadedSubclass;
        Subclass saved = Copies.Of(loaded);
        saved.ClassId = SelectedClass?.Id ?? loaded.ClassId;
        saved.Name = EntryTidying.IfChanged(EntryName, loaded.Name, Trimmed);
        saved.ShortName = EntryTidying.IfChanged(ShortName, loaded.ShortName, Trimmed);
        if (saved.ShortName.Length == 0 && (IsNew || ShortName != loaded.ShortName))
        {
            saved.ShortName = saved.Name;
        }

        saved.Source = SourceAsSaved(loaded.Source);
        saved.SpellcastingAbility = EntryTidying.IfChanged(SpellcastingAbility, loaded.SpellcastingAbility, Trimmed);
        saved.CasterProgression = EntryTidying.IfChanged(CasterProgression, loaded.CasterProgression, Trimmed);
        saved.Description = EntryTidying.IfChanged(Description.Text, loaded.Description, Trimmed);
        (saved.Columns, saved.Features) = TableAndFeaturesAsSaved(loaded.Columns, loaded.Features);
        return saved;
    }

    /// <summary>The table and the features as typed when they changed (names and values trimmed); as loaded otherwise.</summary>
    private (IReadOnlyList<ClassTableColumn> Columns, IReadOnlyList<ClassFeature> Features) TableAndFeaturesAsSaved(
        IReadOnlyList<ClassTableColumn> loadedColumns, IReadOnlyList<ClassFeature> loadedFeatures) =>
        (ColumnsAsTyped() == _loadedColumns ? loadedColumns : Table.ToColumns(trim: true),
            FeaturesAsTyped() == _loadedFeatures ? loadedFeatures : [.. Features.Select(row => row.ToFeature())]);

    private string SourceAsSaved(string loaded) =>
        EntryTidying.IfChanged(Source, loaded, Trimmed) is { Length: > 0 } source ? source : SourceKinds.Homebrew;

    private void Refresh()
    {
        IsDirty = _isUnsavedCopy || Snapshot() != _loadedSnapshot;
        RefreshChecks();
        SaveCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Title));
    }

    /// <summary>A name and, for a subclass, a class are needed; the wording hints of the description and of the feature shown.</summary>
    private void RefreshChecks()
    {
        List<string> blocking = [];
        if (EntryName.Trim().Length == 0)
        {
            blocking.Add(IsSubclass ? NoSubclassName : NoClassName);
        }

        if (IsSubclass && SelectedClass is null)
        {
            blocking.Add(NoClassChosen);
        }

        List<string> hints = [.. new[] { Description, StartingEquipment, Multiclassing }.SelectMany(text => StyleHints.Check(text.Text))];
        if (SelectedTab == FeaturesTab && SelectedFeature is { } feature)
        {
            hints.AddRange(StyleHints.Check(feature.Description.Text).Select(hint => feature.Name.Trim() + ": " + hint));
        }

        Checks = new PrintChecks(blocking, Asked: [], Shown: [.. hints.Distinct()]);
    }

    /// <summary>The part of the open tab as the PDF prints it: the general part, the table, or the feature selected.</summary>
    private string DrawPreview()
    {
        IReadOnlyList<string> blocks = SelectedTab switch
        {
            FeaturesTab => SelectedFeature is { } feature
                ? ClassBook.FeaturePreviewBlocks(feature.ToFeature(), IsSubclass)
                : [Hint("Select a feature to see it as the PDF prints it.")],
            TableTab when !IsSubclass => [ClassBook.ClassTableBlock(PreviewClass())],
            _ => IsSubclass ? ClassBook.SubclassPreviewBlocks(ParentClass(), PreviewSubclass()) : ClassBook.ClassPreviewBlocks(PreviewClass()),
        };
        return BookDocument.PreviewPage(blocks);
    }

    private static string Hint(string text) => "<p><em>" + WebUtility.HtmlEncode(text) + "</em></p>";

    private CharacterClass PreviewClass()
    {
        CharacterClass characterClass = ClassAsSaved();
        characterClass.Name = characterClass.Name.Length > 0 ? characterClass.Name : PlaceholderName;
        return characterClass;
    }

    private Subclass PreviewSubclass()
    {
        Subclass subclass = SubclassAsSaved();
        subclass.Name = subclass.Name.Length > 0 ? subclass.Name : PlaceholderName;
        return subclass;
    }

    /// <summary>The class the subclass is given to (its table says "Fighter Level").</summary>
    private CharacterClass ParentClass() => _parentClasses.FirstOrDefault(found => found.Id == SelectedClass?.Id) ?? UnknownClass;

    [GeneratedRegex(@"\d+")]
    private static partial Regex FirstNumber();
}
