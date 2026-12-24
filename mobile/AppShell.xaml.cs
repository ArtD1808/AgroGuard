using AgroGuard.Mobile.Services;
using AgroGuard.Mobile.ViewModels;
using AgroGuard.Mobile.Views;

namespace AgroGuard.Mobile;

public partial class AppShell : Shell
{
    private readonly ApiClient _api;
    private readonly AppState _state;
    private readonly IDispatcherTimer _timer;
    private bool _polling;
    private bool _offline;
    private bool _hasAlerts;
    private Label? _banner;

    public AppShell(ApiClient api, AppState state)
    {
        InitializeComponent();
        _api = api;
        _state = state;
        Routing.RegisterRoute("offline", typeof(OfflinePage));
        Routing.RegisterRoute("heatguard", typeof(HeatGuardPage));
        Routing.RegisterRoute("settings", typeof(SettingsPage));
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(3);
        _timer.Tick += Poll;
        Navigated += (_, _) =>
        {
            _timer.Stop();
            if (CurrentPage is not ContentPage page || page is LoginPage) return;
            _banner = new Label
            {
                FontSize = 13, FontAttributes = FontAttributes.Bold,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 2, Text = page.Title, TextColor = Colors.White
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                if (!_offline && _hasAlerts && CurrentPage is not AlertsPage)
                {
                    if (Navigation.NavigationStack.Count > 1) await GoToAsync("..");
                    await GoToAsync("//main/alerts");
                }
            };
            _banner.GestureRecognizers.Add(tap);
            SetTitleView(page, _banner);
            _timer.Start();
            Poll(this, EventArgs.Empty);
        };
    }

    private async void Poll(object? sender, EventArgs args)
    {
        if (_polling || _banner is null || CurrentPage is not ContentPage page
            || page is LoginPage || string.IsNullOrEmpty(_state.CurrentUsername)) return;
        _polling = true;
        try
        {
            var response = await _api.GetAllAlertsAsync("active");
            if (page != CurrentPage) return;
            if (response.IsUnauthorized)
            {
                _state.ResetForLogout();
                await GoToAsync("//login");
                return;
            }
            bool restored = _offline && response.IsSuccess;
            _offline = !response.IsSuccess;
            if (_offline)
            {
                _banner.TextColor = Colors.White;
                _banner.BackgroundColor = Color.FromArgb("#A42420");
                _banner.Text = "Нет связи с теплицей · данные устарели";
                return;
            }
            var alerts = response.Data ?? [];
            var first = alerts.OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.AlertType == "overheat")
                .FirstOrDefault();
            _hasAlerts = first is not null;
            _banner.BackgroundColor = first is null ? Color.FromArgb("#1B5E20") : Color.FromArgb("#94231D");
            _banner.Text = first is null ? (string.IsNullOrWhiteSpace(page.Title) ? "AgroGuard" : page.Title)
                : $"⚠ {alerts.Count} · {first.GreenhouseName} · {first.MessageRu}";
            switch (page.BindingContext)
            {
                case DevicesViewModel devices:
                    await devices.PollAsync();
                    break;
                case AlertsViewModel list:
                    await list.LoadAsync();
                    break;
                case HistoryViewModel history when restored || history.IsOffline:
                    await history.LoadAsync();
                    break;
                case SettingsViewModel settings when settings.IsOffline:
                    await settings.LoadAsync();
                    break;
                case HeatGuardViewModel heat when restored || heat.IsOffline:
                    await heat.LoadAsync();
                    break;
                case OfflineViewModel when restored:
                    await GoToAsync("..");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _offline = true;
            _banner.Text = "Не удалось обновить данные · повтор через 3 с";
        }
        finally
        {
            _polling = false;
        }
    }
}
