namespace uni_todolist.Services;

public sealed class MauiDialogService : IDialogService
{
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        Shell.Current.DisplayAlertAsync(title, message, accept, cancel);

    public Task AlertAsync(string title, string message, string cancel) =>
        Shell.Current.DisplayAlertAsync(title, message, cancel);
}
