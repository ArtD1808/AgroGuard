"""Run an isolated Week 5 defense with the existing backend/.env."""

import asyncio
import hmac
import os
import secrets
import socket
from pathlib import Path

import asyncpg
import bcrypt
import uvicorn
from app.config import settings

SQL = Path(__file__).resolve().parents[1] / "database"
DSN = settings.database_url.replace("+asyncpg", "")


async def prepare() -> None:
    conn = await asyncpg.connect(DSN)
    try:
        async with conn.transaction():
            await conn.execute("SELECT pg_advisory_xact_lock(5172026)")
            exists = await conn.fetchval("SELECT to_regnamespace('week5') IS NOT NULL")
            if not exists:
                await conn.execute("CREATE SCHEMA week5")
            await conn.execute("SET LOCAL search_path TO week5")
            if not exists:
                # No public fallback. Seed only a schema created here.
                for name in ("schema.sql", "seed.sql", "week5.sql"):
                    script = (SQL / name).read_text(encoding="utf-8-sig")
                    script = script.strip().removeprefix("BEGIN;")
                    await conn.execute(script.removesuffix("COMMIT;"))
                await conn.execute("""
                    UPDATE alerts SET is_resolved=true, resolved_at=now()
                    WHERE alert_type='heat_guard' AND NOT is_resolved;
                    UPDATE heat_guard_forecasts
                    SET risk_level='safe', eta_minutes=NULL,
                        slope_c_per_min=0, predicted_temp_2h=24
                    WHERE greenhouse_id=1;
                    UPDATE greenhouses SET mode='manual' WHERE id=1;
                    INSERT INTO sensor_readings
                        (greenhouse_id, air_temp_c, air_humidity_pct,
                         soil_moisture_pct, light_lux)
                    SELECT id, (min_air_temp + max_air_temp)/2,
                           (min_air_humidity + max_air_humidity)/2,
                           (min_soil_moisture + max_soil_moisture)/2,
                           min_light_lux + 1000 FROM greenhouses;
                    UPDATE devices SET is_on=false, auto_off_at=NULL;
                    COMMENT ON SCHEMA week5 IS 'AgroGuard Week 5 demo v1';
                """)
            if not await conn.fetchval("""
                SELECT obj_description('week5'::regnamespace, 'pg_namespace')
                       = 'AgroGuard Week 5 demo v1'
            """):
                raise RuntimeError("Schema week5 belongs to another project")
            password = secrets.token_hex(4)
            await conn.execute(
                "UPDATE users SET password_hash=$1 "
                "WHERE username IN ('serik.abenov', 'aidar.nurgaliyev')",
                bcrypt.hashpw(password.encode(), bcrypt.gensalt()).decode(),
            )
        print(f"Week 5 | serik.abenov | password: {password}", flush=True)
        print("Emulator: http://10.0.2.2:8055 | Ctrl+C to stop", flush=True)
    finally:
        await conn.close()


if __name__ == "__main__":
    os.environ["AGRO_WEEK5_DEMO"] = "1"
    settings.jwt_secret = hmac.digest(
        settings.jwt_secret.encode(), b"AgroGuard Week 5", "sha256"
    ).hex()
    host = os.getenv("WEEK5_HOST", "127.0.0.1")
    with socket.socket() as check:
        check.bind((host, 8055))
    asyncio.run(prepare())
    uvicorn.run(
        "app.main:app",
        host=host,
        port=8055,
        access_log=False,
    )
