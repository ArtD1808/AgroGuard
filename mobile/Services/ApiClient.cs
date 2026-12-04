using System.Net.Http.Json;
using System.Text.Json;
using AgroGuard.Mobile.Models;

namespace AgroGuard.Mobile.Services;

public sealed class ApiClient
{
    public const string DefaultEmulatorBaseUrl = "http://10.0.2.2:8000";
    private const string BaseUrlPrefKey = "agroguard_api_base_url";

    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;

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
            PropertyNameCaseInsensitive = true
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
        => SendGetAsync<HealthDto>("/api/health", ct);

    public Task<ApiResult<List<GreenhouseSummaryDto>>> GetGreenhousesAsync(CancellationToken ct = default)
        => SendGetAsync<List<GreenhouseSummaryDto>>("/api/greenhouses", ct);

    public Task<ApiResult<DashboardDto>> GetDashboardAsync(int greenhouseId, CancellationToken ct = default)
        => SendGetAsync<DashboardDto>($"/api/greenhouses/{greenhouseId}/dashboard", ct);

    public Task<ApiResult<HeatGuardDetailDto>> GetHeatGuardAsync(int greenhouseId, CancellationToken ct = default)
        => SendGetAsync<HeatGuardDetailDto>($"/api/greenhouses/{greenhouseId}/heat-guard", ct);

    public Task<ApiResult<GreenhouseDevicesDto>> GetDevicesAsync(int greenhouseId, CancellationToken ct = default)
        => SendGetAsync<GreenhouseDevicesDto>($"/api/greenhouses/{greenhouseId}/devices", ct);

    public Task<ApiResult<List<AlertDto>>> GetGreenhouseAlertsAsync(int greenhouseId, string status = "all", CancellationToken ct = default)
        => SendGetAsync<List<AlertDto>>($"/api/greenhouses/{greenhouseId}/alerts?status={status}", ct);

    public Task<ApiResult<List<AlertDto>>> GetAllAlertsAsync(string status = "all", CancellationToken ct = default)
        => SendGetAsync<List<AlertDto>>($"/api/alerts?status={status}", ct);

    public Task<ApiResult<HistoryDto>> GetHistoryAsync(int greenhouseId, string period = "week", CancellationToken ct = default)
        => SendGetAsync<HistoryDto>($"/api/greenhouses/{greenhouseId}/history?period={period}", ct);

    public Task<ApiResult<List<CropProfileDto>>> GetCropProfilesAsync(CancellationToken ct = default)
        => SendGetAsync<List<CropProfileDto>>("/api/crop-profiles", ct);

    private async Task<ApiResult<T>> SendGetAsync<T>(string relativePath, CancellationToken ct)
    {
        try
        {
            var fullUri = new Uri($"{BaseUrl}{relativePath}");
            using var request = new HttpRequestMessage(HttpMethod.Get, fullUri);
            request.Headers.Add("X-Owner-Id", "1");

            using var response = await _httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var statusCode = (int)response.StatusCode;
                if (statusCode >= 500)
                {
                    return ApiResult<T>.Fail("Сервер или база данных временно недоступны", offline: true);
                }
                return ApiResult<T>.Fail($"Ошибка ответа API ({statusCode})", offline: false);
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
}
