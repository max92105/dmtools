using System.ComponentModel;
using System.Windows.Input;

namespace DMTools.Presentation.Editing;

/// <summary>The commands of an <see cref="EditableList{TRow}"/>, without its row type (views cannot name a generic type).</summary>
public interface IEditableRows : INotifyPropertyChanged
{
    /// <summary>The row added last (the view moves the focus to it).</summary>
    object? AddedRow { get; }

    ICommand AddRowCommand { get; }

    /// <summary>Removes the row given as parameter.</summary>
    ICommand RemoveRowCommand { get; }

    ICommand MoveRowUpCommand { get; }

    ICommand MoveRowDownCommand { get; }
}
