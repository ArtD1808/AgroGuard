from datetime import datetime
from decimal import Decimal
from sqlalchemy import BigInteger, Boolean, CHAR, DateTime, ForeignKey, Integer, Numeric, SmallInteger, String, func
from sqlalchemy.orm import Mapped, mapped_column, relationship
from app.database import Base


class User(Base):
    __tablename__ = "users"

    id: Mapped[int] = mapped_column(Integer, primary_key=True)
    username: Mapped[str] = mapped_column(String(50), unique=True, nullable=False)
    password_hash: Mapped[str] = mapped_column(String(255), nullable=False)
    full_name: Mapped[str] = mapped_column(String(120), nullable=False)
    temp_unit: Mapped[str] = mapped_column(CHAR(1), nullable=False, default="C")
    language: Mapped[str] = mapped_column(CHAR(2), nullable=False, default="ru")
    created_at: Mapped[datetime] = mapped_column(DateTime(timezone=True), server_default=func.now(), nullable=False)


class CropProfile(Base):
    __tablename__ = "crop_profiles"

    id: Mapped[int] = mapped_column(Integer, primary_key=True)
    code: Mapped[str] = mapped_column(String(32), unique=True, nullable=False)
    name_ru: Mapped[str] = mapped_column(String(80), nullable=False)
    name_kz: Mapped[str] = mapped_column(String(80), nullable=False)
    opt_temp_min: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    opt_temp_max: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    opt_humidity_min: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    opt_humidity_max: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    opt_soil_min: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    opt_soil_max: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    light_hours_start: Mapped[int] = mapped_column(SmallInteger, nullable=False)
    light_hours_end: Mapped[int] = mapped_column(SmallInteger, nullable=False)
    default_watering_min: Mapped[int] = mapped_column(SmallInteger, nullable=False)


class Greenhouse(Base):
    __tablename__ = "greenhouses"

    id: Mapped[int] = mapped_column(Integer, primary_key=True)
    owner_id: Mapped[int] = mapped_column(ForeignKey("users.id", ondelete="CASCADE"), nullable=False)
    crop_profile_id: Mapped[int | None] = mapped_column(ForeignKey("crop_profiles.id", ondelete="SET NULL"))
    name: Mapped[str] = mapped_column(String(100), nullable=False)
    area_sqm: Mapped[Decimal] = mapped_column(Numeric(7, 2), nullable=False)
    mode: Mapped[str] = mapped_column(String(10), nullable=False, default="auto")
    min_air_temp: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    max_air_temp: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    min_air_humidity: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    max_air_humidity: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    min_soil_moisture: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    max_soil_moisture: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    min_light_lux: Mapped[int] = mapped_column(Integer, nullable=False)
    updated_at: Mapped[datetime] = mapped_column(DateTime(timezone=True), server_default=func.now(), nullable=False)

    light_start: Mapped[int] = mapped_column(SmallInteger, default=6)
    light_end: Mapped[int] = mapped_column(SmallInteger, default=20)
    water_minutes: Mapped[int] = mapped_column(SmallInteger, default=10)
    water_locked: Mapped[bool] = mapped_column(Boolean, default=False)

    crop_profile: Mapped[CropProfile | None] = relationship("CropProfile", lazy="joined")


class SensorReading(Base):
    __tablename__ = "sensor_readings"

    id: Mapped[int] = mapped_column(BigInteger, primary_key=True)
    greenhouse_id: Mapped[int] = mapped_column(ForeignKey("greenhouses.id", ondelete="CASCADE"), nullable=False)
    air_temp_c: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    air_humidity_pct: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    soil_moisture_pct: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    light_lux: Mapped[int] = mapped_column(Integer, nullable=False)
    recorded_at: Mapped[datetime] = mapped_column(DateTime(timezone=True), server_default=func.now(), nullable=False)


