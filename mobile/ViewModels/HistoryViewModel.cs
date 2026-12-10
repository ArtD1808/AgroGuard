using System.Collections.ObjectModel;
using System.Windows.Input;
using AgroGuard.Mobile.Drawables;
using AgroGuard.Mobile.Models;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class HistoryGreenhousePill
{
    public HistoryGreenhousePill(GreenhouseSummaryDto dto, bool isSelected)
    {
        Dto = dto;
        IsSelected = isSelected;
    }

    public GreenhouseSummaryDto Dto { get; }
    public int Id => Dto.Id;
    public string Name => Dto.Name;
    public bool IsSelected { get; }
    public Color PillBg => IsSelected ? Color.FromArgb("#1B5E20") : Colors.White;
    public Color PillText => IsSelected ? Colors.White : Color.FromArgb("#526056");
    public Color PillBorder => IsSelected ? Color.FromArgb("#1B5E20") : Color.FromArgb("#D5E0D6");
}

public sealed class HistoryViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private HistoryDto? _lastHistory;
    private string _selectedPeriod = "week";
    private bool _hasGreenhouses;
    private bool _hasNoGreenhouses;
    private bool _hasDrySoilSummary;
    private bool _hasNoDrySoilSummary;
    private string _greenhouseSubtitle = "История и графики";
    private string _periodMetaText = "За неделю";
    private string _tempPeakText = "Пик: --";
    private string _soilMinText = "Мин: --";
    private Color _soilCardBorderColor = Color.FromArgb("#D5E0D6");
    private Color _soilMinTextColor = Color.FromArgb("#1B5E20");
    private string _drySoilSummaryText = string.Empty;

    public HistoryViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        Greenhouses = [];
        DryIntervals = [];
        TempChartDrawable = new HistoryChartDrawable { IsSoilChart = false };
        SoilChartDrawable = new HistoryChartDrawable { IsSoilChart = true };

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SelectPeriodCommand = new AsyncRelayCommand(async param =>
        {
            if (param is string period && (period == "day" || period == "week" || period == "month"))
            {
                SelectedPeriod = period;
                await LoadAsync();
            }
        });
        SelectGreenhouseCommand = new AsyncRelayCommand(async param =>
        {
            if (param is HistoryGreenhousePill pill)
            {
                _appState.SelectedGreenhouseId = pill.Id;
                _appState.SelectedGreenhouseName = pill.Name;
                await LoadAsync();
            }
        });
    }

    public event Action? ChartsUpdated;

    public ObservableCollection<HistoryGreenhousePill> Greenhouses { get; }
    public ObservableCollection<DrySoilIntervalDto> DryIntervals { get; }

    public HistoryChartDrawable TempChartDrawable { get; }
    public HistoryChartDrawable SoilChartDrawable { get; }

    public string SelectedPeriod
    {
        get => _selectedPeriod;
        set
        {
            if (SetProperty(ref _selectedPeriod, value))
            {
                OnPropertyChanged(nameof(DayTabBg));
                OnPropertyChanged(nameof(DayTabText));
                OnPropertyChanged(nameof(WeekTabBg));
                OnPropertyChanged(nameof(WeekTabText));
                OnPropertyChanged(nameof(MonthTabBg));
                OnPropertyChanged(nameof(MonthTabText));
            }
        }
    }

    public Color DayTabBg => SelectedPeriod == "day" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color DayTabText => SelectedPeriod == "day" ? Colors.White : Color.FromArgb("#526056");
    public Color WeekTabBg => SelectedPeriod == "week" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color WeekTabText => SelectedPeriod == "week" ? Colors.White : Color.FromArgb("#526056");
    public Color MonthTabBg => SelectedPeriod == "month" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color MonthTabText => SelectedPeriod == "month" ? Colors.White : Color.FromArgb("#526056");

    public bool HasGreenhouses
    {
        get => _hasGreenhouses;
        set => SetProperty(ref _hasGreenhouses, value);
    }

    public bool HasNoGreenhouses
    {
        get => _hasNoGreenhouses;
        set => SetProperty(ref _hasNoGreenhouses, value);
    }

    public bool HasDrySoilSummary
    {
        get => _hasDrySoilSummary;
        set => SetProperty(ref _hasDrySoilSummary, value);
    }

    public bool HasNoDrySoilSummary
    {
        get => _hasNoDrySoilSummary;
        set => SetProperty(ref _hasNoDrySoilSummary, value);
    }

    public string GreenhouseSubtitle
    {
        get => _greenhouseSubtitle;
        set => SetProperty(ref _greenhouseSubtitle, value);
    }

    public string PeriodMetaText
    {
        get => _periodMetaText;
        set => SetProperty(ref _periodMetaText, value);
    }

    public string TempPeakText
    {
        get => _tempPeakText;
        set => SetProperty(ref _tempPeakText, value);
    }

    public string SoilMinText
    {
        get => _soilMinText;
        set => SetProperty(ref _soilMinText, value);
    }

    public Color SoilCardBorderColor
    {
        get => _soilCardBorderColor;
        set => SetProperty(ref _soilCardBorderColor, value);
    }

    public Color SoilMinTextColor
    {
        get => _soilMinTextColor;
        set => SetProperty(ref _soilMinTextColor, value);
    }

    public string DrySoilSummaryText
    {
        get => _drySoilSummaryText;
        set => SetProperty(ref _drySoilSummaryText, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand SelectPeriodCommand { get; }
    public ICommand SelectGreenhouseCommand { get; }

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
                HasGreenhouses = _lastHistory is not null;
                HasNoGreenhouses = false;
                return;
            }

            if (ghRes.Data.Count == 0)
            {
                Greenhouses.Clear();
                DryIntervals.Clear();
                HasGreenhouses = false;
                HasNoGreenhouses = true;
                HasDrySoilSummary = false;
                HasNoDrySoilSummary = false;
                TempChartDrawable.Points = [];
                SoilChartDrawable.Points = [];
                ChartsUpdated?.Invoke();
                return;
            }

            HasGreenhouses = true;
            HasNoGreenhouses = false;

            var selected = ghRes.Data.FirstOrDefault(g => g.Id == _appState.SelectedGreenhouseId) ?? ghRes.Data[0];
            _appState.SelectedGreenhouseId = selected.Id;
            _appState.SelectedGreenhouseName = selected.Name;

            Greenhouses.Clear();
            foreach (var gh in ghRes.Data)
            {
                Greenhouses.Add(new HistoryGreenhousePill(gh, gh.Id == selected.Id));
            }

            var histRes = await _apiClient.GetHistoryAsync(_appState.SelectedGreenhouseId, SelectedPeriod);
            if (histRes.IsUnauthorized)
            {
                await HandleUnauthorizedAsync();
                return;
            }

            if (!histRes.IsSuccess || histRes.Data is null)
            {
                IsOffline = histRes.IsOffline;
                ErrorMessage = histRes.ErrorMessage;
                return;
            }

            _lastHistory = histRes.Data;
            ApplyHistory(histRes.Data, selected);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyHistory(HistoryDto data, GreenhouseSummaryDto selectedGh)
    {
        var cropName = _appState.Language == "kz" && !string.IsNullOrWhiteSpace(selectedGh.CropNameKz)
            ? selectedGh.CropNameKz
            : selectedGh.CropNameRu;
        GreenhouseSubtitle = $"{data.GreenhouseName} · {cropName}";

        PeriodMetaText = SelectedPeriod switch
        {
            "day" => $"За 24 часа ({data.TotalPoints} точек)",
            "month" => $"За 30 дней ({data.TotalPoints} точек)",
            _ => $"Архив: {Math.Max(1, Math.Round(data.DaysSpan)):0} дн. ({data.TotalPoints} точек)"
        };

        TempPeakText = $"Пик: {_appState.FormatTemp(data.Summary.MaxAirTempC)}";
        SoilMinText = $"Мин: {data.Summary.MinSoilMoisturePct:0.0}%";

        var hasDry = data.Summary.DryReadingsCount > 0 || data.DrySoilIntervals.Count > 0;
        SoilCardBorderColor = hasDry ? Color.FromArgb("#D32F2F") : Color.FromArgb("#D5E0D6");
        SoilMinTextColor = hasDry ? Color.FromArgb("#D32F2F") : Color.FromArgb("#1B5E20");

        DryIntervals.Clear();
        foreach (var interval in data.DrySoilIntervals)
        {
            DryIntervals.Add(interval);
        }

        if (data.DrySoilIntervals.Count > 0)
        {
            DrySoilSummaryText = $"Нехватка воды ({data.Summary.DryReadingsCount} замеров): {data.DrySoilIntervals[0].SummaryRu}";
            HasDrySoilSummary = true;
            HasNoDrySoilSummary = false;
        }
        else if (data.Summary.DryReadingsCount > 0)
        {
            DrySoilSummaryText = $"Зафиксировано {data.Summary.DryReadingsCount} замеров ниже порога {data.Thresholds.SoilMoistureMin:0}% (мин. {data.Summary.MinSoilMoisturePct:0.0}%).";
            HasDrySoilSummary = true;
            HasNoDrySoilSummary = false;
        }
        else
        {
            DrySoilSummaryText = string.Empty;
            HasDrySoilSummary = false;
            HasNoDrySoilSummary = true;
        }

        TempChartDrawable.Points = data.Points;
        TempChartDrawable.IsSoilChart = false;
        TempChartDrawable.ThresholdValue = data.Thresholds.AirTempMax;
        TempChartDrawable.TempUnit = _appState.TempUnit;

        SoilChartDrawable.Points = data.Points;
        SoilChartDrawable.IsSoilChart = true;
        SoilChartDrawable.ThresholdValue = data.Thresholds.SoilMoistureMin;
        SoilChartDrawable.TempUnit = _appState.TempUnit;

        ChartsUpdated?.Invoke();
    }

    private async Task HandleUnauthorizedAsync()
    {
        await _apiClient.LogoutAsync();
        _appState.ResetForLogout();
        await Shell.Current.GoToAsync("//login");
    }
}
