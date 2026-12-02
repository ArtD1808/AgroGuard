using AgroGuard.Mobile.Services;
using AgroGuard.Mobile.ViewModels;
using AgroGuard.Mobile.Views;
using Microsoft.Extensions.Logging;

namespace AgroGuard.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<AppState>();
        builder.Services.AddSingleton<ApiClient>();
        builder.Services.AddSingleton<AppShell>();

        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<OfflineViewModel>();
        builder.Services.AddTransient<DevicesViewModel>();
        builder.Services.AddTransient<HeatGuardViewModel>();
        builder.Services.AddTransient<AlertsViewModel>();
        builder.Services.AddTransient<HistoryViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<OfflinePage>();
        builder.Services.AddTransient<DevicesPage>();
        builder.Services.AddTransient<HeatGuardPage>();
        builder.Services.AddTransient<AlertsPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<SettingsPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