class Device(Base):
    __tablename__ = "devices"

    id: Mapped[int] = mapped_column(Integer, primary_key=True)
    greenhouse_id: Mapped[int] = mapped_column(ForeignKey("greenhouses.id", ondelete="CASCADE"), nullable=False)
    device_type: Mapped[str] = mapped_column(String(20), nullable=False)
    display_name: Mapped[str] = mapped_column(String(60), nullable=False)
    is_on: Mapped[bool] = mapped_column(Boolean, nullable=False, default=False)
    auto_off_at: Mapped[datetime | None] = mapped_column(DateTime(timezone=True), nullable=True)
    updated_at: Mapped[datetime] = mapped_column(DateTime(timezone=True), server_default=func.now(), nullable=False)


class DeviceEvent(Base):
    __tablename__ = "device_events"

    id: Mapped[int] = mapped_column(BigInteger, primary_key=True)
    device_id: Mapped[int] = mapped_column(ForeignKey("devices.id", ondelete="CASCADE"), nullable=False)
    greenhouse_id: Mapped[int] = mapped_column(ForeignKey("greenhouses.id", ondelete="CASCADE"), nullable=False)
    triggered_by_user_id: Mapped[int | None] = mapped_column(ForeignKey("users.id", ondelete="SET NULL"), nullable=True)
    new_state: Mapped[bool] = mapped_column(Boolean, nullable=False)
    source: Mapped[str] = mapped_column(String(16), nullable=False)
    note: Mapped[str | None] = mapped_column(String(180), nullable=True)
    created_at: Mapped[datetime] = mapped_column(DateTime(timezone=True), server_default=func.now(), nullable=False)


class AutomationRule(Base):
    __tablename__ = "automation_rules"

    id: Mapped[int] = mapped_column(Integer, primary_key=True)
    greenhouse_id: Mapped[int] = mapped_column(ForeignKey("greenhouses.id", ondelete="CASCADE"), nullable=False)
    rule_type: Mapped[str] = mapped_column(String(24), nullable=False)
    trigger_param: Mapped[str] = mapped_column(String(24), nullable=False)
    threshold_value: Mapped[Decimal] = mapped_column(Numeric(6, 2), nullable=False)
    duration_minutes: Mapped[int] = mapped_column(SmallInteger, nullable=False, default=10)
    schedule_hour: Mapped[int | None] = mapped_column(SmallInteger, nullable=True)
    is_enabled: Mapped[bool] = mapped_column(Boolean, nullable=False, default=True)


class Alert(Base):
    __tablename__ = "alerts"

    id: Mapped[int] = mapped_column(BigInteger, primary_key=True)
    greenhouse_id: Mapped[int] = mapped_column(ForeignKey("greenhouses.id", ondelete="CASCADE"), nullable=False)
    severity: Mapped[str] = mapped_column(String(12), nullable=False)
    alert_type: Mapped[str] = mapped_column(String(24), nullable=False)
    message_ru: Mapped[str] = mapped_column(String(240), nullable=False)
    is_resolved: Mapped[bool] = mapped_column(Boolean, nullable=False, default=False)
    created_at: Mapped[datetime] = mapped_column(DateTime(timezone=True), server_default=func.now(), nullable=False)
    resolved_at: Mapped[datetime | None] = mapped_column(DateTime(timezone=True), nullable=True)


class HeatGuardForecast(Base):
    __tablename__ = "heat_guard_forecasts"

    id: Mapped[int] = mapped_column(BigInteger, primary_key=True)
    greenhouse_id: Mapped[int] = mapped_column(ForeignKey("greenhouses.id", ondelete="CASCADE"), nullable=False)
    slope_c_per_min: Mapped[Decimal] = mapped_column(Numeric(6, 4), nullable=False)
    r_squared: Mapped[Decimal] = mapped_column(Numeric(4, 3), nullable=False)
    predicted_temp_2h: Mapped[Decimal] = mapped_column(Numeric(4, 1), nullable=False)
    eta_minutes: Mapped[int | None] = mapped_column(Integer, nullable=True)
    risk_level: Mapped[str] = mapped_column(String(16), nullable=False)
    computed_at: Mapped[datetime] = mapped_column(DateTime(timezone=True), server_default=func.now(), nullable=False)
