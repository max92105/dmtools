using System.Windows.Input;

namespace DMTools.Presentation.Editing;

/// <summary>The commands of an <see cref="EditableList{TRow}"/>, without its row type (views cannot name a generic type).</summary>
public interface IEditableRows
{
    ICommand AddRowCommand { get; }

    /// <summary>Removes the row given as parameter.</summary>
    ICommand RemoveRowCommand { get; }

    ICommand MoveRowUpCommand { get; }

    ICommand MoveRowDownCommand { get; }
}
