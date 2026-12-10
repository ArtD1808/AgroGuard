using System.Windows.Input;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class LoginViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private string _username = "serik.abenov";
    private string _password = string.Empty;
    private string _apiBaseUrl;
    private string _connectionHint = "Эмулятор Android: http://10.0.2.2:8000 · USB adb reverse: http://127.0.0.1:8000";

    public LoginViewModel(ApiClient apiClient, AppState appState)
    {
        _apiClient = apiClient;
        _appState = appState;
        _apiBaseUrl = _apiClient.BaseUrl;

        LoginCommand = new AsyncRelayCommand(SignInAsync);
        UseEmulatorUrlCommand = new Command(() =>
        {
            ApiBaseUrl = "http://10.0.2.2:8000";
            _apiClient.SetBaseUrl(ApiBaseUrl);
        });
        UseUsbUrlCommand = new Command(() =>
        {
            ApiBaseUrl = "http://127.0.0.1:8000";
            _apiClient.SetBaseUrl(ApiBaseUrl);
        });
    }

    public string Username
    {
        get => _username;
        set
        {
            if (SetProperty(ref _username, value))
            {
                ErrorMessage = string.Empty;
            }
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            if (SetProperty(ref _password, value))
            {
                ErrorMessage = string.Empty;
            }
        }
    }

    public string ApiBaseUrl
    {
        get => _apiBaseUrl;
        set => SetProperty(ref _apiBaseUrl, value);
    }

    public string ConnectionHint
    {
        get => _connectionHint;
        set => SetProperty(ref _connectionHint, value);
    }

    public string LoginButtonText => IsBusy ? "Выполняется вход..." : "Войти в AgroGuard";

    public ICommand LoginCommand { get; }
    public ICommand UseEmulatorUrlCommand { get; }
    public ICommand UseUsbUrlCommand { get; }

    private async Task SignInAsync()
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = string.Empty;
        IsOffline = false;

        var trimmedUser = (Username ?? string.Empty).Trim();
        var rawPass = Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(trimmedUser) || string.IsNullOrWhiteSpace(rawPass))
        {
            ErrorMessage = "Введите логин и пароль фермера.";
            return;
        }

        IsBusy = true;
        OnPropertyChanged(nameof(LoginButtonText));

        try
        {
            _apiClient.SetBaseUrl(ApiBaseUrl);
            var result = await _apiClient.LoginAsync(trimmedUser, rawPass);
            if (!result.IsSuccess || result.Data is null)
            {
                IsOffline = result.IsOffline;
                ErrorMessage = string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? "Неверный логин или пароль."
                    : result.ErrorMessage;
                return;
            }

            var user = result.Data.User;
            _appState.FarmerFullName = user.FullName;
            _appState.CurrentUsername = user.Username;
            _appState.TempUnit = string.IsNullOrWhiteSpace(user.TempUnit) ? "C" : user.TempUnit;
            _appState.Language = string.IsNullOrWhiteSpace(user.Language) ? "ru" : user.Language;
            _appState.SelectedGreenhouseId = 0;
            _appState.SelectedGreenhouseName = string.Empty;
            _appState.LastCachedDashboard = null;

            Password = string.Empty;
            await Shell.Current.GoToAsync("//main/dashboard");
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(LoginButtonText));
        }
    }
}
