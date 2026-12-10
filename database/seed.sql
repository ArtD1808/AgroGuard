BEGIN;

TRUNCATE TABLE
    heat_guard_forecasts,
    alerts,
    automation_rules,
    device_events,
    devices,
    sensor_readings,
    greenhouses,
    crop_profiles,
    users
RESTART IDENTITY CASCADE;

INSERT INTO users (username, password_hash, full_name, temp_unit, language)
VALUES
    ('serik.abenov', '$2b$12$GxNwcI3dfCiyT0JdzFKIVuC.ldJBVaC8oosYjqpiiq8fKWCyWezg6', 'Серик Абенов', 'C', 'ru'),
    ('aidar.nurgaliyev', '$2b$12$ZEUSClicbosd70sc4..04OriOlAOdxnQ93MtvINl1bJofM1m8059.', 'Айдар Нургалиев', 'C', 'kz');

INSERT INTO crop_profiles (
    code, name_ru, name_kz,
    opt_temp_min, opt_temp_max,
    opt_humidity_min, opt_humidity_max,
    opt_soil_min, opt_soil_max,
    light_hours_start, light_hours_end,
    default_watering_min
)
VALUES
    ('tomatoes', 'Томаты', 'Қызанақ', 18.0, 30.0, 55.0, 75.0, 45.0, 70.0, 6, 20, 10),
    ('cucumbers', 'Огурцы', 'Қияр', 20.0, 32.0, 60.0, 80.0, 55.0, 80.0, 6, 21, 12),
    ('strawberries', 'Клубника', 'Құлпынай', 16.0, 26.0, 55.0, 75.0, 50.0, 75.0, 7, 19, 8),
    ('greens', 'Зелень', 'Көк шөп', 15.0, 24.0, 55.0, 75.0, 50.0, 70.0, 6, 22, 6);

INSERT INTO greenhouses (
    owner_id, crop_profile_id, name, area_sqm, mode,
    min_air_temp, max_air_temp,
    min_air_humidity, max_air_humidity,
    min_soil_moisture, max_soil_moisture,
    min_light_lux
)
VALUES
    (1, 1, 'Теплица 1', 500.00, 'auto', 18.0, 30.0, 55.0, 75.0, 45.0, 70.0, 8000),
    (1, 2, 'Теплица 2', 550.00, 'auto', 20.0, 32.0, 60.0, 80.0, 55.0, 80.0, 7500),
    (1, 3, 'Теплица 3', 450.00, 'manual', 16.0, 26.0, 55.0, 75.0, 50.0, 75.0, 7000),
    (2, 4, 'Теплица Север', 300.00, 'auto', 15.0, 24.0, 55.0, 75.0, 50.0, 70.0, 6500);

INSERT INTO devices (greenhouse_id, device_type, display_name, is_on, auto_off_at)
VALUES
    (1, 'irrigation', 'Полив (капельный)', FALSE, NULL),
    (1, 'ventilation', 'Вентиляция (форточки + вент.)', TRUE, NULL),
    (1, 'lamps', 'Фитолампы', FALSE, NULL),
    (1, 'heating', 'Обогрев', FALSE, NULL),
    (2, 'irrigation', 'Полив (капельный)', FALSE, NULL),
    (2, 'ventilation', 'Вентиляция (форточки + вент.)', FALSE, NULL),
    (2, 'lamps', 'Фитолампы', TRUE, NULL),
    (2, 'heating', 'Обогрев', FALSE, NULL),
    (3, 'irrigation', 'Полив (капельный)', FALSE, NULL),
    (3, 'ventilation', 'Вентиляция (форточки + вент.)', FALSE, NULL),
    (3, 'lamps', 'Фитолампы', FALSE, NULL),
    (3, 'heating', 'Обогрев', FALSE, NULL),
    (4, 'irrigation', 'Полив (капельный)', FALSE, NULL),
    (4, 'ventilation', 'Вентиляция (форточки + вент.)', FALSE, NULL),
    (4, 'lamps', 'Фитолампы', FALSE, NULL),
    (4, 'heating', 'Обогрев', FALSE, NULL);

INSERT INTO automation_rules (
    greenhouse_id, rule_type, trigger_param, threshold_value, duration_minutes, schedule_hour, is_enabled
)
VALUES
    (1, 'water', 'soil_moisture_pct', 45.00, 10, 8, TRUE),
    (1, 'vent', 'air_temp_c', 30.00, 20, NULL, TRUE),
    (1, 'light', 'schedule', 8000.00, 120, 6, TRUE),
    (1, 'heat', 'air_temp_c', 18.00, 30, NULL, TRUE),
    (2, 'water', 'soil_moisture_pct', 55.00, 12, 7, TRUE),
    (2, 'vent', 'air_temp_c', 32.00, 20, NULL, TRUE),
    (3, 'water', 'soil_moisture_pct', 50.00, 8, 8, TRUE),
    (3, 'vent', 'air_temp_c', 26.00, 15, NULL, FALSE),
    (4, 'water', 'soil_moisture_pct', 50.00, 6, 7, TRUE),
    (4, 'vent', 'air_temp_c', 24.00, 15, NULL, TRUE),
    (4, 'light', 'schedule', 6500.00, 120, 6, TRUE),
    (4, 'heat', 'air_temp_c', 15.00, 25, NULL, TRUE);

