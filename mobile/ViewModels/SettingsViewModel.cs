using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using AgroGuard.Mobile.Models;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class CropProfileOption
{
    public CropProfileOption(CropProfileDto dto, bool isSelected, string language)
    {
        Dto = dto;
        IsSelected = isSelected;
        DisplayName = language == "kz" && !string.IsNullOrWhiteSpace(dto.NameKz) ? dto.NameKz : dto.NameRu;
    }

    public CropProfileDto Dto { get; }
    public string Code => Dto.Code;
    public string DisplayName { get; }
    public string SummaryRange => Dto.SummaryRange;
    public bool IsSelected { get; }
    public Color CardBg => IsSelected ? Color.FromArgb("#E8F1E9") : Colors.White;
    public Color CardBorder => IsSelected ? Color.FromArgb("#1B5E20") : Color.FromArgb("#D5E0D6");
    public Color TitleColor => IsSelected ? Color.FromArgb("#1B5E20") : Color.FromArgb("#1A1F1C");
}

public sealed class SettingsViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private List<CropProfileDto> _rawProfiles = [];
    private string _selectedProfileCode = "tomatoes";
    private string _farmerDisplay = string.Empty;
    private string _usernameDisplay = string.Empty;
    private string _tempMinInput = "18";
    private string _tempMaxInput = "30";
    private string _soilMinInput = "45";
    private string _wateringMinInput = "10";
    private string _lightScheduleText = "06:00 - 20:00";
    private string _validationError = string.Empty;
    private string _statusMessage = string.Empty;
    private string _apiUrlInput = string.Empty;
    private string _apiStatusMessage = string.Empty;
    private bool _isApiStatusError;

    public SettingsViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;

        CropProfiles = [];
        _apiUrlInput = _apiClient.BaseUrl;

        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SelectCropProfileCommand = new AsyncRelayCommand(param =>
        {
            if (param is CropProfileOption option)
            {
                ApplyCropProfile(option.Dto);
            }
            return Task.CompletedTask;
        });
        TestInvalidSoilCommand = new AsyncRelayCommand(() =>
        {
            SoilMinInput = "-50";
            return ValidateAndSaveThresholdsAsync();
        });
        SaveThresholdsCommand = new AsyncRelayCommand(ValidateAndSaveThresholdsAsync);
        SetTempUnitCommand = new AsyncRelayCommand(param =>
        {
            if (param is string unit && (unit == "C" || unit == "F"))
            {
                _appState.TempUnit = unit;
                NotifyUnitAndLangChanged();
                StatusMessage = $"Выбрано °{unit}. Нажмите «Сохранить настройки».";
                ValidationError = string.Empty;
            }
            return Task.CompletedTask;
        });
        SetLanguageCommand = new AsyncRelayCommand(param =>
        {
            if (param is string lang && (lang == "ru" || lang == "kz"))
            {
                _appState.Language = lang;
                NotifyUnitAndLangChanged();
                RebuildProfileOptions();
                StatusMessage = lang == "kz" ? "Язык интерфейса: KZ (Қазақша)." : "Язык интерфейса: RU (Русский).";
                ValidationError = string.Empty;
            }
            return Task.CompletedTask;
        });
        SaveApiUrlCommand = new AsyncRelayCommand(() =>
        {
            _apiClient.SetBaseUrl(ApiUrlInput);
            ApiUrlInput = _apiClient.BaseUrl;
            IsApiStatusError = false;
            ApiStatusMessage = $"URL API сохранен: {_apiClient.BaseUrl}";
            return Task.CompletedTask;
        });
        TestHealthCommand = new AsyncRelayCommand(TestHealthAsync);
        LogoutCommand = new AsyncRelayCommand(LogoutAsync);
    }

    public ObservableCollection<CropProfileOption> CropProfiles { get; }

    public string FarmerDisplay
    {
        get => _farmerDisplay;
        set => SetProperty(ref _farmerDisplay, value);
    }

    public string UsernameDisplay
    {
        get => _usernameDisplay;
        set => SetProperty(ref _usernameDisplay, value);
    }

    public string TempMinInput
    {
        get => _tempMinInput;
        set => SetProperty(ref _tempMinInput, value);
    }

    public string TempMaxInput
    {
        get => _tempMaxInput;
        set => SetProperty(ref _tempMaxInput, value);
    }

    public string SoilMinInput
    {
        get => _soilMinInput;
        set => SetProperty(ref _soilMinInput, value);
    }

    public string WateringMinInput
    {
        get => _wateringMinInput;
        set => SetProperty(ref _wateringMinInput, value);
    }

    public string LightScheduleText
    {
        get => _lightScheduleText;
        set => SetProperty(ref _lightScheduleText, value);
    }

    public string ValidationError
    {
        get => _validationError;
        set
        {
            if (SetProperty(ref _validationError, value))
            {
                OnPropertyChanged(nameof(HasValidationError));
            }
        }
    }

    public bool HasValidationError => !string.IsNullOrWhiteSpace(ValidationError);

    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatusMessage));
            }
        }
    }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public string ApiUrlInput
    {
        get => _apiUrlInput;
        set => SetProperty(ref _apiUrlInput, value);
    }

    public string ApiStatusMessage
    {
        get => _apiStatusMessage;
        set
        {
            if (SetProperty(ref _apiStatusMessage, value))
            {
                OnPropertyChanged(nameof(HasApiStatusMessage));
                OnPropertyChanged(nameof(ApiStatusBg));
                OnPropertyChanged(nameof(ApiStatusBorder));
                OnPropertyChanged(nameof(ApiStatusText));
            }
        }
    }

    public bool IsApiStatusError
    {
        get => _isApiStatusError;
        set
        {
            if (SetProperty(ref _isApiStatusError, value))
            {
                OnPropertyChanged(nameof(ApiStatusBg));
                OnPropertyChanged(nameof(ApiStatusBorder));
                OnPropertyChanged(nameof(ApiStatusText));
            }
        }
    }

    public bool HasApiStatusMessage => !string.IsNullOrWhiteSpace(ApiStatusMessage);
    public Color ApiStatusBg => IsApiStatusError ? Color.FromArgb("#FDECEC") : Color.FromArgb("#E8F1E9");
    public Color ApiStatusBorder => IsApiStatusError ? Color.FromArgb("#D32F2F") : Color.FromArgb("#1B5E20");
    public Color ApiStatusText => IsApiStatusError ? Color.FromArgb("#D32F2F") : Color.FromArgb("#1B5E20");

    public Color UnitCBg => _appState.TempUnit == "C" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color UnitCText => _appState.TempUnit == "C" ? Colors.White : Color.FromArgb("#526056");
    public Color UnitFBg => _appState.TempUnit == "F" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color UnitFText => _appState.TempUnit == "F" ? Colors.White : Color.FromArgb("#526056");

    public Color LangRuBg => _appState.Language != "kz" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color LangRuText => _appState.Language != "kz" ? Colors.White : Color.FromArgb("#526056");
    public Color LangKzBg => _appState.Language == "kz" ? Color.FromArgb("#1B5E20") : Colors.Transparent;
    public Color LangKzText => _appState.Language == "kz" ? Colors.White : Color.FromArgb("#526056");

    public ICommand RefreshCommand { get; }
    public ICommand SelectCropProfileCommand { get; }
    public ICommand TestInvalidSoilCommand { get; }
    public ICommand SaveThresholdsCommand { get; }
    public ICommand SetTempUnitCommand { get; }
    public ICommand SetLanguageCommand { get; }
    public ICommand SaveApiUrlCommand { get; }
    public ICommand TestHealthCommand { get; }
    public ICommand LogoutCommand { get; }

    public async Task LoadAsync()
    {
        FarmerDisplay = string.IsNullOrWhiteSpace(_appState.FarmerFullName) ? "Фермер AgroGuard" : _appState.FarmerFullName;
        UsernameDisplay = string.IsNullOrWhiteSpace(_appState.CurrentUsername) ? "не авторизован" : $"@{_appState.CurrentUsername}";
        ApiUrlInput = _apiClient.BaseUrl;
        NotifyUnitAndLangChanged();

        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            IsOffline = false;

            var res = await _apiClient.GetCropProfilesAsync();
            if (res.IsUnauthorized)
            {
                await LogoutAsync();
                return;
            }

            if (!res.IsSuccess || res.Data is null)
            {
                IsOffline = res.IsOffline;
                ErrorMessage = res.ErrorMessage;
                return;
            }

            _rawProfiles = res.Data;
            if (_rawProfiles.Count > 0 && !_rawProfiles.Any(p => p.Code == _selectedProfileCode))
            {
                _selectedProfileCode = _rawProfiles[0].Code;
            }

            RebuildProfileOptions();

            var current = await _apiClient.ReadSettingsAsync(_appState.SelectedGreenhouseId);
            if (current.Data is not { } data)
            {
                IsOffline = current.IsOffline;
                ValidationError = current.ErrorMessage;
                return;
            }
            TempMinInput = data.Low.ToString("0.#", CultureInfo.InvariantCulture);
            TempMaxInput = data.High.ToString("0.#", CultureInfo.InvariantCulture);
            SoilMinInput = data.Soil.ToString("0.#", CultureInfo.InvariantCulture);
            WateringMinInput = data.Minutes.ToString(CultureInfo.InvariantCulture);
            LightScheduleText = $"{data.Start:00}:00 - {data.End:00}:00";
            _appState.TempUnit = data.Unit;
            NotifyUnitAndLangChanged();
            ValidationError = string.Empty;
            StatusMessage = $"{_appState.SelectedGreenhouseName} · настройки из базы";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyCropProfile(CropProfileDto profile)
    {
        _selectedProfileCode = profile.Code;
        LoadProfileInputs(profile);
        RebuildProfileOptions();
        ValidationError = string.Empty;
        var name = _appState.Language == "kz" && !string.IsNullOrWhiteSpace(profile.NameKz) ? profile.NameKz : profile.NameRu;
        StatusMessage = $"Предпросмотр профиля «{name}» загружен в поля порогов.";
    }

    private void LoadProfileInputs(CropProfileDto profile)
    {
        TempMinInput = profile.OptTempMin.ToString("0.#", CultureInfo.InvariantCulture);
        TempMaxInput = profile.OptTempMax.ToString("0.#", CultureInfo.InvariantCulture);
        SoilMinInput = profile.OptSoilMin.ToString("0.#", CultureInfo.InvariantCulture);
        WateringMinInput = profile.DefaultWateringMin.ToString(CultureInfo.InvariantCulture);
        LightScheduleText = $"{profile.LightHoursStart:00}:00 - {profile.LightHoursEnd:00}:00";
    }

    private void RebuildProfileOptions()
    {
        CropProfiles.Clear();
        foreach (var profile in _rawProfiles)
        {
            CropProfiles.Add(new CropProfileOption(profile, profile.Code == _selectedProfileCode, _appState.Language));
        }
    }

    private async Task ValidateAndSaveThresholdsAsync()
    {
        StatusMessage = string.Empty;
        ValidationError = string.Empty;

        if (IsBusy || IsOffline)
        {
            ValidationError = "Дождитесь загрузки настроек теплицы";
            return;
        }
        if (!TryParseDouble(SoilMinInput, out var soilMin) || soilMin < 0 || soilMin > 100)
        {
            ValidationError = $"Ошибка валидации: влажность почвы должна быть от 0% до 100% (введено {SoilMinInput}%).";
            return;
        }

        if (!TryParseDouble(TempMinInput, out var tempMin) || !TryParseDouble(TempMaxInput, out var tempMax) || tempMin >= tempMax)
        {
            ValidationError = "Ошибка валидации: минимальная температура должна быть меньше максимальной.";
            return;
        }

        if (!int.TryParse(WateringMinInput.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var wateringMin) || wateringMin < 1 || wateringMin > 60)
        {
            ValidationError = "Ошибка валидации: длительность полива должна быть от 1 до 60 мин.";
            return;
        }

        string[] hours = LightScheduleText.Split('-', StringSplitOptions.TrimEntries);
        if (hours.Length != 2 || !TimeOnly.TryParseExact(hours[0], "HH:mm", out var start)
            || !TimeOnly.TryParseExact(hours[1], "HH:mm", out var end)
            || start.Minute != 0 || end.Minute != 0 || start == end)
        {
            ValidationError = "Укажите два разных целых часа, например 06:00 - 20:00";
            return;
        }
        if (!double.IsFinite(tempMin) || !double.IsFinite(tempMax) || !double.IsFinite(soilMin)
            || tempMin < -40 || tempMax > 80
            || new[] { tempMin, tempMax, soilMin }.Any(v => Math.Round(v, 1) != v))
        {
            ValidationError = "Температура от −40 до 80 °C. Допустим один знак после запятой.";
            return;
        }
        var data = new ClimateSettings(tempMin, tempMax, soilMin, wateringMin,
            start.Hour, end.Hour, _appState.TempUnit);
        var result = await _apiClient.SaveSettingsAsync(_appState.SelectedGreenhouseId, data);
        if (!result.IsSuccess)
        {
            ValidationError = result.ErrorMessage;
            return;
        }
        StatusMessage = $"Сохранено · почва от {soilMin}% · полив {wateringMin} мин · °{data.Unit}";
    }

    private async Task TestHealthAsync()
    {
        _apiClient.SetBaseUrl(ApiUrlInput);
        ApiUrlInput = _apiClient.BaseUrl;
        var res = await _apiClient.CheckHealthAsync();
        if (res.IsSuccess && res.Data is not null)
        {
            IsApiStatusError = false;
            ApiStatusMessage = $"Связь OK: {res.Data.Status} (БД: {res.Data.Database})";
        }
        else
        {
            IsApiStatusError = true;
            ApiStatusMessage = res.ErrorMessage;
        }
    }

    private async Task LogoutAsync()
    {
        await _apiClient.LogoutAsync();
        _appState.ResetForLogout();
        await Shell.Current.GoToAsync("//login");
    }

    private void NotifyUnitAndLangChanged()
    {
        OnPropertyChanged(nameof(UnitCBg));
        OnPropertyChanged(nameof(UnitCText));
        OnPropertyChanged(nameof(UnitFBg));
        OnPropertyChanged(nameof(UnitFText));
        OnPropertyChanged(nameof(LangRuBg));
        OnPropertyChanged(nameof(LangRuText));
        OnPropertyChanged(nameof(LangKzBg));
        OnPropertyChanged(nameof(LangKzText));
    }

    private static bool TryParseDouble(string raw, out double value)
    {
        var normalized = (raw ?? string.Empty).Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
