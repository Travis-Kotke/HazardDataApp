using HazardDataApp.BusinessLogic.Services;

namespace HazardDataApp.UI.Views;

public partial class LoginPage : ContentPage
{
    private readonly IAuthService authService;
    private readonly Func<AppShell> createShell;
    private bool busy;

    public LoginPage(IAuthService authService, Func<AppShell> createShell)
    {
        InitializeComponent();
        this.authService = authService;
        this.createShell = createShell;
    }

    private void OnEmailCompleted(object? sender, EventArgs e) => PasswordEntry.Focus();

    private async void OnSignInClicked(object? sender, EventArgs e)
    {
        if (busy) return;
        SetBusy(true);
        ErrorLabel.IsVisible = false;
        try
        {
            await authService.SignInAsync(EmailEntry.Text ?? "", PasswordEntry.Text ?? "");
            EmailEntry.Text = "";
            PasswordEntry.Text = "";
            // Replace the startup page rather than pushing it onto a back stack.
            // Shell opens its first declared tab, Home, using the authenticated client.
            if (Window is { } window)
                window.Page = createShell();
        }
        catch (Exception ex) when (ex is ArgumentException or UnauthorizedAccessException)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
        catch (Exception)
        {
            ErrorLabel.Text = "Couldn't sign in. Check your connection and try again.";
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            // Never save the password in settings, logs, or application storage.
            PasswordEntry.Text = "";
            SetBusy(false);
        }
    }

    private void SetBusy(bool value)
    {
        busy = value;
        EmailEntry.IsEnabled = !value;
        PasswordEntry.IsEnabled = !value;
        SignInButton.IsEnabled = !value;
        SignInButton.Text = value ? "Signing in..." : "Sign in";
        LoadingIndicator.IsVisible = value;
        LoadingIndicator.IsRunning = value;
    }
}
