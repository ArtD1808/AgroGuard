using System.Collections.ObjectModel;
using System.Windows.Input;
using AgroGuard.Mobile.Models;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class DevicesViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private string _greenhouseTitle = "Управление · Теплица 1";
    private string _modeBannerTitle = "Режим: Автоматический (Auto)";
    private string _modeBannerDescription = "Серверная автоматика M4 и превентивная защита Heat Guard активны даже если телефон офлайн.";

    public DevicesViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        Greenhouses = [];
        Devices = [];
        RecentEvents = [];

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SelectGreenhouseCommand = new AsyncRelayCommand(async param =>
        {
            if (param is GreenhouseSummaryDto gh)
            {
                _appState.SelectedGreenhouseId = gh.Id;
                _appState.SelectedGreenhouseName = gh.Name;
                await LoadAsync();
            }
        });
    }

    public ObservableCollection<GreenhouseSummaryDto> Greenhouses { get; }
    public ObservableCollection<DeviceDto> Devices { get; }
    public ObservableCollection<DeviceEventDto> RecentEvents { get; }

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

    public ICommand RefreshCommand { get; }
    public ICommand SelectGreenhouseCommand { get; }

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
            if (ghList.IsSuccess && ghList.Data is not null)
            {
                Greenhouses.Clear();
                foreach (var g in ghList.Data)
                {
                    Greenhouses.Add(g);
                }
            }

            var res = await _apiClient.GetDevicesAsync(_appState.SelectedGreenhouseId);
            if (!res.IsSuccess || res.Data is null)
            {
                IsOffline = res.IsOffline;
                ErrorMessage = res.ErrorMessage;
                return;
            }

            IsOffline = false;
            var payload = res.Data;
            GreenhouseTitle = $"Устройства · {payload.GreenhouseName}";

            if (payload.Mode == "auto")
            {
                ModeBannerTitle = "Режим: Автоматический (Auto)";
                ModeBannerDescription = "Автоматика M4 активна: капельный полив по влажности почвы и вентиляция по прогнозу Heat Guard.";
            }
            else
            {
                ModeBannerTitle = "Режим: Ручной (Manual)";
                ModeBannerDescription = "Фермер управляет исполнительными устройствами вручную; критические уведомления M5 остаются активными.";
            }

            Devices.Clear();
            foreach (var d in payload.Devices)
            {
                Devices.Add(d);
            }

            RecentEvents.Clear();
            foreach (var ev in payload.RecentEvents)
            {
                RecentEvents.Add(ev);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
