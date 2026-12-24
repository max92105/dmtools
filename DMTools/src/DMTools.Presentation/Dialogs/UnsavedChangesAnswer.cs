namespace DMTools.Presentation.Dialogs;

/// <summary>What to do with unsaved changes.</summary>
public enum UnsavedChangesAnswer
{
    /// <summary>Stay on the page; nothing is lost.</summary>
    Stay,

    /// <summary>Save, then go on.</summary>
    Save,

    /// <summary>Go on without saving: the changes are lost.</summary>
    Discard,
}
