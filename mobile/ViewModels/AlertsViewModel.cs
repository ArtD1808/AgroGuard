using System.Collections.ObjectModel;
using System.Windows.Input;
using AgroGuard.Mobile.Models;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class AlertListItem
{
    public AlertListItem(AlertDto dto)
    {
        Dto = dto;
    }

    public AlertDto Dto { get; }
    public int GreenhouseId => Dto.GreenhouseId;
    public string GreenhouseName => Dto.GreenhouseName;
    public string MessageRu => Dto.MessageRu;
    public string BadgeText => Dto.BadgeText;
    public Color BadgeColor => Dto.BadgeColor;
    public Color CardFill => Dto.CardFill;
    public Color BorderStroke => Dto.BorderStroke;
    public string TimeText => Dto.TimeText;
    public bool IsActive => !Dto.IsResolved;
    public double CardOpacity => Dto.IsResolved ? 0.82 : 1.0;
    public Color ActionLinkColor => Dto.Severity == "critical"
        ? Color.FromArgb("#D32F2F")
        : Color.FromArgb("#9A4D06");
}

public sealed class AlertsViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private string _selectedFilter = "all";
    private string _summaryText = "Уведомления и тревоги";
    private string _emptyMessage = "Уведомлений пока нет.";
    private bool _isEmpty;

    public AlertsViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        Alerts = [];
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SelectFilterCommand = new AsyncRelayCommand(async param =>
        {
            if (param is string filter && (filter == "all" || filter == "active" || filter == "resolved"))
            {
                SelectedFilter = filter;
                await LoadAsync();
            }
        });
        OpenAlertCommand = new AsyncRelayCommand(async param =>
        {
            if (param is AlertListItem item)
            {
                _appState.SelectedGreenhouseId = item.GreenhouseId;
                _appState.SelectedGreenhouseName = item.GreenhouseName;
                await Shell.Current.GoToAsync("//main/devices");
            }
        });
    }

    public ObservableCollection<AlertListItem> Alerts { get; }

    public string SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            if (SetProperty(ref _selectedFilter, value))
            {
                OnPropertyChanged(nameof(AllTabBg));
                OnPropertyChanged(nameof(AllTabText));
                OnPropertyChanged(nameof(ActiveTabBg));
                OnPropertyChanged(nameof(ActiveTabText));
                OnPropertyChanged(nameof(ResolvedTabBg));
                OnPropertyChanged(nameof(ResolvedTabText));
            }
        }
    }

    public Color AllTabBg => SelectedFilter == "all" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color AllTabText => SelectedFilter == "all" ? Colors.White : Color.FromArgb("#526056");
    public Color ActiveTabBg => SelectedFilter == "active" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color ActiveTabText => SelectedFilter == "active" ? Colors.White : Color.FromArgb("#526056");
    public Color ResolvedTabBg => SelectedFilter == "resolved" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color ResolvedTabText => SelectedFilter == "resolved" ? Colors.White : Color.FromArgb("#526056");

    public string SummaryText
    {
        get => _summaryText;
        set => SetProperty(ref _summaryText, value);
    }

    public string EmptyMessage
    {
        get => _emptyMessage;
        set => SetProperty(ref _emptyMessage, value);
    }

    public bool IsEmpty
    {
        get => _isEmpty;
        set => SetProperty(ref _isEmpty, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand SelectFilterCommand { get; }
    public ICommand OpenAlertCommand { get; }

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

            var res = await _apiClient.GetAllAlertsAsync(SelectedFilter);
            if (res.IsUnauthorized)
            {
                await _apiClient.LogoutAsync();
                _appState.ResetForLogout();
                await Shell.Current.GoToAsync("//login");
                return;
            }

            if (!res.IsSuccess || res.Data is null)
            {
                IsOffline = res.IsOffline;
                ErrorMessage = res.ErrorMessage;
                IsEmpty = Alerts.Count == 0;
                return;
            }

            if (Alerts.Select(a => (a.Dto.Id, a.Dto.MessageRu, a.Dto.IsResolved))
                .SequenceEqual(res.Data.Select(a => (a.Id, a.MessageRu, a.IsResolved)))
                && Alerts.Count > 0) return;
            Alerts.Clear();
            foreach (var alert in res.Data)
            {
                Alerts.Add(new AlertListItem(alert));
            }

            var activeCount = res.Data.Count(a => !a.IsResolved);
            SummaryText = SelectedFilter switch
            {
                "active" => $"Активных уведомлений: {Alerts.Count}",
                "resolved" => $"Решенных уведомлений: {Alerts.Count}",
                _ => $"Всего: {Alerts.Count} · Активных: {activeCount}"
            };

            EmptyMessage = SelectedFilter == "active"
                ? "Активных тревог нет. Ваши теплицы в безопасности."
                : "По выбранному фильтру уведомлений нет.";

            IsEmpty = Alerts.Count == 0;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
