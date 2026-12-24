using System.Collections.ObjectModel;
using System.Windows.Input;
using AgroGuard.Mobile.Models;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class DevicesViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;
    private readonly HashSet<string> _togglingTypes = [];

    private bool _automatic;
    private bool _isRefreshing;
    private bool _hasGreenhouses = true;
    private string _greenhouseTitle = "Устройства";
    private string _modeBannerTitle = "Режим работы";
    private string _modeBannerDescription = "Загрузка состояния теплицы…";
    private string _commandFeedbackText = string.Empty;

    public DevicesViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        Greenhouses = [];
        Devices = [];
        RecentEvents = [];

        ChangeModeCommand = new AsyncRelayCommand(async param =>
        {
            if (param is not string mode || _appState.SelectedGreenhouseId == 0) return;
            var result = await _apiClient.SetModeAsync(_appState.SelectedGreenhouseId, mode);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.ErrorMessage;
                return;
            }
            CommandFeedbackText = string.Empty;
            await FetchDevicesAndEventsAsync();
        });
        RefreshCommand = new AsyncRelayCommand(ManualRefreshAsync);
        SelectGreenhouseCommand = new AsyncRelayCommand(async param =>
        {
            if (param is GreenhouseSummaryDto gh)
            {
                _appState.SelectedGreenhouseId = gh.Id;
                _appState.SelectedGreenhouseName = gh.Name;
                CommandFeedbackText = string.Empty;
                UpdateSelectedPillFlags();
                await LoadAsync();
            }
        });
        ToggleDeviceCommand = new Command<DeviceDto?>(device => _ = ToggleDeviceAsync(device));
    }

    public ObservableCollection<GreenhouseSummaryDto> Greenhouses { get; }
    public ObservableCollection<DeviceDto> Devices { get; }
    public ObservableCollection<DeviceEventDto> RecentEvents { get; }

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

    public string GreenhouseTitle
    {
        get => _greenhouseTitle;
        set => SetProperty(ref _greenhouseTitle, value);
    }

    public string ModeBannerTitle
    {
        get => _modeBannerTitle;
        set => SetProperty(ref _modeBannerTitle, value);
    }

    public string ModeBannerDescription
    {
        get => _modeBannerDescription;
        set => SetProperty(ref _modeBannerDescription, value);
    }

    public string CommandFeedbackText
    {
        get => _commandFeedbackText;
        set
        {
            if (SetProperty(ref _commandFeedbackText, value))
            {
                OnPropertyChanged(nameof(HasCommandFeedback));
            }
        }
    }

    public bool HasCommandFeedback => !string.IsNullOrWhiteSpace(CommandFeedbackText);

    public ICommand ChangeModeCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand SelectGreenhouseCommand { get; }
    public ICommand ToggleDeviceCommand { get; }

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
            var ghList = await _apiClient.GetGreenhousesAsync();
            if (ghList.IsUnauthorized)
            {
                await HandleUnauthorizedAsync();
                return;
            }

            if (!ghList.IsSuccess || ghList.Data is null)
            {
                IsOffline = ghList.IsOffline;
                ErrorMessage = ghList.ErrorMessage;
                return;
            }

            var items = ghList.Data;
            if (items.Count == 0)
            {
                Greenhouses.Clear();
                Devices.Clear();
                RecentEvents.Clear();
                HasGreenhouses = false;
                IsOffline = false;
                GreenhouseTitle = "Устройства";
                return;
            }

            HasGreenhouses = true;

            if (!items.Any(g => g.Id == _appState.SelectedGreenhouseId))
            {
                _appState.SelectedGreenhouseId = items[0].Id;
                _appState.SelectedGreenhouseName = items[0].Name;
            }

            Greenhouses.Clear();
            foreach (var g in items)
            {
                g.IsSelected = g.Id == _appState.SelectedGreenhouseId;
                Greenhouses.Add(g);
            }

            await FetchDevicesAndEventsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ManualRefreshAsync()
    {
        IsRefreshing = true;
        try
        {
            await LoadAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task ToggleDeviceAsync(DeviceDto? device)
    {
        if (device is null || !HasGreenhouses)
        {
            return;
        }

        if (_automatic)
        {
            CommandFeedbackText = "Для управления переключитесь в ручной режим";
            return;
        }

        if (!_togglingTypes.Add(device.DeviceType))
        {
            return;
        }

        device.IsToggling = true;
        ErrorMessage = string.Empty;

        try
        {
            var targetState = !device.IsOn;
            int? durationMinutes = targetState && string.Equals(device.DeviceType, "irrigation", StringComparison.OrdinalIgnoreCase)
                ? 10
                : null;

            var res = await _apiClient.ToggleDeviceAsync(
                _appState.SelectedGreenhouseId,
                device.DeviceType,
                targetState,
                durationMinutes);

            if (res.IsUnauthorized)
            {
                await HandleUnauthorizedAsync();
                return;
            }

            if (!res.IsSuccess || res.Data is null)
            {
                IsOffline = res.IsOffline;
                ErrorMessage = res.ErrorMessage;
                return;
            }

            IsOffline = false;
            device.IsOn = res.Data.IsOn;
            device.AutoOffAt = res.Data.AutoOffAt;
            device.UpdatedAt = res.Data.UpdatedAt;

            var stateWord = res.Data.IsOn ? "ВКЛЮЧЕН" : "ВЫКЛЮЧЕН";
            CommandFeedbackText = $"✓ {res.Data.DisplayName}: {stateWord} · сохранено в БД";

            await FetchDevicesAndEventsAsync();
        }
        finally
        {
            device.IsToggling = false;
            _togglingTypes.Remove(device.DeviceType);
        }
    }

    public async Task PollAsync()
    {
        if (!IsBusy && _togglingTypes.Count == 0)
        {
            if (IsOffline || !HasGreenhouses || _appState.SelectedGreenhouseId == 0)
                await LoadAsync();
            else
                await FetchDevicesAndEventsAsync();
        }
    }

    private async Task FetchDevicesAndEventsAsync()
    {
        int selected = _appState.SelectedGreenhouseId;
        var res = await _apiClient.GetDevicesAsync(selected);
        if (selected != _appState.SelectedGreenhouseId) return;
        if (res.IsUnauthorized)
        {
            await HandleUnauthorizedAsync();
            return;
        }

        if (!res.IsSuccess || res.Data is null)
        {
            IsOffline = res.IsOffline;
            ErrorMessage = res.ErrorMessage;
            return;
        }

        IsOffline = false;
        var payload = res.Data;
        ErrorMessage = string.Empty;
        GreenhouseTitle = $"Устройства · {payload.GreenhouseName}";

        _automatic = payload.Mode == "auto";
        if (_automatic)
        {
            ModeBannerTitle = "Режим: Автоматический (Auto)";
            ModeBannerDescription = "Полив зависит от влажности почвы, вентиляция и обогрев от климата. Лампы работают по расписанию. Для кнопок выберите ручной режим.";
        }
        else
        {
            ModeBannerTitle = "Режим: Ручной (Manual)";
            ModeBannerDescription = "Фермер управляет исполнительными устройствами вручную; критические уведомления M5 остаются активными.";
        }

        Devices.Clear();
        foreach (var d in payload.Devices)
        {
            d.IsToggling = _togglingTypes.Contains(d.DeviceType);
            Devices.Add(d);
        }

        RecentEvents.Clear();
        foreach (var ev in payload.RecentEvents)
        {
            RecentEvents.Add(ev);
        }
    }

    private void UpdateSelectedPillFlags()
    {
        foreach (var gh in Greenhouses)
        {
            gh.IsSelected = gh.Id == _appState.SelectedGreenhouseId;
        }
    }

    private async Task HandleUnauthorizedAsync()
    {
        await _apiClient.LogoutAsync();
        _appState.ResetForLogout();
        await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync("//login"));
    }
}
