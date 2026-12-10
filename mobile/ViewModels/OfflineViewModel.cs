using System.Windows.Input;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class OfflineViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private string _cachedTimeText = "Показаны последние кэшированные данные";
    private string _cachedTemp = "--.- °C";
    private string _cachedHumidity = "-- %";
    private string _cachedSoil = "-- %";
    private string _cachedLux = "---- лк";
    private string _reconnectStatus = string.Empty;

    public OfflineViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        RetryConnectionCommand = new AsyncRelayCommand(RetryAsync);
        BackToDashboardCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync(".."));
    }

    public string CachedTimeText
    {
        get => _cachedTimeText;
        set => SetProperty(ref _cachedTimeText, value);
    }

    public string CachedTemp
    {
        get => _cachedTemp;
        set => SetProperty(ref _cachedTemp, value);
    }

    public string CachedHumidity
    {
        get => _cachedHumidity;
        set => SetProperty(ref _cachedHumidity, value);
    }

    public string CachedSoil
    {
        get => _cachedSoil;
        set => SetProperty(ref _cachedSoil, value);
    }

    public string CachedLux
    {
        get => _cachedLux;
        set => SetProperty(ref _cachedLux, value);
    }

    public string ReconnectStatus
    {
        get => _reconnectStatus;
        set => SetProperty(ref _reconnectStatus, value);
    }

    public ICommand RetryConnectionCommand { get; }
    public ICommand BackToDashboardCommand { get; }

    public void LoadCachedSnapshot()
    {
        var cached = _appState.LastCachedDashboard;
        if (cached is null)
        {
            var label = string.IsNullOrWhiteSpace(_appState.SelectedGreenhouseName)
                ? "Локальный кэш последнего сеанса"
                : $"{_appState.SelectedGreenhouseName} · локальный кэш последнего сеанса";
            CachedTimeText = label;
            CachedTemp = "--.- °C";
            CachedHumidity = "-- %";
            CachedSoil = "-- %";
            CachedLux = "---- лк";
            return;
        }

        CachedTimeText = $"{cached.Name} · последние данные от {cached.RecordedAt.ToLocalTime():HH:mm:ss}";
        CachedTemp = _appState.FormatTemp(cached.Readings.AirTempC);
        CachedHumidity = $"{cached.Readings.AirHumidityPct:0.0} %";
        CachedSoil = $"{cached.Readings.SoilMoisturePct:0.0} %";
        CachedLux = $"{cached.Readings.LightLux:N0} лк";
    }

    private async Task RetryAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ReconnectStatus = "Проверка доступности сервера /api/health...";
        try
        {
            var res = await _apiClient.CheckHealthAsync();
            if (res.IsSuccess)
            {
                ReconnectStatus = "Связь восстановлена! Переход на панель мониторинга...";
                var hasToken = await _apiClient.HasSavedTokenAsync();
                await Shell.Current.GoToAsync(hasToken ? ".." : "//login");
            }
            else
            {
                ReconnectStatus = $"Сервер недоступен ({_apiClient.BaseUrl}). Повторите позже.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
