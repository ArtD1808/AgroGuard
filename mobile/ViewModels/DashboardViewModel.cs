using System.Collections.ObjectModel;
using System.Windows.Input;
using AgroGuard.Mobile.Models;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class DashboardViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private string _greenhouseHeader = "Теплица 1 · Томаты (500 м2)";
    private string _updatedAtText = "Ожидание данных...";
    private string _statusBannerTitle = "Загрузка показателей...";
    private string _statusBannerSub = "Режим: Auto · Профиль: Томаты";
    private string _statusBadgeText = "LIVE";
    private Color _statusBannerColor = Color.FromArgb("#1B5E20");

    private string _airTempValue = "--.- °C";
    private string _airTempNorm = "Норма: 18 - 30 °C";
    private Color _airTempColor = Color.FromArgb("#1A1F1C");

    private string _airHumidityValue = "-- %";
    private string _airHumidityNorm = "Норма: 55 - 75 %";
    private Color _airHumidityColor = Color.FromArgb("#1A1F1C");

    private string _soilMoistureValue = "-- %";
    private string _soilMoistureNorm = "Норма: 45 - 70 %";
    private Color _soilMoistureColor = Color.FromArgb("#1A1F1C");

    private string _lightLuxValue = "----";
    private string _lightLuxNorm = "лк · Норма >= 8000";
    private Color _lightLuxColor = Color.FromArgb("#1A1F1C");

    private string _heatGuardBadge = "ETA: --";
    private Color _heatGuardBadgeColor = Color.FromArgb("#1B5E20");
    private Color _heatGuardBorderColor = Color.FromArgb("#D5E0D6");
    private Color _heatGuardBgColor = Colors.White;
    private string _heatGuardSummary = "Расчет 2-часового прогноза перегрева...";
    private string _allGreenhousesSummary = "Загрузка списка теплиц Серика...";

    public DashboardViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        Greenhouses = [];
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SelectGreenhouseCommand = new AsyncRelayCommand(async param =>
        {
            if (param is GreenhouseSummaryDto item)
            {
                _appState.SelectedGreenhouseId = item.Id;
                _appState.SelectedGreenhouseName = item.Name;
                await LoadAsync();
            }
        });
        OpenHeatGuardCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("heatguard"));
        OpenSettingsCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("settings"));
        OpenOfflineScreenCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("offline"));
    }

    public ObservableCollection<GreenhouseSummaryDto> Greenhouses { get; }

    public int SelectedGreenhouseId => _appState.SelectedGreenhouseId;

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

    public async Task LoadAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var listResult = await _apiClient.GetGreenhousesAsync();
            if (!listResult.IsSuccess || listResult.Data is null)
            {
                IsOffline = listResult.IsOffline;
                ErrorMessage = listResult.ErrorMessage;
                StatusBannerColor = Color.FromArgb("#D32F2F");
                StatusBannerTitle = "Нет связи с теплицей";
                StatusBannerSub = $"API: {_apiClient.BaseUrl} · показаны последние кэшированные данные";
                StatusBadgeText = "OFFLINE";
                return;
            }

            Greenhouses.Clear();
            foreach (var gh in listResult.Data)
            {
                Greenhouses.Add(gh);
            }

            if (Greenhouses.Count > 0 && !Greenhouses.Any(g => g.Id == _appState.SelectedGreenhouseId))
            {
                _appState.SelectedGreenhouseId = Greenhouses[0].Id;
                _appState.SelectedGreenhouseName = Greenhouses[0].Name;
            }

            AllGreenhousesSummary = string.Join(
                " · ",
                Greenhouses.Select(g => $"{g.Name} ({g.CropNameRu}): {_appState.FormatTemp(g.AirTempC)}, почва {g.SoilMoisturePct:0}%"));

            var dashResult = await _apiClient.GetDashboardAsync(_appState.SelectedGreenhouseId);
            if (!dashResult.IsSuccess || dashResult.Data is null)
            {
                IsOffline = dashResult.IsOffline;
                ErrorMessage = dashResult.ErrorMessage;
                StatusBannerColor = Color.FromArgb("#D32F2F");
                StatusBannerTitle = "Нет связи с теплицей";
                StatusBadgeText = "OFFLINE";
                return;
            }

            IsOffline = false;
            var d = dashResult.Data;
            _appState.LastCachedDashboard = d;
            _appState.SelectedGreenhouseName = d.Name;
            OnPropertyChanged(nameof(SelectedGreenhouseId));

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
            AirTempColor = (d.Readings.AirTempC > d.Thresholds.AirTempMax || d.Readings.AirTempC < d.Thresholds.AirTempMin)
                ? Color.FromArgb("#D32F2F")
                : Color.FromArgb("#1A1F1C");

            AirHumidityValue = $"{d.Readings.AirHumidityPct:0.0} %";
            AirHumidityNorm = $"Норма: {d.Thresholds.AirHumidityMin:0} - {d.Thresholds.AirHumidityMax:0} %";
            AirHumidityColor = (d.Readings.AirHumidityPct < d.Thresholds.AirHumidityMin || d.Readings.AirHumidityPct > d.Thresholds.AirHumidityMax)
                ? Color.FromArgb("#E67E22")
                : Color.FromArgb("#1A1F1C");

            SoilMoistureValue = $"{d.Readings.SoilMoisturePct:0.0} %";
            SoilMoistureNorm = $"Норма: {d.Thresholds.SoilMoistureMin:0} - {d.Thresholds.SoilMoistureMax:0} %";
            SoilMoistureColor = d.Readings.SoilMoisturePct < d.Thresholds.SoilMoistureMin
                ? Color.FromArgb("#D32F2F")
                : Color.FromArgb("#1A1F1C");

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
        finally
        {
            IsBusy = false;
        }
    }
}
