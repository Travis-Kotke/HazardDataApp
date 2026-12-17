using HazardDataApp.UI.Views;
using HazardDataApp.BusinessLogic.Services;

namespace HazardDataApp.UI;

public partial class AppShell : Shell
{
    private readonly IAuthService authService;
    private readonly Func<LoginPage> createLoginPage;
    private bool signingOut;

    public AppShell(HomePage home, ArticlePage article, BuildingPage buildings, StatsPage stats,
        IAuthService authService, Func<LoginPage> createLoginPage)
    {
        InitializeComponent();
        this.authService = authService;
        this.createLoginPage = createLoginPage;
        HomeContent.Content = home;
        ArticleContent.Content = article;
        BuildingsContent.Content = buildings;
        StatsContent.Content = stats;
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        if (signingOut || Window is not { } window) return;
        signingOut = true;
        IsEnabled = false;
        LogoutItem.IsEnabled = false;
        try
        {
            await authService.SignOutAsync();
            // Replace the whole admin Shell so Back cannot reveal its loaded reports.
            window.Page = createLoginPage();
        }
        catch (Exception)
        {
            await AppDialogs.AlertAsync(this, "Couldn't log out", "Check your connection and try again.", "OK");
        }
        finally
        {
            signingOut = false;
            IsEnabled = true;
            LogoutItem.IsEnabled = true;
        }
    }
}
