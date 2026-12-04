using AgroGuard.Mobile.Views;

namespace AgroGuard.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("offline", typeof(OfflinePage));
        Routing.RegisterRoute("heatguard", typeof(HeatGuardPage));
        Routing.RegisterRoute("settings", typeof(SettingsPage));
    }
}
