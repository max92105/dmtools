using DMTools.Presentation.Dialogs;

namespace DMTools.Presentation.Tests.Fakes;

/// <summary>Dialogs answered by the test: the answers given in advance, and the questions asked.</summary>
internal sealed class ScriptedDialogs : IDialogService
{
    public Queue<bool> Confirmations { get; } = new();

    /// <summary>Answers a confirmation when none was given in advance (it may change the world first).</summary>
    public Func<bool>? OnConfirm { get; set; }

    public Queue<UnsavedChangesAnswer> UnsavedChangesAnswers { get; } = new();

    /// <summary>How each form is filled in, in turn: change it and say whether it is accepted.</summary>
    public Queue<Func<IDialogForm, bool>> FormAnswers { get; } = new();

    /// <summary>The forms shown.</summary>
    public List<IDialogForm> Forms { get; } = [];

    public List<string> Asked { get; } = [];

    public Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        Asked.Add(message);
        return Task.FromResult(Confirmations.Count == 0 && OnConfirm is not null ? OnConfirm() : Confirmations.Dequeue());
    }

    public Task ShowMessageAsync(string title, string message)
    {
        Asked.Add(message);
        return Task.CompletedTask;
    }

    public Task<bool> ShowFormAsync(IDialogForm form)
    {
        Forms.Add(form);
        return Task.FromResult(FormAnswers.Dequeue()(form));
    }

    public Task<UnsavedChangesAnswer> AskAboutUnsavedChangesAsync(string subject)
    {
        Asked.Add(subject);
        return Task.FromResult(UnsavedChangesAnswers.Dequeue());
    }
}
