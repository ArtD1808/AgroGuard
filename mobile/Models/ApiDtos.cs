using System.Text.Json.Serialization;

namespace AgroGuard.Mobile.Models;

public sealed class HealthDto
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("database")]
    public string Database { get; set; } = string.Empty;
}

public sealed class CropProfileDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("name_ru")]
    public string NameRu { get; set; } = string.Empty;

    [JsonPropertyName("name_kz")]
    public string NameKz { get; set; } = string.Empty;

    [JsonPropertyName("opt_temp_min")]
    public double OptTempMin { get; set; }

    [JsonPropertyName("opt_temp_max")]
    public double OptTempMax { get; set; }

    [JsonPropertyName("opt_humidity_min")]
    public double OptHumidityMin { get; set; }

    [JsonPropertyName("opt_humidity_max")]
    public double OptHumidityMax { get; set; }

    [JsonPropertyName("opt_soil_min")]
    public double OptSoilMin { get; set; }

    [JsonPropertyName("opt_soil_max")]
    public double OptSoilMax { get; set; }

    [JsonPropertyName("light_hours_start")]
    public int LightHoursStart { get; set; }

    [JsonPropertyName("light_hours_end")]
    public int LightHoursEnd { get; set; }

    [JsonPropertyName("default_watering_min")]
    public int DefaultWateringMin { get; set; }

    [JsonIgnore]
    public string SummaryRange => $"{OptTempMin:0}-{OptTempMax:0} °C · Почва {OptSoilMin:0}-{OptSoilMax:0}%";
}

public sealed class GreenhouseSummaryDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("area_sqm")]
    public double AreaSqm { get; set; }

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "auto";

    [JsonPropertyName("crop_profile")]
    public string CropProfile { get; set; } = string.Empty;

    [JsonPropertyName("crop_name_ru")]
    public string CropNameRu { get; set; } = string.Empty;

    [JsonPropertyName("crop_name_kz")]
    public string CropNameKz { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "ok";

    [JsonPropertyName("air_temp_c")]
    public double AirTempC { get; set; }

    [JsonPropertyName("soil_moisture_pct")]
    public double SoilMoisturePct { get; set; }

    [JsonPropertyName("recorded_at")]
    public DateTimeOffset? RecordedAt { get; set; }
}

public sealed class ReadingsDto
{
    [JsonPropertyName("air_temp_c")]
    public double AirTempC { get; set; }

    [JsonPropertyName("air_humidity_pct")]
    public double AirHumidityPct { get; set; }

    [JsonPropertyName("soil_moisture_pct")]
    public double SoilMoisturePct { get; set; }

    [JsonPropertyName("light_lux")]
    public int LightLux { get; set; }
}

public sealed class ThresholdsDto
{
    [JsonPropertyName("air_temp_min")]
    public double AirTempMin { get; set; }

    [JsonPropertyName("air_temp_max")]
    public double AirTempMax { get; set; }

    [JsonPropertyName("air_humidity_min")]
    public double AirHumidityMin { get; set; }

    [JsonPropertyName("air_humidity_max")]
    public double AirHumidityMax { get; set; }

    [JsonPropertyName("soil_moisture_min")]
    public double SoilMoistureMin { get; set; }

    [JsonPropertyName("soil_moisture_max")]
    public double SoilMoistureMax { get; set; }

    [JsonPropertyName("light_lux_min")]
    public int LightLuxMin { get; set; }
}

public sealed class HeatGuardCompactDto
{
    [JsonPropertyName("risk_level")]
    public string RiskLevel { get; set; } = "safe";

    [JsonPropertyName("eta_minutes")]
    public int? EtaMinutes { get; set; }

    [JsonPropertyName("slope_c_per_min")]
    public double SlopeCPerMin { get; set; }

    [JsonPropertyName("r_squared")]
    public double RSquared { get; set; }

    [JsonPropertyName("predicted_temp_2h_c")]
    public double PredictedTemp2hC { get; set; }

    [JsonPropertyName("is_learning")]
    public bool IsLearning { get; set; }
}

public sealed class DashboardDto
{
    [JsonPropertyName("greenhouse_id")]
    public int GreenhouseId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("area_sqm")]
    public double AreaSqm { get; set; }

    [JsonPropertyName("crop_profile")]
    public string CropProfile { get; set; } = string.Empty;

    [JsonPropertyName("crop_name_ru")]
    public string CropNameRu { get; set; } = string.Empty;

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "auto";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "ok";

    [JsonPropertyName("status_message_ru")]
    public string StatusMessageRu { get; set; } = string.Empty;

    [JsonPropertyName("recorded_at")]
    public DateTimeOffset RecordedAt { get; set; }

    [JsonPropertyName("readings")]
    public ReadingsDto Readings { get; set; } = new();

    [JsonPropertyName("thresholds")]
    public ThresholdsDto Thresholds { get; set; } = new();

    [JsonPropertyName("heat_guard")]
    public HeatGuardCompactDto HeatGuard { get; set; } = new();
}