INSERT INTO sensor_readings (
    greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux, recorded_at
)
SELECT
    gh.id,
    ROUND((
        CASE gh.id
            WHEN 1 THEN 23.0 + 4.2 * SIN(2 * PI() * (EXTRACT(HOUR FROM ts) - 8) / 24.0)
            WHEN 2 THEN 24.8 + 3.6 * SIN(2 * PI() * (EXTRACT(HOUR FROM ts) - 8) / 24.0)
            WHEN 3 THEN 20.5 + 3.0 * SIN(2 * PI() * (EXTRACT(HOUR FROM ts) - 8) / 24.0)
            ELSE 19.4 + 2.3 * SIN(2 * PI() * (EXTRACT(HOUR FROM ts) - 8) / 24.0)
        END
    )::numeric, 1),
    ROUND((
        CASE gh.id
            WHEN 1 THEN 63.0 - 5.0 * SIN(2 * PI() * (EXTRACT(HOUR FROM ts) - 8) / 24.0)
            WHEN 2 THEN 69.0 - 4.5 * SIN(2 * PI() * (EXTRACT(HOUR FROM ts) - 8) / 24.0)
            WHEN 3 THEN 64.0 - 4.0 * SIN(2 * PI() * (EXTRACT(HOUR FROM ts) - 8) / 24.0)
            ELSE 65.0 - 3.5 * SIN(2 * PI() * (EXTRACT(HOUR FROM ts) - 8) / 24.0)
        END
    )::numeric, 1),
    ROUND((
        CASE
            WHEN gh.id = 1 AND ts BETWEEN NOW() - INTERVAL '4 days 18 hours' AND NOW() - INTERVAL '3 days 22 hours'
                THEN 31.0 + (MOD(EXTRACT(HOUR FROM ts)::int, 4) * 1.2)
            WHEN gh.id = 1 THEN 56.0 - (MOD(EXTRACT(HOUR FROM ts)::int, 6) * 1.1)
            WHEN gh.id = 2 THEN 65.0 - (MOD(EXTRACT(HOUR FROM ts)::int, 5) * 1.0)
            WHEN gh.id = 3 THEN 60.0 - (MOD(EXTRACT(HOUR FROM ts)::int, 5) * 0.9)
            WHEN gh.id = 4 AND ts BETWEEN NOW() - INTERVAL '2 days 12 hours' AND NOW() - INTERVAL '2 days 2 hours'
                THEN 43.5 + (MOD(EXTRACT(HOUR FROM ts)::int, 3) * 1.1)
            ELSE 62.0 - (MOD(EXTRACT(HOUR FROM ts)::int, 4) * 1.0)
        END
    )::numeric, 1),
    CASE
        WHEN EXTRACT(HOUR FROM ts) BETWEEN 7 AND 19
            THEN 11500 + (MOD(EXTRACT(HOUR FROM ts)::int, 5) * 900)
        ELSE 450
    END,
    ts
FROM (SELECT id FROM greenhouses WHERE id IN (1, 2, 3, 4)) AS gh
CROSS JOIN generate_series(
    NOW() - INTERVAL '9 days',
    NOW() - INTERVAL '3 hours',
    INTERVAL '2 hours'
) AS ts;

INSERT INTO sensor_readings (
    greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux, recorded_at
)
VALUES
    (1, 45.0, 38.0, 49.0, 16800, NOW() - INTERVAL '2 days 3 hours'),
    (1, 29.4, 52.0, 20.0, 14900, NOW() - INTERVAL '4 days 6 hours'),
    (2, 45.0, 41.0, 58.0, 17100, NOW() - INTERVAL '5 days 4 hours'),
    (2, 26.2, 64.0, 20.0, 13200, NOW() - INTERVAL '1 day 9 hours'),
    (4, 24.8, 59.0, 56.0, 14100, NOW() - INTERVAL '1 day 4 hours');

INSERT INTO sensor_readings (
    greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux, recorded_at
)
SELECT
    1,
    ROUND((15.6 + (step_idx * 0.5))::numeric, 1),
    ROUND((66.8 - (step_idx * 0.2))::numeric, 1),
    ROUND((56.4 - (step_idx * 0.1))::numeric, 1),
    13000 + (step_idx * 50),
    NOW() - ((24 - step_idx) * INTERVAL '5 minutes')
