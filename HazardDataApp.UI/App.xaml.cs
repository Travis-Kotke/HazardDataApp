using HazardDataApp.UI.Views;

namespace HazardDataApp.UI;

public partial class App : Application
{
    private readonly LoginPage loginPage;
    public App(LoginPage loginPage)
    {
        InitializeComponent();
        this.loginPage = loginPage;
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(loginPage)
    {
        Title = "Hazards Data App"
    };
}
