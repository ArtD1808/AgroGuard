using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AgroGuard.Mobile.Models;

namespace AgroGuard.Mobile.Services;

public sealed class ApiClient
{
    public const string DefaultEmulatorBaseUrl = "http://10.0.2.2:8055";
    private const string BaseUrlPrefKey = "agroguard_week5_base_url";
    private const string JwtTokenStorageKey = "agroguard_week5_token";

    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;
    private string? _inMemoryToken;

    public string BaseUrl { get; private set; }

    public ApiClient()
    {
        BaseUrl = Preferences.Default.Get(BaseUrlPrefKey, DefaultEmulatorBaseUrl);
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5)
        };
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public void SetBaseUrl(string url)
    {
        var cleaned = (url ?? string.Empty).Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            cleaned = DefaultEmulatorBaseUrl;
        }
        BaseUrl = cleaned;
        Preferences.Default.Set(BaseUrlPrefKey, BaseUrl);
    }

    public Task<ApiResult<HealthDto>> CheckHealthAsync(CancellationToken ct = default)
        => SendAsync<HealthDto>(HttpMethod.Get, "/api/health", requiresAuth: false, ct: ct);

    public async Task<ApiResult<LoginResponseDto>> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var body = new LoginRequestDto
        {
            Username = username,
            Password = password
        };

        var result = await SendAsync<LoginResponseDto>(HttpMethod.Post, "/api/auth/login", body, requiresAuth: false, ct);
        if (result.IsSuccess && result.Data is not null && !string.IsNullOrWhiteSpace(result.Data.AccessToken))
        {
            await SaveTokenAsync(result.Data.AccessToken);
        }
        return result;
    }

    public Task LogoutAsync() => ClearTokenAsync();

    public async Task<bool> HasSavedTokenAsync()
        => !string.IsNullOrWhiteSpace(await GetTokenAsync());

    public Task<ApiResult<UserDto>> GetMeAsync(CancellationToken ct = default)
        => SendAsync<UserDto>(HttpMethod.Get, "/api/auth/me", requiresAuth: true, ct: ct);

    public Task<ApiResult<List<GreenhouseSummaryDto>>> GetGreenhousesAsync(CancellationToken ct = default)
        => SendAsync<List<GreenhouseSummaryDto>>(HttpMethod.Get, "/api/greenhouses", requiresAuth: true, ct: ct);

    public Task<ApiResult<DashboardDto>> GetDashboardAsync(int greenhouseId, CancellationToken ct = default)
        => SendAsync<DashboardDto>(HttpMethod.Get, $"/api/greenhouses/{greenhouseId}/dashboard", requiresAuth: true, ct: ct);

    public Task<ApiResult<HeatGuardDetailDto>> GetHeatGuardAsync(int greenhouseId, CancellationToken ct = default)
        => SendAsync<HeatGuardDetailDto>(HttpMethod.Get, $"/api/greenhouses/{greenhouseId}/heat-guard", requiresAuth: true, ct: ct);

    public Task<ApiResult<GreenhouseDevicesDto>> GetDevicesAsync(int greenhouseId, CancellationToken ct = default)
        => SendAsync<GreenhouseDevicesDto>(HttpMethod.Get, $"/api/greenhouses/{greenhouseId}/devices", requiresAuth: true, ct: ct);

    public Task<ApiResult<DeviceToggleResponseDto>> ToggleDeviceAsync(
        int greenhouseId,
        string deviceType,
        bool isOn,
        int? durationMinutes = null,
        CancellationToken ct = default)
    {
        var body = new DeviceToggleRequestDto
        {
            IsOn = isOn,
            DurationMinutes = durationMinutes
        };
        return SendAsync<DeviceToggleResponseDto>(
            HttpMethod.Post,
            $"/api/greenhouses/{greenhouseId}/devices/{deviceType}",
            body,
            requiresAuth: true,
            ct);
    }

    public Task<ApiResult<List<AlertDto>>> GetGreenhouseAlertsAsync(int greenhouseId, string status = "all", CancellationToken ct = default)
        => SendAsync<List<AlertDto>>(HttpMethod.Get, $"/api/greenhouses/{greenhouseId}/alerts?status={status}", requiresAuth: true, ct: ct);

    public Task<ApiResult<List<AlertDto>>> GetAllAlertsAsync(string status = "all", CancellationToken ct = default)
        => SendAsync<List<AlertDto>>(HttpMethod.Get, $"/api/alerts?status={status}", requiresAuth: true, ct: ct);

    public Task<ApiResult<HistoryDto>> GetHistoryAsync(int greenhouseId, string period = "week", CancellationToken ct = default)
        => SendAsync<HistoryDto>(HttpMethod.Get, $"/api/greenhouses/{greenhouseId}/history?period={period}", requiresAuth: true, ct: ct);

    public Task<ApiResult<List<CropProfileDto>>> GetCropProfilesAsync(CancellationToken ct = default)
        => SendAsync<List<CropProfileDto>>(HttpMethod.Get, "/api/crop-profiles", requiresAuth: true, ct: ct);

    public Task<ApiResult<ClimateSettings>> ReadSettingsAsync(int id) =>
        SendAsync<ClimateSettings>(HttpMethod.Get, $"/api/greenhouses/{id}/settings");

    public Task<ApiResult<ClimateSettings>> SaveSettingsAsync(int id, ClimateSettings settings) =>
        SendAsync<ClimateSettings>(HttpMethod.Put, $"/api/greenhouses/{id}/settings", settings);

    public Task<ApiResult<JsonElement>> SetModeAsync(int id, string mode) =>
        SendAsync<JsonElement>(HttpMethod.Patch, $"/api/greenhouses/{id}/mode", new { mode });

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string relativePath,
        object? body = null,
        bool requiresAuth = true,
        CancellationToken ct = default)
    {
        try
        {
            var fullUri = new Uri($"{BaseUrl}{relativePath}");
            using var request = new HttpRequestMessage(method, fullUri);

            if (requiresAuth)
            {
                var token = await GetTokenAsync();
                if (string.IsNullOrWhiteSpace(token))
                {
                    return ApiResult<T>.Fail("Требуется авторизация", offline: false, unauthorized: true);
                }
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            if (body is not null)
            {
                request.Content = JsonContent.Create(body, options: _jsonOptions);
            }

            using var response = await _httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                var detail = await TryExtractDetailAsync(response, ct);

                if (statusCode == 401)
                {
                    if (requiresAuth)
                    {
                        await ClearTokenAsync();
                    }
                    return ApiResult<T>.Fail(detail ?? "Требуется авторизация", offline: false, unauthorized: true);
                }

                if (statusCode >= 500)
                {
                    return ApiResult<T>.Fail(detail ?? "Сервер или база данных временно недоступны", offline: true);
                }

                return ApiResult<T>.Fail(detail ?? $"Ошибка ответа API ({statusCode})", offline: false);
            }

            var payload = await response.Content.ReadFromJsonAsync<T>(_jsonOptions, ct);
            if (payload is null)
            {
                return ApiResult<T>.Fail("Пустой ответ от сервера", offline: false);
            }

            return ApiResult<T>.Ok(payload);
        }
        catch (TaskCanceledException)
        {
            return ApiResult<T>.Fail("Превышено время ожидания ответа от сервера (таймаут 5 с)", offline: true);
        }
        catch (HttpRequestException)
        {
            return ApiResult<T>.Fail("Нет связи с сервером AgroGuard API", offline: true);
        }
        catch (Exception ex)
        {
            return ApiResult<T>.Fail($"Ошибка соединения: {ex.Message}", offline: true);
        }
    }

    private static async Task<string?> TryExtractDetailAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var raw = await response.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("detail", out var detailProp) &&
                detailProp.ValueKind == JsonValueKind.String)
            {
                var detail = detailProp.GetString();
                if (!string.IsNullOrWhiteSpace(detail))
                {
                    return detail;
                }
            }
        }
        catch
        {
        }
        return null;
    }

    private async Task SaveTokenAsync(string token)
    {
        _inMemoryToken = token;
        try
        {
            await SecureStorage.Default.SetAsync(JwtTokenStorageKey, token);
        }
        catch
        {
        }
    }

    private async Task<string?> GetTokenAsync()
    {
        if (!string.IsNullOrWhiteSpace(_inMemoryToken))
        {
            return _inMemoryToken;
        }
        try
        {
            _inMemoryToken = await SecureStorage.Default.GetAsync(JwtTokenStorageKey);
        }
        catch
        {
        }
        return _inMemoryToken;
    }

    private Task ClearTokenAsync()
    {
        _inMemoryToken = null;
        try
        {
            SecureStorage.Default.Remove(JwtTokenStorageKey);
        }
        catch
        {
        }
        return Task.CompletedTask;
    }
}
