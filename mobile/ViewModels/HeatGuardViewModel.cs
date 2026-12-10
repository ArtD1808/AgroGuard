using System.Windows.Input;
using AgroGuard.Mobile.Drawables;
using AgroGuard.Mobile.Models;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class HeatGuardViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private HeatGuardDetailDto? _detail;
    private bool _hasData;
    private bool _isLearningTab;
    private string _pageTitle = "Heat Guard · Прогноз";
    private string _bannerTitle = "Загрузка прогноза...";
    private string _bannerSub = "Расчет 2-часовой линейной регрессии";
    private string _bannerBadge = "2 ЧАСА";
    private Color _bannerColor = Color.FromArgb("#1B5E20");
    private string _etaText = "--";
    private Color _etaColor = Color.FromArgb("#1B5E20");
    private string _slopeText = "--";
    private string _rSquaredText = "--";
    private string _learningBannerSub = "Сбор данных: 0 / 120 мин";
    private string _learningProgressBadge = "0%";
    private double _learningProgress;
    private string _learningPointsText = "0 из 24 точек";
    private string _learningProfileText = "Активен профиль: --";
    private string _learningMaxText = "Порог T_max: --";
    private string _learningFallbackText = "Резервное предупреждение: --";

    public HeatGuardViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        ChartDrawable = new HeatGuardChartDrawable();

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SelectForecastTabCommand = new AsyncRelayCommand(() => SetModeAsync(false));
        SelectLearningTabCommand = new AsyncRelayCommand(() => SetModeAsync(true));
        OpenDevicesCommand = new AsyncRelayCommand(() => Shell.Current.GoToAsync("//main/devices"));
    }

    public event Action? ChartUpdated;

    public HeatGuardChartDrawable ChartDrawable { get; }

    public bool HasData
    {
        get => _hasData;
        set => SetProperty(ref _hasData, value);
    }

    public bool IsForecastTab => !_isLearningTab;

    public bool IsLearningTab
    {
        get => _isLearningTab;
        set
        {
            if (SetProperty(ref _isLearningTab, value))
            {
                OnPropertyChanged(nameof(IsForecastTab));
                OnPropertyChanged(nameof(ForecastTabBg));
                OnPropertyChanged(nameof(ForecastTabText));
                OnPropertyChanged(nameof(LearningTabBg));
                OnPropertyChanged(nameof(LearningTabText));
            }
        }
    }

    public Color ForecastTabBg => !_isLearningTab ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color ForecastTabText => !_isLearningTab ? Colors.White : Color.FromArgb("#526056");
    public Color LearningTabBg => _isLearningTab ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color LearningTabText => _isLearningTab ? Colors.White : Color.FromArgb("#526056");

    public string PageTitle
    {
        get => _pageTitle;
        set => SetProperty(ref _pageTitle, value);
    }

    public string BannerTitle
    {
        get => _bannerTitle;
        set => SetProperty(ref _bannerTitle, value);
    }

    public string BannerSub
    {
        get => _bannerSub;
        set => SetProperty(ref _bannerSub, value);
    }

    public string BannerBadge
    {
        get => _bannerBadge;
        set => SetProperty(ref _bannerBadge, value);
    }

    public Color BannerColor
    {
        get => _bannerColor;
        set => SetProperty(ref _bannerColor, value);
    }

    public string EtaText
    {
        get => _etaText;
        set => SetProperty(ref _etaText, value);
    }

    public Color EtaColor
    {
        get => _etaColor;
        set => SetProperty(ref _etaColor, value);
    }

    public string SlopeText
    {
        get => _slopeText;
        set => SetProperty(ref _slopeText, value);
    }

    public string RSquaredText
    {
        get => _rSquaredText;
        set => SetProperty(ref _rSquaredText, value);
    }

    public string LearningBannerSub
    {
        get => _learningBannerSub;
        set => SetProperty(ref _learningBannerSub, value);
    }

    public string LearningProgressBadge
    {
        get => _learningProgressBadge;
        set => SetProperty(ref _learningProgressBadge, value);
    }

    public double LearningProgress
    {
        get => _learningProgress;
        set => SetProperty(ref _learningProgress, value);
    }

    public string LearningPointsText
    {
        get => _learningPointsText;
        set => SetProperty(ref _learningPointsText, value);
    }

    public string LearningProfileText
    {
        get => _learningProfileText;
        set => SetProperty(ref _learningProfileText, value);
    }

    public string LearningMaxText
    {
        get => _learningMaxText;
        set => SetProperty(ref _learningMaxText, value);
    }

    public string LearningFallbackText
    {
        get => _learningFallbackText;
        set => SetProperty(ref _learningFallbackText, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand SelectForecastTabCommand { get; }
    public ICommand SelectLearningTabCommand { get; }
    public ICommand OpenDevicesCommand { get; }

    public async Task LoadAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            IsOffline = false;

            if (_appState.SelectedGreenhouseId <= 0)
            {
                var ghRes = await _apiClient.GetGreenhousesAsync();
                if (ghRes.IsUnauthorized)
                {
                    await HandleUnauthorizedAsync();
                    return;
                }
                if (!ghRes.IsSuccess || ghRes.Data is null)
                {
                    IsOffline = ghRes.IsOffline;
                    ErrorMessage = ghRes.ErrorMessage;
                    HasData = false;
                    return;
                }
                if (ghRes.Data.Count == 0)
                {
                    HasData = false;
                    ErrorMessage = "Нет доступных теплиц для прогноза Heat Guard.";
                    return;
                }
                _appState.SelectedGreenhouseId = ghRes.Data[0].Id;
                _appState.SelectedGreenhouseName = ghRes.Data[0].Name;
            }

            var res = await _apiClient.GetHeatGuardAsync(_appState.SelectedGreenhouseId);
            if (res.IsUnauthorized)
            {
                await HandleUnauthorizedAsync();
                return;
            }

            if (!res.IsSuccess || res.Data is null)
            {
                IsOffline = res.IsOffline;
                ErrorMessage = res.ErrorMessage;
                if (_detail is null)
                {
                    HasData = false;
                }
                return;
            }

            _detail = res.Data;
            HasData = true;
            IsLearningTab = _detail.IsLearning;
            ApplyDetail();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private Task SetModeAsync(bool learning)
    {
        IsLearningTab = learning;
        ApplyDetail();
        return Task.CompletedTask;
    }

    private void ApplyDetail()
    {
        if (_detail is null)
        {
            return;
        }

        PageTitle = $"Heat Guard · {_detail.GreenhouseName}";

        var exceeded = _detail.TNowC > _detail.TMaxC;
        if (exceeded)
        {
            BannerTitle = $"Превышен порог {_appState.FormatTemp(_detail.TMaxC)}";
            BannerSub = $"Текущая температура {_appState.FormatTemp(_detail.TNowC)} — требуется охлаждение";
            BannerBadge = $"+{(_detail.TNowC - _detail.TMaxC):0.0} °C";
            BannerColor = Color.FromArgb("#D32F2F");
            EtaText = "Превышен";
            EtaColor = Color.FromArgb("#D32F2F");
        }
        else if (_detail.EtaMinutes is not null)
        {
            var isCrit = _detail.EtaMinutes.Value <= 30 || _detail.RiskLevel == "critical";
            BannerTitle = isCrit ? "Риск: Критично (< 30 мин)" : "Риск: Внимание (прогноз 2 ч)";
            BannerSub = $"Сейчас {_appState.FormatTemp(_detail.TNowC)} · +2 ч: {_appState.FormatTemp(_detail.PredictedTemp2hC)} (порог {_appState.FormatTemp(_detail.TMaxC)})";
            BannerBadge = $"ETA {_detail.EtaMinutes.Value} мин";
            BannerColor = isCrit ? Color.FromArgb("#D32F2F") : Color.FromArgb("#E67E22");
            EtaText = $"{_detail.EtaMinutes.Value} мин";
            EtaColor = isCrit ? Color.FromArgb("#D32F2F") : Color.FromArgb("#A04D05");
        }
        else
        {
            BannerTitle = "Риск: Безопасно";
            BannerSub = $"Сейчас {_appState.FormatTemp(_detail.TNowC)} · +2 ч: {_appState.FormatTemp(_detail.PredictedTemp2hC)} (порог {_appState.FormatTemp(_detail.TMaxC)})";
            BannerBadge = "Норма";
            BannerColor = Color.FromArgb("#1B5E20");
            EtaText = "Нет";
            EtaColor = Color.FromArgb("#1B5E20");
        }

        var sign = _detail.SlopeCPerMin >= 0 ? "+" : "";
        SlopeText = $"{sign}{_detail.SlopeCPerMin:0.00} °C/м";
        RSquaredText = $"{_detail.RSquared:0.00}";

        var required = Math.Max(1, _detail.LearningMinutesRequired);
        var collected = Math.Clamp(_detail.LearningMinutesCollected, 0, required);
        var ratio = (double)collected / required;
        var pct = (int)Math.Round(ratio * 100);
        var pointsCollected = Math.Clamp((int)Math.Round(collected / 5.0), 0, 24);

        LearningBannerSub = $"Сбор данных для теплицы: {collected} / {required} мин";
        LearningProgressBadge = $"{pct}%";
        LearningProgress = ratio;
        LearningPointsText = $"{pointsCollected} из 24 точек";
        LearningProfileText = $"Активен профиль: {_detail.CropNameRu}";
        LearningMaxText = $"Порог T_max: {_appState.FormatTemp(_detail.TMaxC)}";
        LearningFallbackText = $"Резервное предупреждение: {_appState.FormatTemp(_detail.FallbackWarnTempC)}";

        ChartDrawable.HistoryPoints = _detail.HistoryPoints;
        ChartDrawable.ForecastPoints = _detail.ForecastPoints;
        ChartDrawable.TMaxC = _detail.TMaxC;
        ChartDrawable.IsLearningMode = IsLearningTab;
        ChartDrawable.EtaMinutes = _detail.EtaMinutes;
        ChartDrawable.FallbackWarnTempC = _detail.FallbackWarnTempC;
        ChartDrawable.TempUnit = _appState.TempUnit;

        ChartUpdated?.Invoke();
    }

    private async Task HandleUnauthorizedAsync()
    {
        await _apiClient.LogoutAsync();
        _appState.ResetForLogout();
        await Shell.Current.GoToAsync("//login");
    }
}
