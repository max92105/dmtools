using System.ComponentModel;

namespace DMTools.Presentation.Dialogs;

/// <summary>
/// The view model of a form shown in a dialog (the book export's title and footer): the app finds its view, and adds
/// the accepting and cancelling buttons.
/// </summary>
public interface IDialogForm : INotifyPropertyChanged
{
    /// <summary>The dialog's title.</summary>
    string Title { get; }

    /// <summary>The accepting button ("Export PDF").</summary>
    string AcceptText { get; }

    /// <summary>Whether the form may be accepted as it is filled in now.</summary>
    bool CanAccept { get; }
}
