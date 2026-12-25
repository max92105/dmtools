using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DMTools.Presentation.Editing;

/// <summary>
/// A long text of an exportable entry (a feat's description, a trait's effect) and its formatting buttons: they work on
/// the selection of its box, which the view gives back here (<see cref="SelectionStart"/>, <see cref="SelectionEnd"/>).
/// </summary>
public sealed partial class FormattedText : ObservableObject
{
    public FormattedText() => Text = "";

    /// <summary>The text changed (typed, or by a button).</summary>
    public event EventHandler? TextChanged;

    /// <summary>Lines separated by "\n" (the app's multi-line boxes write it).</summary>
    [ObservableProperty]
    public partial string Text { get; set; }

    [ObservableProperty]
    public partial int SelectionStart { get; set; }

    [ObservableProperty]
    public partial int SelectionEnd { get; set; }

    partial void OnTextChanged(string value) => TextChanged?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ToggleBullets() => Apply(TextEdits.ToggleBullets(AsEdited()));

    [RelayCommand]
    private void InsertOptions() => Apply(TextEdits.InsertOptions(AsEdited()));

    [RelayCommand]
    private void InsertTable() => Apply(TextEdits.InsertTable(AsEdited()));

    [RelayCommand]
    private void AddNote() => Apply(TextEdits.AppendNote(AsEdited()));

    [RelayCommand]
    private void Italicize() => Apply(TextEdits.Italicize(AsEdited()));

    private EditedText AsEdited()
    {
        int start = Math.Min(SelectionStart, SelectionEnd);
        return new EditedText(Text, start, Math.Abs(SelectionEnd - SelectionStart));
    }

    private void Apply(EditedText edited)
    {
        Text = edited.Text;
        SelectionStart = edited.SelectionStart;
        SelectionEnd = edited.SelectionEnd;
    }
}
