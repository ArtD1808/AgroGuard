-- Additive upgrade from Week 4. Run once before starting the new API.
BEGIN;
ALTER TABLE greenhouses
    ADD COLUMN IF NOT EXISTS light_start smallint NOT NULL DEFAULT 6 CHECK (light_start BETWEEN 0 AND 23),
    ADD COLUMN IF NOT EXISTS light_end smallint NOT NULL DEFAULT 20 CHECK (light_end BETWEEN 0 AND 23),
    ADD COLUMN IF NOT EXISTS water_minutes smallint NOT NULL DEFAULT 10 CHECK (water_minutes BETWEEN 1 AND 60),
    ADD COLUMN IF NOT EXISTS water_locked boolean NOT NULL DEFAULT false;
ALTER TABLE alerts DROP CONSTRAINT IF EXISTS alerts_alert_type_check;
ALTER TABLE alerts ADD CONSTRAINT alerts_alert_type_check CHECK (
    alert_type IN ('overheat','heat_guard','dry_soil','low_temp',
                    'wet_soil','low_humidity','high_humidity','low_light')
);
COMMIT;
