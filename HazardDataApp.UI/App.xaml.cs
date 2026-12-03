using HazardDataApp.UI.Views;

namespace HazardDataApp.UI;

public partial class App : Application
{
    private readonly Func<LoginPage> createLoginPage;
    public App(Func<LoginPage> createLoginPage)
    {
        InitializeComponent();
        this.createLoginPage = createLoginPage;
    }

    // Create login after shared application resources have been initialized.
    protected override Window CreateWindow(IActivationState? activationState) => new(createLoginPage())
    {
        Title = "Hazards Data App"
    };
}
