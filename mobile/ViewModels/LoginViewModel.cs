using System.Windows.Input;
using AgroGuard.Mobile.Services;

namespace AgroGuard.Mobile.ViewModels;

public sealed class LoginViewModel : BaseViewModel
{
    private readonly ApiClient _apiClient;
    private readonly AppState _appState;

    private string _username = "serik.abenov";
    private string _password = "StrongPassword123";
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
        TriggerDemoErrorCommand = new Command(() =>
        {
            ErrorMessage = "Неверный логин или пароль. Проверьте данные и повторите попытку.";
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

    public ICommand LoginCommand { get; }
    public ICommand UseEmulatorUrlCommand { get; }
    public ICommand UseUsbUrlCommand { get; }
    public ICommand TriggerDemoErrorCommand { get; }

    private async Task SignInAsync()
    {
        ErrorMessage = string.Empty;
        var trimmedUser = (Username ?? string.Empty).Trim();
        var trimmedPass = (Password ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(trimmedUser) || string.IsNullOrWhiteSpace(trimmedPass))
        {
            ErrorMessage = "Введите логин и пароль фермера.";
            return;
        }

        if (!string.Equals(trimmedUser, "serik.abenov", StringComparison.OrdinalIgnoreCase) || trimmedPass.Length < 4)
        {
            ErrorMessage = "Неверный логин или пароль. Проверьте данные и повторите попытку.";
            return;
        }

        IsBusy = true;
        try
        {
            _apiClient.SetBaseUrl(ApiBaseUrl);
            _appState.CurrentUsername = trimmedUser;
            await Shell.Current.GoToAsync("//main/dashboard");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
