-- AgroGuard Week 5 / DBeaver / agroguard / Auto-commit ON
-- Выполняйте по одному выражению через Ctrl+Enter. Схему public не меняем.

-- 0. Начало или повтор показа. Выберите «Теплица 1», затем «Авто».
WITH defaults AS (
    UPDATE week5.greenhouses SET min_air_temp=18, max_air_temp=30,
        min_soil_moisture=45, water_minutes=10, water_locked=false,
        light_start=6, light_end=20, mode='manual', updated_at=now()
    WHERE id=1 RETURNING id
), devices_off AS (
    UPDATE week5.devices SET is_on=false, auto_off_at=NULL, updated_at=now()
    WHERE greenhouse_id=1
), forecast AS (
    UPDATE week5.heat_guard_forecasts SET risk_level='safe', eta_minutes=NULL,
        slope_c_per_min=0, predicted_temp_2h=25 WHERE greenhouse_id=1
), units AS (
    UPDATE week5.users SET temp_unit='C' WHERE id=1
)
INSERT INTO week5.sensor_readings
    (greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux)
SELECT id,25,60,55,12000 FROM defaults RETURNING *;

-- 1. M4. После «Авто» почва 20%. Полив включается без нажатия.
INSERT INTO week5.sensor_readings
    (greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux)
VALUES (1,25,60,20,12000) RETURNING *;

-- 2. M5. Перегрев 45°C. Полив останавливается, вентиляция включается.
INSERT INTO week5.sensor_readings
    (greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux)
VALUES (1,45,60,55,12000) RETURNING *;

-- 3. Норма. M6 «История» / День / Неделя. M7 смените минимум почвы 45 на 60.
INSERT INTO week5.sensor_readings
    (greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux)
VALUES (1,25,60,55,12000) RETURNING *;

-- 4. Проверка состояния после любого шага. Подождите один цикл сервера.
SELECT g.mode, g.min_soil_moisture, d.device_type, d.is_on,
       d.auto_off_at, e.source, e.created_at, e.note
FROM week5.greenhouses g
JOIN week5.devices d ON d.greenhouse_id=g.id
LEFT JOIN LATERAL (
    SELECT source,created_at,note FROM week5.device_events
    WHERE device_id=d.id ORDER BY created_at DESC,id DESC LIMIT 1
) e ON true
WHERE g.id=1 ORDER BY d.id;

-- 5. Активные и закрытые тревоги.
SELECT alert_type,message_ru,is_resolved,created_at,resolved_at
FROM week5.alerts WHERE greenhouse_id=1
ORDER BY is_resolved,created_at DESC LIMIT 10;

-- 6. M8. Пока клиент отключен, внесите 26°C. После восстановления ждём 26°C.
INSERT INTO week5.sensor_readings
    (greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux)
VALUES (1,26,60,55,12000) RETURNING *;

-- Для следующего показа выполните 0. История измерений сохранится.
