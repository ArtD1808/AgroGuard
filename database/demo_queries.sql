-- 1) Показать текущие показания датчиков (последние записи по Теплице 1)
SELECT id, greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux, recorded_at
FROM sensor_readings
WHERE greenhouse_id = 1
ORDER BY recorded_at DESC
LIMIT 5;

-- 2) Тест живого Dashboard (M2): поднять температуру до 45.0 C (критический перегрев)
UPDATE sensor_readings
SET air_temp_c = 45.0,
    recorded_at = NOW()
WHERE id = (
    SELECT id
    FROM sensor_readings
    WHERE greenhouse_id = 1
    ORDER BY recorded_at DESC
    LIMIT 1
);

-- 3) Тест живого Dashboard (M2): снизить влажность почвы до 20.0% (сухая почва)
UPDATE sensor_readings
SET soil_moisture_pct = 20.0,
    recorded_at = NOW()
WHERE id = (
    SELECT id
    FROM sensor_readings
    WHERE greenhouse_id = 1
    ORDER BY recorded_at DESC
    LIMIT 1
);

-- 4) Вернуть показания Теплицы 1 в норму (27.6 C, 54.0%)
UPDATE sensor_readings
SET air_temp_c = 27.6,
    air_humidity_pct = 62.0,
    soil_moisture_pct = 54.0,
    light_lux = 14200,
    recorded_at = NOW()
WHERE id = (
    SELECT id
    FROM sensor_readings
    WHERE greenhouse_id = 1
    ORDER BY recorded_at DESC
    LIMIT 1
);

-- 5) Проверка управления устройствами (M3): посмотреть таблицы devices и device_events
SELECT id, greenhouse_id, device_type, display_name, is_on, auto_off_at, updated_at
FROM devices
ORDER BY greenhouse_id, id;

SELECT id, device_id, greenhouse_id, triggered_by_user_id, new_state, source, note, created_at
FROM device_events
ORDER BY created_at DESC
LIMIT 15;

-- 6) Проверка M1 (авторизация и изоляция): посмотреть users (хэши паролей) и greenhouses по owner_id
SELECT id, username, LEFT(password_hash, 30) AS password_hash_prefix, full_name, temp_unit, language
FROM users
ORDER BY id;

SELECT g.id, g.owner_id, u.username, g.name, g.area_sqm, g.mode
FROM greenhouses g
JOIN users u ON u.id = g.owner_id
ORDER BY g.id;
