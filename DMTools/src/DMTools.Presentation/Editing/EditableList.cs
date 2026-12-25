using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DMTools.Presentation.Editing;

/// <summary>
/// A list an editor changes in place (armor classes, speeds, actions...): rows are added, removed and moved, and any
/// change, to the list or inside a row, is reported once through <see cref="Changed"/>.
/// </summary>
/// <typeparam name="TRow">A row, which reports changes to its fields.</typeparam>
public sealed partial class EditableList<TRow> : ObservableObject, IEditableRows
    where TRow : class, INotifyPropertyChanged
{
    private readonly Func<TRow> _createRow;

    /// <param name="createRow">Makes a new row for <see cref="AddCommand"/>.</param>
    public EditableList(Func<TRow> createRow)
    {
        _createRow = createRow;
        Rows.CollectionChanged += (_, _) => OnChanged();
    }

    /// <summary>The list changed: a row was added, removed or moved, or a field of a row changed.</summary>
    public event EventHandler? Changed;

    public ObservableCollection<TRow> Rows { get; } = [];

    object? IEditableRows.AddedRow => AddedRow;

    ICommand IEditableRows.AddRowCommand => AddCommand;

    ICommand IEditableRows.RemoveRowCommand => RemoveCommand;

    ICommand IEditableRows.MoveRowUpCommand => MoveUpCommand;

    ICommand IEditableRows.MoveRowDownCommand => MoveDownCommand;

    /// <summary>The row added last, so the view can move the focus to it.</summary>
    [ObservableProperty]
    public partial TRow? AddedRow { get; private set; }

    /// <summary>Replaces the rows, reporting one change.</summary>
    public void Load(IEnumerable<TRow> rows)
    {
        foreach (TRow row in Rows)
        {
            row.PropertyChanged -= OnRowChanged;
        }

        Rows.Clear();
        foreach (TRow row in rows)
        {
            Watch(row);
            Rows.Add(row);
        }
    }

    /// <summary>Adds the row at the end, as the added row.</summary>
    public void Append(TRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        Watch(row);
        Rows.Add(row);
        AddedRow = row;
    }

    [RelayCommand]
    private void Add() => Append(_createRow());

    [RelayCommand]
    private void Remove(TRow row)
    {
        row.PropertyChanged -= OnRowChanged;
        Rows.Remove(row);
    }

    [RelayCommand]
    private void MoveUp(TRow row) => Move(row, -1);

    [RelayCommand]
    private void MoveDown(TRow row) => Move(row, +1);

    private void Move(TRow row, int offset)
    {
        int from = Rows.IndexOf(row);
        int to = from + offset;
        if (from >= 0 && to >= 0 && to < Rows.Count)
        {
            Rows.Move(from, to);
        }
    }

    private void Watch(TRow row) => row.PropertyChanged += OnRowChanged;

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) => OnChanged();

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
