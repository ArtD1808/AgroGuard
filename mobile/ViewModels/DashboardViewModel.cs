using System.Collections.ObjectModel;
using System.Windows.Input;
using AgroGuard.Mobile.Models;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class DashboardViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;
    private readonly SemaphoreSlim _loadGate = new(1, 1);

    private IDispatcherTimer? _pollTimer;
    private bool _isPolling;
    private bool _isRefreshing;
    private bool _isRedirectingToLogin;
    private bool _hasGreenhouses = true;

    private string _pageTitle = "AgroGuard";
    private string _greenhouseHeader = "Загрузка теплицы...";
    private string _updatedAtText = "Ожидание данных...";
    private string _liveBadgeText = "● LIVE · автообновление 3 с";
    private Color _liveBadgeColor = Color.FromArgb("#1B5E20");
    private Color _liveBadgeBg = Color.FromArgb("#E8F1E9");
    private string _statusBannerTitle = "Загрузка показателей...";
    private string _statusBannerSub = "Подключение к AgroGuard API";
    private string _statusBadgeText = "LIVE";
    private Color _statusBannerColor = Color.FromArgb("#1B5E20");

    private string _airTempValue = "--.- °C";
    private string _airTempNorm = "Норма: 18 - 30 °C";
    private Color _airTempColor = Color.FromArgb("#1A1F1C");
    private Color _airTempCardBg = Colors.White;
    private Color _airTempCardBorder = Color.FromArgb("#D5E0D6");

    private string _airHumidityValue = "-- %";
    private string _airHumidityNorm = "Норма: 55 - 75 %";
    private Color _airHumidityColor = Color.FromArgb("#1A1F1C");
    private Color _airHumidityCardBg = Colors.White;
    private Color _airHumidityCardBorder = Color.FromArgb("#D5E0D6");

    private string _soilMoistureValue = "-- %";
    private string _soilMoistureNorm = "Норма: 45 - 70 %";
    private Color _soilMoistureColor = Color.FromArgb("#1A1F1C");
    private Color _soilMoistureCardBg = Colors.White;
    private Color _soilMoistureCardBorder = Color.FromArgb("#D5E0D6");

    private string _lightLuxValue = "----";
    private string _lightLuxNorm = "лк · Норма >= 8000";
    private Color _lightLuxColor = Color.FromArgb("#1A1F1C");

    private string _heatGuardBadge = "ETA: --";
    private Color _heatGuardBadgeColor = Color.FromArgb("#1B5E20");
    private Color _heatGuardBorderColor = Color.FromArgb("#D5E0D6");
    private Color _heatGuardBgColor = Colors.White;
    private string _heatGuardSummary = "Расчет 2-часового прогноза перегрева...";
    private string _allGreenhousesTitle = "Сводка по теплицам";
    private string _allGreenhousesSummary = "Загрузка списка теплиц...";

    public DashboardViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        Greenhouses = [];
        RefreshCommand = new AsyncRelayCommand(ManualRefreshAsync);
        SelectGreenhouseCommand = new AsyncRelayCommand(async param =>
        {
            if (param is GreenhouseSummaryDto item)
            {
                _appState.SelectedGreenhouseId = item.Id;
                _appState.SelectedGreenhouseName = item.Name;
                UpdateSelectedPillFlags();
                await LoadAsync();
            }
        });
        OpenHeatGuardCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("heatguard"));
        OpenSettingsCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("settings"));
        OpenOfflineScreenCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("offline"));
        LogoutCommand = new AsyncRelayCommand(LogoutAsync);
    }

    public ObservableCollection<GreenhouseSummaryDto> Greenhouses { get; }

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set => SetProperty(ref _isRefreshing, value);
    }

    public bool HasGreenhouses
    {
        get => _hasGreenhouses;
        set
        {
            if (SetProperty(ref _hasGreenhouses, value))
            {
                OnPropertyChanged(nameof(HasNoGreenhouses));
            }
        }
    }

    public bool HasNoGreenhouses => !HasGreenhouses;

    public string PageTitle
    {
        get => _pageTitle;
        set => SetProperty(ref _pageTitle, value);
    }

    public string GreenhouseHeader
    {
        get => _greenhouseHeader;
        set => SetProperty(ref _greenhouseHeader, value);
    }

    public string UpdatedAtText
    {
        get => _updatedAtText;
        set => SetProperty(ref _updatedAtText, value);
    }

    public string LiveBadgeText
    {
        get => _liveBadgeText;
        set => SetProperty(ref _liveBadgeText, value);
    }

    public Color LiveBadgeColor
    {
        get => _liveBadgeColor;
        set => SetProperty(ref _liveBadgeColor, value);
    }

    public Color LiveBadgeBg
    {
        get => _liveBadgeBg;
        set => SetProperty(ref _liveBadgeBg, value);
    }

    public string StatusBannerTitle
    {
        get => _statusBannerTitle;
        set => SetProperty(ref _statusBannerTitle, value);
    }

    public string StatusBannerSub
    {
        get => _statusBannerSub;
        set => SetProperty(ref _statusBannerSub, value);
    }

    public string StatusBadgeText
    {
        get => _statusBadgeText;
        set => SetProperty(ref _statusBadgeText, value);
    }

    public Color StatusBannerColor
    {
        get => _statusBannerColor;
        set => SetProperty(ref _statusBannerColor, value);
    }

    public string AirTempValue
    {
        get => _airTempValue;
        set => SetProperty(ref _airTempValue, value);
    }

    public string AirTempNorm
    {
        get => _airTempNorm;
        set => SetProperty(ref _airTempNorm, value);
    }

    public Color AirTempColor
    {
        get => _airTempColor;
        set => SetProperty(ref _airTempColor, value);
    }

    public Color AirTempCardBg
    {
        get => _airTempCardBg;
        set => SetProperty(ref _airTempCardBg, value);
    }

    public Color AirTempCardBorder
    {
        get => _airTempCardBorder;
        set => SetProperty(ref _airTempCardBorder, value);
    }

    public string AirHumidityValue
    {
        get => _airHumidityValue;
        set => SetProperty(ref _airHumidityValue, value);
    }

    public string AirHumidityNorm
    {
        get => _airHumidityNorm;
        set => SetProperty(ref _airHumidityNorm, value);
    }

    public Color AirHumidityColor
    {
        get => _airHumidityColor;
        set => SetProperty(ref _airHumidityColor, value);
    }

    public Color AirHumidityCardBg
    {
        get => _airHumidityCardBg;
        set => SetProperty(ref _airHumidityCardBg, value);
    }

    public Color AirHumidityCardBorder
    {
        get => _airHumidityCardBorder;
        set => SetProperty(ref _airHumidityCardBorder, value);
    }

    public string SoilMoistureValue
    {
        get => _soilMoistureValue;
        set => SetProperty(ref _soilMoistureValue, value);
    }

    public string SoilMoistureNorm
    {
        get => _soilMoistureNorm;
        set => SetProperty(ref _soilMoistureNorm, value);
    }

    public Color SoilMoistureColor
    {
        get => _soilMoistureColor;
        set => SetProperty(ref _soilMoistureColor, value);
    }

    public Color SoilMoistureCardBg
    {
        get => _soilMoistureCardBg;
        set => SetProperty(ref _soilMoistureCardBg, value);
    }

    public Color SoilMoistureCardBorder
    {
        get => _soilMoistureCardBorder;
        set => SetProperty(ref _soilMoistureCardBorder, value);
    }

    public string LightLuxValue
    {
        get => _lightLuxValue;
        set => SetProperty(ref _lightLuxValue, value);
    }

    public string LightLuxNorm
    {
        get => _lightLuxNorm;
        set => SetProperty(ref _lightLuxNorm, value);
    }

    public Color LightLuxColor
    {
        get => _lightLuxColor;
        set => SetProperty(ref _lightLuxColor, value);
    }

    public string HeatGuardBadge
    {
        get => _heatGuardBadge;
        set => SetProperty(ref _heatGuardBadge, value);
    }

    public Color HeatGuardBadgeColor
    {
        get => _heatGuardBadgeColor;
        set => SetProperty(ref _heatGuardBadgeColor, value);
    }

    public Color HeatGuardBorderColor
    {
        get => _heatGuardBorderColor;
        set => SetProperty(ref _heatGuardBorderColor, value);
    }

    public Color HeatGuardBgColor
    {
        get => _heatGuardBgColor;
        set => SetProperty(ref _heatGuardBgColor, value);
    }

    public string HeatGuardSummary
    {
        get => _heatGuardSummary;
        set => SetProperty(ref _heatGuardSummary, value);
    }

    public string AllGreenhousesTitle
    {
        get => _allGreenhousesTitle;
        set => SetProperty(ref _allGreenhousesTitle, value);
    }

    public string AllGreenhousesSummary
    {
        get => _allGreenhousesSummary;
        set => SetProperty(ref _allGreenhousesSummary, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand SelectGreenhouseCommand { get; }
    public ICommand OpenHeatGuardCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public ICommand OpenOfflineScreenCommand { get; }
    public ICommand LogoutCommand { get; }

    public void StartPolling()
    {
        _isRedirectingToLogin = false;
        RefreshPageTitle();

        if (_pollTimer is not null)
        {
            if (!_pollTimer.IsRunning)
            {
                _pollTimer.Start();
            }
            return;
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            return;
        }

        _pollTimer = dispatcher.CreateTimer();
        _pollTimer.Interval = TimeSpan.FromSeconds(3);
        _pollTimer.IsRepeating = true;
        _pollTimer.Tick += OnPollTick;
        _pollTimer.Start();
    }

    public void StopPolling()
    {
        if (_pollTimer is null)
        {
            return;
        }

        _pollTimer.Stop();
        _pollTimer.Tick -= OnPollTick;
        _pollTimer = null;
    }

    public Task LoadAsync() => FetchDashboardAsync(waitForGate: true);

    private async Task ManualRefreshAsync()
    {
        IsRefreshing = true;
        try
        {
            await FetchDashboardAsync(waitForGate: true);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private void OnPollTick(object? sender, EventArgs e)
    {
        if (_isPolling || IsRefreshing || _isRedirectingToLogin)
        {
            return;
        }
        _ = FetchDashboardAsync(waitForGate: false);
    }

    private async Task FetchDashboardAsync(bool waitForGate)
    {
        if (_isRedirectingToLogin)
        {
            return;
        }

        if (waitForGate)
        {
            await _loadGate.WaitAsync();
        }
        else if (!_loadGate.Wait(0))
        {
            return;
        }

        _isPolling = true;
        try
        {
            RefreshPageTitle();
            ErrorMessage = string.Empty;

            var listResult = await _apiClient.GetGreenhousesAsync();
            if (listResult.IsUnauthorized)
            {
                await HandleUnauthorizedAsync();
                return;
            }

            if (!listResult.IsSuccess || listResult.Data is null)
            {
                ApplyOfflineState(listResult.IsOffline, listResult.ErrorMessage);
                return;
            }

            var items = listResult.Data;
            if (items.Count == 0)
            {
                Greenhouses.Clear();
                HasGreenhouses = false;
                IsOffline = false;
                LiveBadgeText = "● LIVE · автообновление 3 с";
                LiveBadgeColor = Color.FromArgb("#1B5E20");
                LiveBadgeBg = Color.FromArgb("#E8F1E9");
                StatusBannerColor = Color.FromArgb("#526056");
                StatusBannerTitle = "Нет доступных теплиц";
                StatusBannerSub = "К этому аккаунту не привязаны теплицы";
                StatusBadgeText = "0 ТЕПЛИЦ";
                GreenhouseHeader = "Теплицы не найдены";
                AllGreenhousesTitle = "Сводка по теплицам";
                AllGreenhousesSummary = "Для текущего фермера список теплиц пуст.";
                return;
            }

            HasGreenhouses = true;

            if (!items.Any(g => g.Id == _appState.SelectedGreenhouseId))
            {
                _appState.SelectedGreenhouseId = items[0].Id;
                _appState.SelectedGreenhouseName = items[0].Name;
            }

            SyncGreenhousesCollection(items);

            AllGreenhousesTitle = $"Сводка по всем теплицам ({items.Count})";
            AllGreenhousesSummary = string.Join(
                " · ",
                items.Select(g => $"{g.Name} ({g.CropNameRu}): {_appState.FormatTemp(g.AirTempC)}, почва {g.SoilMoisturePct:0}%"));

            var dashResult = await _apiClient.GetDashboardAsync(_appState.SelectedGreenhouseId);
            if (dashResult.IsUnauthorized)
            {
                await HandleUnauthorizedAsync();
                return;
            }

            if (!dashResult.IsSuccess || dashResult.Data is null)
            {
                ApplyOfflineState(dashResult.IsOffline, dashResult.ErrorMessage);
                return;
            }

            ApplyDashboardData(dashResult.Data);
        }
        finally
        {
            _isPolling = false;
            _loadGate.Release();
        }
    }

    private void SyncGreenhousesCollection(List<GreenhouseSummaryDto> items)
    {
        var sameOrder = Greenhouses.Count == items.Count &&
            !Greenhouses.Where((existing, i) => existing.Id != items[i].Id).Any();

        if (sameOrder)
        {
            for (var i = 0; i < items.Count; i++)
            {
                var target = Greenhouses[i];
                var source = items[i];
                target.Name = source.Name;
                target.Status = source.Status;
                target.AirTempC = source.AirTempC;
                target.SoilMoisturePct = source.SoilMoisturePct;
                target.RecordedAt = source.RecordedAt;
                target.IsSelected = target.Id == _appState.SelectedGreenhouseId;
            }
            return;
        }

        Greenhouses.Clear();
        foreach (var gh in items)
        {
            gh.IsSelected = gh.Id == _appState.SelectedGreenhouseId;
            Greenhouses.Add(gh);
        }
    }

    private void UpdateSelectedPillFlags()
    {
        foreach (var gh in Greenhouses)
        {
            gh.IsSelected = gh.Id == _appState.SelectedGreenhouseId;
        }
    }

    private void ApplyOfflineState(bool isOffline, string errorMessage)
    {
        IsOffline = isOffline;
        ErrorMessage = errorMessage;
        LiveBadgeText = "○ OFFLINE · ожидание связи";
        LiveBadgeColor = Color.FromArgb("#D32F2F");
        LiveBadgeBg = Color.FromArgb("#FDECEC");
        StatusBannerColor = Color.FromArgb("#D32F2F");
        StatusBannerTitle = "Нет связи с теплицей";
        StatusBannerSub = $"API: {_apiClient.BaseUrl} · показаны последние кэшированные данные";
        StatusBadgeText = "OFFLINE";
    }

    private void ApplyDashboardData(DashboardDto d)
    {
        IsOffline = false;
        _appState.LastCachedDashboard = d;
        _appState.SelectedGreenhouseName = d.Name;

        LiveBadgeText = "● LIVE · автообновление 3 с";
        LiveBadgeColor = Color.FromArgb("#1B5E20");
        LiveBadgeBg = Color.FromArgb("#E8F1E9");

        var modeRu = d.Mode == "auto" ? "Автоматический (Auto)" : "Ручной (Manual)";
        GreenhouseHeader = $"{d.Name} · {d.CropNameRu} ({d.AreaSqm:0} м2)";
        UpdatedAtText = $"Обновлено: {d.RecordedAt.ToLocalTime():HH:mm:ss}";
        StatusBannerTitle = d.StatusMessageRu;
        StatusBannerSub = $"Режим: {modeRu} · Профиль: {d.CropNameRu}";

        if (d.Status == "critical")
        {
            StatusBannerColor = Color.FromArgb("#D32F2F");
            StatusBadgeText = "КРИТИЧНО";
        }
        else if (d.Status == "warning")
        {
            StatusBannerColor = Color.FromArgb("#E67E22");
            StatusBadgeText = "ВНИМАНИЕ";
        }
        else
        {
            StatusBannerColor = Color.FromArgb("#1B5E20");
            StatusBadgeText = "НОРМА";
        }

        AirTempValue = _appState.FormatTemp(d.Readings.AirTempC);
        AirTempNorm = $"Норма: {d.Thresholds.AirTempMin:0} - {d.Thresholds.AirTempMax:0} °C";
        var tempAlert = d.Readings.AirTempC > d.Thresholds.AirTempMax || d.Readings.AirTempC < d.Thresholds.AirTempMin;
        AirTempColor = tempAlert ? Color.FromArgb("#D32F2F") : Color.FromArgb("#1A1F1C");
        AirTempCardBg = tempAlert ? Color.FromArgb("#FDECEC") : Colors.White;
        AirTempCardBorder = tempAlert ? Color.FromArgb("#D32F2F") : Color.FromArgb("#D5E0D6");

        AirHumidityValue = $"{d.Readings.AirHumidityPct:0.0} %";
        AirHumidityNorm = $"Норма: {d.Thresholds.AirHumidityMin:0} - {d.Thresholds.AirHumidityMax:0} %";
        var humAlert = d.Readings.AirHumidityPct < d.Thresholds.AirHumidityMin || d.Readings.AirHumidityPct > d.Thresholds.AirHumidityMax;
        AirHumidityColor = humAlert ? Color.FromArgb("#E67E22") : Color.FromArgb("#1A1F1C");
        AirHumidityCardBg = humAlert ? Color.FromArgb("#FDF2E6") : Colors.White;
        AirHumidityCardBorder = humAlert ? Color.FromArgb("#E67E22") : Color.FromArgb("#D5E0D6");

        SoilMoistureValue = $"{d.Readings.SoilMoisturePct:0.0} %";
        SoilMoistureNorm = $"Норма: {d.Thresholds.SoilMoistureMin:0} - {d.Thresholds.SoilMoistureMax:0} %";
        var soilAlert = d.Readings.SoilMoisturePct < d.Thresholds.SoilMoistureMin;
        SoilMoistureColor = soilAlert ? Color.FromArgb("#D32F2F") : Color.FromArgb("#1A1F1C");
        SoilMoistureCardBg = soilAlert ? Color.FromArgb("#FDECEC") : Colors.White;
        SoilMoistureCardBorder = soilAlert ? Color.FromArgb("#D32F2F") : Color.FromArgb("#D5E0D6");

        LightLuxValue = $"{d.Readings.LightLux:N0}";
        LightLuxNorm = $"лк · Норма >= {d.Thresholds.LightLuxMin:N0}";
        LightLuxColor = d.Readings.LightLux < d.Thresholds.LightLuxMin
            ? Color.FromArgb("#526056")
            : Color.FromArgb("#1A1F1C");

        var hg = d.HeatGuard;
        if (hg.IsLearning)
        {
            HeatGuardBadge = "LEARNING";
            HeatGuardBadgeColor = Color.FromArgb("#1B5E20");
            HeatGuardBorderColor = Color.FromArgb("#1B5E20");
            HeatGuardBgColor = Color.FromArgb("#E8F1E9");
            HeatGuardSummary = $"Режим обучения (холодный старт): активна защита по профилю {d.CropNameRu} (T_max - 2 °C).";
        }
        else if (hg.RiskLevel == "critical" || hg.RiskLevel == "warning")
        {
            var etaTxt = hg.EtaMinutes.HasValue ? $"{hg.EtaMinutes.Value} мин" : "< 2 ч";
            HeatGuardBadge = $"ETA: {etaTxt}";
            HeatGuardBadgeColor = hg.RiskLevel == "critical" ? Color.FromArgb("#D32F2F") : Color.FromArgb("#E67E22");
            HeatGuardBorderColor = HeatGuardBadgeColor;
            HeatGuardBgColor = hg.RiskLevel == "critical" ? Color.FromArgb("#FDECEC") : Color.FromArgb("#FDF2E6");
            HeatGuardSummary =
                $"Прогноз выше {d.Thresholds.AirTempMax:0.0} °C через {etaTxt} " +
                $"({hg.SlopeCPerMin:+0.00;-0.00;0.00} °C/мин, через 2 ч: {_appState.FormatTemp(hg.PredictedTemp2hC)}, R² = {hg.RSquared:0.00}).";
        }
        else
        {
            HeatGuardBadge = "БЕЗОПАСНО";
            HeatGuardBadgeColor = Color.FromArgb("#1B5E20");
            HeatGuardBorderColor = Color.FromArgb("#D5E0D6");
            HeatGuardBgColor = Colors.White;
            HeatGuardSummary =
                $"Угрозы перегрева на ближайшие 2 часа нет " +
                $"(прогноз +2 ч: {_appState.FormatTemp(hg.PredictedTemp2hC)}, R² = {hg.RSquared:0.00}).";
        }
    }

    private void RefreshPageTitle()
    {
        PageTitle = string.IsNullOrWhiteSpace(_appState.FarmerFullName)
            ? "AgroGuard"
            : $"AgroGuard · {_appState.FarmerFullName}";
    }

    private async Task LogoutAsync()
    {
        await HandleUnauthorizedAsync();
    }

    private async Task HandleUnauthorizedAsync()
    {
        if (_isRedirectingToLogin)
        {
            return;
        }

        _isRedirectingToLogin = true;
        StopPolling();
        await _apiClient.LogoutAsync();
        _appState.ResetForLogout();
        await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync("//login"));
    }
}
