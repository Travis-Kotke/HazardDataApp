using HazardDataApp.BusinessLogic;
using HazardDataApp.BusinessLogic.Services;
using HazardDataApp.UI.Views;
using Microsoft.Maui.LifecycleEvents;

#if MAUI_DEVFLOW
using Microsoft.Maui.DevFlow.Agent;
#endif

namespace HazardDataApp.UI;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
#if WINDOWS
        // Unpackaged Windows previews also need the icon set on the native window.
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows =>
            windows.OnWindowCreated(window => window.AppWindow.SetIcon(
                Path.Combine(AppContext.BaseDirectory, "uwo_hazards.ico")))));
#endif
#if MAUI_DEVFLOW
        builder.AddMauiDevFlowAgent();
#endif
        // UI registers business services; Database and Supabase stay behind that boundary.
        builder.Services.AddHazardBusinessLogic();
        // Fresh pages per session prevent another login seeing the previous user's data.
        builder.Services.AddTransient<HomePage>();
        builder.Services.AddTransient<ArticlePage>();
        builder.Services.AddTransient<BuildingPage>();
        builder.Services.AddTransient<StatsPage>();
        builder.Services.AddTransient<AppShell>();
        builder.Services.AddSingleton<Func<AppShell>>(services => () => services.GetRequiredService<AppShell>());
        builder.Services.AddSingleton<Func<LoginPage>>(services => () => services.GetRequiredService<LoginPage>());
        builder.Services.AddTransient<LoginPage>();
        return builder.Build();
    }
}
