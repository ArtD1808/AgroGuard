from datetime import datetime
from typing import Literal
from pydantic import BaseModel, Field


class LoginIn(BaseModel):
    username: str
    password: str


class UserOut(BaseModel):
    id: int
    username: str
    full_name: str
    temp_unit: str
    language: str


class LoginOut(BaseModel):
    access_token: str
    token_type: str = "bearer"
    user: UserOut


class HealthOut(BaseModel):
    status: str
    database: str


class CropProfileOut(BaseModel):
    id: int
    code: str
    name_ru: str
    name_kz: str
    opt_temp_min: float
    opt_temp_max: float
    opt_humidity_min: float
    opt_humidity_max: float
    opt_soil_min: float
    opt_soil_max: float
    light_hours_start: int
    light_hours_end: int
    default_watering_min: int


class GreenhouseSummaryOut(BaseModel):
    id: int
    name: str
    area_sqm: float
    mode: str
    crop_profile: str
    crop_name_ru: str
    crop_name_kz: str
    status: str
    air_temp_c: float
    soil_moisture_pct: float
    recorded_at: datetime | None


class ReadingsOut(BaseModel):
    air_temp_c: float
    air_humidity_pct: float
    soil_moisture_pct: float
    light_lux: int


class ThresholdsOut(BaseModel):
    air_temp_min: float
    air_temp_max: float
    air_humidity_min: float
    air_humidity_max: float
    soil_moisture_min: float
    soil_moisture_max: float
    light_lux_min: int


class HeatGuardCompactOut(BaseModel):
    risk_level: str
    eta_minutes: int | None
    slope_c_per_min: float
    r_squared: float
    predicted_temp_2h_c: float
    is_learning: bool


class DashboardOut(BaseModel):
    greenhouse_id: int
    name: str
    area_sqm: float
    crop_profile: str
    crop_name_ru: str
    mode: str
    status: str
    status_message_ru: str
    recorded_at: datetime
    readings: ReadingsOut
    thresholds: ThresholdsOut
    heat_guard: HeatGuardCompactOut


class DeviceOut(BaseModel):
    id: int
    greenhouse_id: int
    device_type: str
    display_name: str
    is_on: bool
    auto_off_at: datetime | None
    updated_at: datetime


class DeviceEventOut(BaseModel):
    id: int
    device_id: int
    device_type: str
    display_name: str
    new_state: bool
    source: str
    note: str | None
    created_at: datetime


class GreenhouseDevicesOut(BaseModel):
    greenhouse_id: int
    greenhouse_name: str
    mode: str
    devices: list[DeviceOut]
    recent_events: list[DeviceEventOut]


class AlertOut(BaseModel):
    id: int
    greenhouse_id: int
    greenhouse_name: str
    severity: str
    alert_type: str
    message_ru: str
    is_resolved: bool
    created_at: datetime
    resolved_at: datetime | None


class HistoryThresholdsOut(BaseModel):
    air_temp_min: float
    air_temp_max: float
    soil_moisture_min: float
    soil_moisture_max: float


class HistorySummaryOut(BaseModel):
    max_air_temp_c: float
    min_soil_moisture_pct: float
    dry_readings_count: int
    overheat_readings_count: int


class HistoryPointOut(BaseModel):
    recorded_at: datetime
    label: str
    air_temp_c: float
    air_humidity_pct: float
    soil_moisture_pct: float
    light_lux: int
    is_dry_soil: bool
    is_overheat: bool


class DrySoilIntervalOut(BaseModel):
    start_at: datetime
    end_at: datetime
    min_soil_moisture_pct: float
    summary_ru: str


class HistoryOut(BaseModel):
    greenhouse_id: int
    greenhouse_name: str
    period: str
    days_span: float
    total_points: int
    thresholds: HistoryThresholdsOut
    summary: HistorySummaryOut
    points: list[HistoryPointOut]
    dry_soil_intervals: list[DrySoilIntervalOut]


class RegressionPointOut(BaseModel):
    minute_offset: int
    temp_c: float


class HeatGuardDetailOut(BaseModel):
    greenhouse_id: int
    greenhouse_name: str
    crop_name_ru: str
    t_max_c: float
    t_now_c: float
    predicted_temp_2h_c: float
    slope_c_per_min: float
    r_squared: float
    eta_minutes: int | None
    risk_level: str
    is_learning: bool
    learning_minutes_collected: int
    learning_minutes_required: int
    fallback_warn_temp_c: float
    history_points: list[RegressionPointOut]
    forecast_points: list[RegressionPointOut]


class DeviceToggleIn(BaseModel):
    is_on: bool
    duration_minutes: int | None = Field(default=None, ge=1, le=240)


class DeviceToggleOut(BaseModel):
    device_id: int
    greenhouse_id: int
    device_type: str
    display_name: str
    is_on: bool
    auto_off_at: datetime | None
    updated_at: datetime
    event_id: int
    source: str
    message_ru: str


class ModeUpdateIn(BaseModel):
    mode: Literal["auto", "manual"]


class ModeUpdateOut(BaseModel):
    greenhouse_id: int
    mode: str
    updated_at: datetime
    message_ru: str
