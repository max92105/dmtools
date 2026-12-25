using CommunityToolkit.Mvvm.ComponentModel;

namespace DMTools.Presentation.Classes;

/// <summary>A value of a class table being edited: one column at one level ("2", "+2", "1d6", "—").</summary>
public sealed partial class TableCell : ObservableObject
{
    public TableCell(string value) => Value = value;

    [ObservableProperty]
    public partial string Value { get; set; }
}