public sealed class DeviceDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("greenhouse_id")]
    public int GreenhouseId { get; set; }

    [JsonPropertyName("device_type")]
    public string DeviceType { get; set; } = string.Empty;

    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("is_on")]
    public bool IsOn { get; set; }

    [JsonPropertyName("auto_off_at")]
    public DateTimeOffset? AutoOffAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonIgnore]
    public string StateLabel => IsOn ? "ON" : "OFF";

    [JsonIgnore]
    public Color BadgeBackground => IsOn ? Color.FromArgb("#1B5E20") : Color.FromArgb("#E8F1E9");

    [JsonIgnore]
    public Color BadgeTextColor => IsOn ? Colors.White : Color.FromArgb("#526056");

    [JsonIgnore]
    public string SubtitleText => IsOn
        ? $"Включено · обновлено {UpdatedAt.ToLocalTime():HH:mm}"
        : $"Выключено · обновлено {UpdatedAt.ToLocalTime():HH:mm}";
}

public sealed class DeviceEventDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("device_id")]
    public int DeviceId { get; set; }

    [JsonPropertyName("device_type")]
    public string DeviceType { get; set; } = string.Empty;

    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("new_state")]
    public bool NewState { get; set; }

    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("note")]
    public string? Note { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonIgnore]
    public string TimeFormatted => CreatedAt.ToLocalTime().ToString("dd.MM HH:mm");

    [JsonIgnore]
    public string ActionSummary => $"{TimeFormatted} · {DisplayName} -> {(NewState ? "ON" : "OFF")}";

    [JsonIgnore]
    public string SourceBadge => Source.ToUpperInvariant();
}

public sealed class GreenhouseDevicesDto
{
    [JsonPropertyName("greenhouse_id")]
    public int GreenhouseId { get; set; }

    [JsonPropertyName("greenhouse_name")]
    public string GreenhouseName { get; set; } = string.Empty;

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "auto";

    [JsonPropertyName("devices")]
    public List<DeviceDto> Devices { get; set; } = [];

    [JsonPropertyName("recent_events")]
    public List<DeviceEventDto> RecentEvents { get; set; } = [];
}

public sealed class AlertDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("greenhouse_id")]
    public int GreenhouseId { get; set; }

    [JsonPropertyName("greenhouse_name")]
    public string GreenhouseName { get; set; } = string.Empty;

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "warning";

    [JsonPropertyName("alert_type")]
    public string AlertType { get; set; } = string.Empty;

    [JsonPropertyName("message_ru")]
    public string MessageRu { get; set; } = string.Empty;

    [JsonPropertyName("is_resolved")]
    public bool IsResolved { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("resolved_at")]
    public DateTimeOffset? ResolvedAt { get; set; }

    [JsonIgnore]
    public string BadgeText => IsResolved
        ? "РЕШЕНО"
        : Severity == "critical" ? "КРИТИЧНО" : "ВНИМАНИЕ";

    [JsonIgnore]
    public Color BadgeColor => IsResolved
        ? Color.FromArgb("#1B5E20")
        : Severity == "critical" ? Color.FromArgb("#D32F2F") : Color.FromArgb("#E67E22");

    [JsonIgnore]
    public Color CardFill => IsResolved
        ? Color.FromArgb("#FFFFFF")
        : Severity == "critical" ? Color.FromArgb("#FDECEC") : Color.FromArgb("#FDF2E6");

    [JsonIgnore]
    public Color BorderStroke => IsResolved
        ? Color.FromArgb("#D5E0D6")
        : Severity == "critical" ? Color.FromArgb("#D32F2F") : Color.FromArgb("#E67E22");

    [JsonIgnore]
    public string TimeText => CreatedAt.ToLocalTime().ToString("dd.MM HH:mm");
}

public sealed class HistoryThresholdsDto
{
    [JsonPropertyName("air_temp_min")]
    public double AirTempMin { get; set; }

    [JsonPropertyName("air_temp_max")]
    public double AirTempMax { get; set; }

    [JsonPropertyName("soil_moisture_min")]
    public double SoilMoistureMin { get; set; }

    [JsonPropertyName("soil_moisture_max")]
    public double SoilMoistureMax { get; set; }
}

public sealed class HistorySummaryDto
{
    [JsonPropertyName("max_air_temp_c")]
    public double MaxAirTempC { get; set; }

    [JsonPropertyName("min_soil_moisture_pct")]
    public double MinSoilMoisturePct { get; set; }

