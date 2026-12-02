DROP TABLE IF EXISTS heat_guard_forecasts CASCADE;
DROP TABLE IF EXISTS alerts CASCADE;
DROP TABLE IF EXISTS automation_rules CASCADE;
DROP TABLE IF EXISTS device_events CASCADE;
DROP TABLE IF EXISTS devices CASCADE;
DROP TABLE IF EXISTS sensor_readings CASCADE;
DROP TABLE IF EXISTS greenhouses CASCADE;
DROP TABLE IF EXISTS crop_profiles CASCADE;
DROP TABLE IF EXISTS users CASCADE;

CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    username VARCHAR(50) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    full_name VARCHAR(120) NOT NULL,
    temp_unit CHAR(1) NOT NULL DEFAULT 'C' CHECK (temp_unit IN ('C', 'F')),
    language CHAR(2) NOT NULL DEFAULT 'ru' CHECK (language IN ('ru', 'kz')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE crop_profiles (
    id SERIAL PRIMARY KEY,
    code VARCHAR(32) UNIQUE NOT NULL,
    name_ru VARCHAR(80) NOT NULL,
    name_kz VARCHAR(80) NOT NULL,
    opt_temp_min NUMERIC(4,1) NOT NULL,
    opt_temp_max NUMERIC(4,1) NOT NULL,
    opt_humidity_min NUMERIC(4,1) NOT NULL CHECK (opt_humidity_min BETWEEN 0 AND 100),
    opt_humidity_max NUMERIC(4,1) NOT NULL CHECK (opt_humidity_max BETWEEN 0 AND 100),
    opt_soil_min NUMERIC(4,1) NOT NULL CHECK (opt_soil_min BETWEEN 0 AND 100),
    opt_soil_max NUMERIC(4,1) NOT NULL CHECK (opt_soil_max BETWEEN 0 AND 100),
    light_hours_start SMALLINT NOT NULL CHECK (light_hours_start BETWEEN 0 AND 23),
    light_hours_end SMALLINT NOT NULL CHECK (light_hours_end BETWEEN 0 AND 23),
    default_watering_min SMALLINT NOT NULL CHECK (default_watering_min BETWEEN 1 AND 60),
    CHECK (opt_temp_min < opt_temp_max),
    CHECK (opt_humidity_min < opt_humidity_max),
    CHECK (opt_soil_min < opt_soil_max)
);

CREATE TABLE greenhouses (
    id SERIAL PRIMARY KEY,
    owner_id INT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    crop_profile_id INT REFERENCES crop_profiles(id) ON DELETE SET NULL,
    name VARCHAR(100) NOT NULL,
    area_sqm NUMERIC(7,2) NOT NULL CHECK (area_sqm > 0),
    mode VARCHAR(10) NOT NULL DEFAULT 'auto' CHECK (mode IN ('auto', 'manual')),
    min_air_temp NUMERIC(4,1) NOT NULL,
    max_air_temp NUMERIC(4,1) NOT NULL,
    min_air_humidity NUMERIC(4,1) NOT NULL CHECK (min_air_humidity BETWEEN 0 AND 100),
    max_air_humidity NUMERIC(4,1) NOT NULL CHECK (max_air_humidity BETWEEN 0 AND 100),
    min_soil_moisture NUMERIC(4,1) NOT NULL CHECK (min_soil_moisture BETWEEN 0 AND 100),
    max_soil_moisture NUMERIC(4,1) NOT NULL CHECK (max_soil_moisture BETWEEN 0 AND 100),
    min_light_lux INT NOT NULL CHECK (min_light_lux >= 0),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (min_air_temp < max_air_temp),
    CHECK (min_air_humidity < max_air_humidity),
    CHECK (min_soil_moisture < max_soil_moisture)
);

CREATE INDEX idx_greenhouses_owner ON greenhouses (owner_id);

CREATE TABLE sensor_readings (
    id BIGSERIAL PRIMARY KEY,
    greenhouse_id INT NOT NULL REFERENCES greenhouses(id) ON DELETE CASCADE,
    air_temp_c NUMERIC(4,1) NOT NULL,
    air_humidity_pct NUMERIC(4,1) NOT NULL CHECK (air_humidity_pct BETWEEN 0 AND 100),
    soil_moisture_pct NUMERIC(4,1) NOT NULL CHECK (soil_moisture_pct BETWEEN 0 AND 100),
    light_lux INT NOT NULL CHECK (light_lux >= 0),
    recorded_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_sr_gh_time ON sensor_readings (greenhouse_id, recorded_at DESC);

CREATE TABLE devices (
    id SERIAL PRIMARY KEY,
    greenhouse_id INT NOT NULL REFERENCES greenhouses(id) ON DELETE CASCADE,
    device_type VARCHAR(20) NOT NULL CHECK (device_type IN ('irrigation', 'ventilation', 'lamps', 'heating')),
    display_name VARCHAR(60) NOT NULL,
    is_on BOOLEAN NOT NULL DEFAULT FALSE,
    auto_off_at TIMESTAMPTZ NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (greenhouse_id, device_type)
);

CREATE TABLE device_events (
    id BIGSERIAL PRIMARY KEY,
    device_id INT NOT NULL REFERENCES devices(id) ON DELETE CASCADE,
    greenhouse_id INT NOT NULL REFERENCES greenhouses(id) ON DELETE CASCADE,
    triggered_by_user_id INT NULL REFERENCES users(id) ON DELETE SET NULL,
    new_state BOOLEAN NOT NULL,
    source VARCHAR(16) NOT NULL CHECK (source IN ('manual', 'auto', 'heat_guard')),
    note VARCHAR(180) NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_device_events_gh_time ON device_events (greenhouse_id, created_at DESC);

CREATE TABLE automation_rules (
    id SERIAL PRIMARY KEY,
    greenhouse_id INT NOT NULL REFERENCES greenhouses(id) ON DELETE CASCADE,
    rule_type VARCHAR(24) NOT NULL CHECK (rule_type IN ('water', 'vent', 'light', 'heat')),
    trigger_param VARCHAR(24) NOT NULL,
    threshold_value NUMERIC(6,2) NOT NULL,
    duration_minutes SMALLINT NOT NULL DEFAULT 10 CHECK (duration_minutes BETWEEN 1 AND 240),
    schedule_hour SMALLINT NULL CHECK (schedule_hour BETWEEN 0 AND 23),
    is_enabled BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE alerts (
    id BIGSERIAL PRIMARY KEY,
    greenhouse_id INT NOT NULL REFERENCES greenhouses(id) ON DELETE CASCADE,
    severity VARCHAR(12) NOT NULL CHECK (severity IN ('warning', 'critical')),
    alert_type VARCHAR(24) NOT NULL CHECK (alert_type IN ('overheat', 'heat_guard', 'dry_soil', 'low_temp')),
    message_ru VARCHAR(240) NOT NULL,
    is_resolved BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    resolved_at TIMESTAMPTZ NULL
);

CREATE INDEX idx_alerts_gh_created ON alerts (greenhouse_id, created_at DESC);

CREATE TABLE heat_guard_forecasts (
    id BIGSERIAL PRIMARY KEY,
    greenhouse_id INT NOT NULL REFERENCES greenhouses(id) ON DELETE CASCADE,
    slope_c_per_min NUMERIC(6,4) NOT NULL,
    r_squared NUMERIC(4,3) NOT NULL CHECK (r_squared BETWEEN 0 AND 1),
    predicted_temp_2h NUMERIC(4,1) NOT NULL,
    eta_minutes INT NULL,
    risk_level VARCHAR(16) NOT NULL CHECK (risk_level IN ('safe', 'warning', 'critical', 'learning')),
    computed_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_hgf_gh_computed ON heat_guard_forecasts (greenhouse_id, computed_at DESC);
