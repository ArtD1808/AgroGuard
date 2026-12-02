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

SELECT id, greenhouse_id, air_temp_c, air_humidity_pct, soil_moisture_pct, light_lux, recorded_at
FROM sensor_readings
WHERE greenhouse_id = 1
ORDER BY recorded_at DESC
LIMIT 5;