    [JsonPropertyName("dry_readings_count")]
    public int DryReadingsCount { get; set; }

    [JsonPropertyName("overheat_readings_count")]
    public int OverheatReadingsCount { get; set; }
}

public sealed class HistoryPointDto
{
    [JsonPropertyName("recorded_at")]
    public DateTimeOffset RecordedAt { get; set; }

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("air_temp_c")]
    public double AirTempC { get; set; }

    [JsonPropertyName("air_humidity_pct")]
    public double AirHumidityPct { get; set; }

    [JsonPropertyName("soil_moisture_pct")]
    public double SoilMoisturePct { get; set; }

    [JsonPropertyName("light_lux")]
    public int LightLux { get; set; }

    [JsonPropertyName("is_dry_soil")]
    public bool IsDrySoil { get; set; }

    [JsonPropertyName("is_overheat")]
    public bool IsOverheat { get; set; }
}

public sealed class DrySoilIntervalDto
{
    [JsonPropertyName("start_at")]
    public DateTimeOffset StartAt { get; set; }

    [JsonPropertyName("end_at")]
    public DateTimeOffset EndAt { get; set; }

    [JsonPropertyName("min_soil_moisture_pct")]
    public double MinSoilMoisturePct { get; set; }

    [JsonPropertyName("summary_ru")]
    public string SummaryRu { get; set; } = string.Empty;
}

public sealed class HistoryDto
{
    [JsonPropertyName("greenhouse_id")]
    public int GreenhouseId { get; set; }

    [JsonPropertyName("greenhouse_name")]
    public string GreenhouseName { get; set; } = string.Empty;

    [JsonPropertyName("period")]
    public string Period { get; set; } = "week";

    [JsonPropertyName("days_span")]
    public double DaysSpan { get; set; }

    [JsonPropertyName("total_points")]
    public int TotalPoints { get; set; }

    [JsonPropertyName("thresholds")]
    public HistoryThresholdsDto Thresholds { get; set; } = new();

    [JsonPropertyName("summary")]
    public HistorySummaryDto Summary { get; set; } = new();

    [JsonPropertyName("points")]
    public List<HistoryPointDto> Points { get; set; } = [];

    [JsonPropertyName("dry_soil_intervals")]
    public List<DrySoilIntervalDto> DrySoilIntervals { get; set; } = [];
}

public sealed class RegressionPointDto
{
    [JsonPropertyName("minute_offset")]
    public int MinuteOffset { get; set; }

    [JsonPropertyName("temp_c")]
    public double TempC { get; set; }
}

public sealed class HeatGuardDetailDto
{
    [JsonPropertyName("greenhouse_id")]
    public int GreenhouseId { get; set; }

    [JsonPropertyName("greenhouse_name")]
    public string GreenhouseName { get; set; } = string.Empty;

    [JsonPropertyName("crop_name_ru")]
    public string CropNameRu { get; set; } = string.Empty;

    [JsonPropertyName("t_max_c")]
    public double TMaxC { get; set; }

    [JsonPropertyName("t_now_c")]
    public double TNowC { get; set; }

    [JsonPropertyName("predicted_temp_2h_c")]
    public double PredictedTemp2hC { get; set; }

    [JsonPropertyName("slope_c_per_min")]
    public double SlopeCPerMin { get; set; }

    [JsonPropertyName("r_squared")]
    public double RSquared { get; set; }

    [JsonPropertyName("eta_minutes")]
    public int? EtaMinutes { get; set; }

    [JsonPropertyName("risk_level")]
    public string RiskLevel { get; set; } = "safe";

    [JsonPropertyName("is_learning")]
    public bool IsLearning { get; set; }

    [JsonPropertyName("learning_minutes_collected")]
    public int LearningMinutesCollected { get; set; }

    [JsonPropertyName("learning_minutes_required")]
    public int LearningMinutesRequired { get; set; }

    [JsonPropertyName("fallback_warn_temp_c")]
    public double FallbackWarnTempC { get; set; }

    [JsonPropertyName("history_points")]
    public List<RegressionPointDto> HistoryPoints { get; set; } = [];

    [JsonPropertyName("forecast_points")]
    public List<RegressionPointDto> ForecastPoints { get; set; } = [];
}

public sealed class ApiResult<T>
{
    public bool IsSuccess { get; init; }
    public bool IsOffline { get; init; }
    public T? Data { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;

    public static ApiResult<T> Ok(T data) => new()
    {
        IsSuccess = true,
        IsOffline = false,
        Data = data
    };

    public static ApiResult<T> Fail(string message, bool offline = false) => new()
    {
        IsSuccess = false,
        IsOffline = offline,
        ErrorMessage = message
    };
}