FROM generate_series(0, 24) AS step_idx;

INSERT INTO sensor_readings (
    greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux, recorded_at
)
SELECT
    4,
    ROUND((19.8 + (step_idx * 0.02))::numeric, 1),
    ROUND((65.5 - (step_idx * 0.05))::numeric, 1),
    ROUND((61.8 - (step_idx * 0.02))::numeric, 1),
    11400 + (step_idx * 25),
    NOW() - ((24 - step_idx) * INTERVAL '5 minutes')
FROM generate_series(0, 24) AS step_idx;

INSERT INTO sensor_readings (
    greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux, recorded_at
)
VALUES
    (2, 25.1, 68.0, 64.0, 13800, NOW() - INTERVAL '1 minute'),
    (3, 21.8, 63.0, 59.0, 12400, NOW() - INTERVAL '1 minute');

INSERT INTO device_events (
    device_id, greenhouse_id, triggered_by_user_id, new_state, source, note, created_at
)
VALUES
    (2, 1, NULL, TRUE, 'heat_guard', 'Превентивное открытие вентиляции (прогноз перегрева ETA 24 мин)', NOW() - INTERVAL '12 minutes'),
    (1, 1, NULL, TRUE, 'auto', 'Автополив включен на 10 мин при сухой почве', NOW() - INTERVAL '6 hours'),
    (1, 1, NULL, FALSE, 'auto', 'Автополив завершен по таймеру', NOW() - INTERVAL '5 hours 50 minutes'),
    (7, 2, 1, TRUE, 'manual', 'Фитолампы включены вручную Сериком', NOW() - INTERVAL '2 hours'),
    (13, 4, NULL, TRUE, 'auto', 'Автополив зелени включен на 6 мин', NOW() - INTERVAL '4 hours'),
    (13, 4, NULL, FALSE, 'auto', 'Автополив завершен по таймеру', NOW() - INTERVAL '3 hours 54 minutes'),
    (15, 4, 2, FALSE, 'manual', 'Фитолампы выключены вручную Айдаром', NOW() - INTERVAL '1 hour');

INSERT INTO alerts (
    greenhouse_id, severity, alert_type, message_ru, is_resolved, created_at, resolved_at
)
VALUES
    (1, 'critical', 'heat_guard', 'Теплица 1 (Томаты): прогноз перегрева выше 30.0 C через 24 мин (+0.10 C/мин, R2 = 0.91)', FALSE, NOW() - INTERVAL '12 minutes', NULL),
    (1, 'critical', 'overheat', 'Теплица 1 (Томаты): зафиксирован скачок температуры воздуха 45.0 C (порог 30.0 C)', TRUE, NOW() - INTERVAL '2 days 3 hours', NOW() - INTERVAL '2 days 2 hours 40 minutes'),
    (1, 'warning', 'dry_soil', 'Теплица 1 (Томаты): нехватка влаги почвы 20.0% (ниже порога 45.0%)', TRUE, NOW() - INTERVAL '4 days 6 hours', NOW() - INTERVAL '4 days 5 hours 45 minutes'),
    (2, 'warning', 'dry_soil', 'Теплица 2 (Огурцы): влажность почвы опускалась до 20.0% — сработал автополив', TRUE, NOW() - INTERVAL '1 day 9 hours', NOW() - INTERVAL '1 day 8 hours 48 minutes'),
    (4, 'warning', 'dry_soil', 'Теплица Север (Зелень): влажность почвы опускалась до 43.5% — сработал автополив', TRUE, NOW() - INTERVAL '2 days 5 hours', NOW() - INTERVAL '2 days 4 hours 54 minutes'),
    (4, 'warning', 'overheat', 'Теплица Север (Зелень): зафиксировано повышение температуры до 24.8 C (порог 24.0 C)', TRUE, NOW() - INTERVAL '1 day 4 hours', NOW() - INTERVAL '1 day 3 hours 40 minutes');

INSERT INTO heat_guard_forecasts (
    greenhouse_id, slope_c_per_min, r_squared, predicted_temp_2h, eta_minutes, risk_level, computed_at
)
VALUES
    (1, 0.1000, 0.910, 39.6, 24, 'critical', NOW() - INTERVAL '2 minutes'),
    (2, 0.0120, 0.740, 26.5, NULL, 'safe', NOW() - INTERVAL '2 minutes'),
    (3, 0.0080, 0.420, 22.8, NULL, 'learning', NOW() - INTERVAL '2 minutes'),
    (4, 0.0040, 0.680, 20.8, NULL, 'safe', NOW() - INTERVAL '2 minutes');

COMMIT;
