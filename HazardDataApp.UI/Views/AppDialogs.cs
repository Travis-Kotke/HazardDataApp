namespace HazardDataApp.UI.Views;

public static class AppDialogs
{
    private static readonly SemaphoreSlim dialogGate = new(1, 1);

    public static async Task AlertAsync(Page owner, string title, string message, string accept = "OK") =>
        await ShowAsync(owner, new AppDialogPage(title, message, accept));

    public static async Task<bool> ConfirmAsync(Page owner, string title, string message,
        string accept, string cancel, bool destructive = false) =>
        await ShowAsync(owner, new AppDialogPage(title, message, accept, cancel, destructive: destructive)) == accept;

    public static Task<string?> ChooseAsync(Page owner, string title, params string[] choices) =>
        ShowAsync(owner, new AppDialogPage(title, "", cancel: "Cancel", choices: choices));

    private static async Task<string?> ShowAsync(Page owner, AppDialogPage dialog)
    {
        await dialogGate.WaitAsync();
        try
        {
            await owner.Navigation.PushModalAsync(dialog, animated: false);
            return await dialog.Result;
        }
        finally { dialogGate.Release(); }
    }
}
