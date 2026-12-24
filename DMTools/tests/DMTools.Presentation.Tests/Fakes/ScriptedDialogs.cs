using DMTools.Presentation.Dialogs;

namespace DMTools.Presentation.Tests.Fakes;

/// <summary>Dialogs answered by the test: the answers given in advance, and the questions asked.</summary>
internal sealed class ScriptedDialogs : IDialogService
{
    public Queue<bool> Confirmations { get; } = new();

    public Queue<UnsavedChangesAnswer> UnsavedChangesAnswers { get; } = new();

    public List<string> Asked { get; } = [];

    public Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        Asked.Add(message);
        return Task.FromResult(Confirmations.Dequeue());
    }

    public Task ShowMessageAsync(string title, string message)
    {
        Asked.Add(message);
        return Task.CompletedTask;
    }

    public Task<UnsavedChangesAnswer> AskAboutUnsavedChangesAsync(string subject)
    {
        Asked.Add(subject);
        return Task.FromResult(UnsavedChangesAnswers.Dequeue());
    }
}
