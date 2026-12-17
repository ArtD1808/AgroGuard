"""Integration checks in a disposable PostgreSQL schema. Requires httpx."""

import asyncio
import secrets
from collections.abc import AsyncIterator
from datetime import datetime

import asyncpg
import bcrypt
import httpx
from app.config import settings
from app.database import get_db
from app.main import app
from app.services import automation
from sqlalchemy.ext.asyncio import (
    AsyncSession,
    async_sessionmaker,
    create_async_engine,
)
from week5_demo import DSN, SQL


async def run() -> None:
    schema = "ag_test_" + secrets.token_hex(8)
    conn = await asyncpg.connect(DSN)
    engine = create_async_engine(
        settings.database_url,
        connect_args={"server_settings": {"search_path": schema}},
    )
    sessions = async_sessionmaker(engine, expire_on_commit=False)
    original = automation.AsyncSessionLocal
    await conn.execute(f"CREATE SCHEMA {schema}")
    try:
        await conn.execute(f"SET search_path TO {schema}")
        for name in ("schema.sql", "seed.sql", "week5.sql", "week5.sql"):
            await conn.execute((SQL / name).read_text(encoding="utf-8-sig"))
        password = secrets.token_hex(8)
        await conn.execute(
            "UPDATE users SET password_hash=$1 WHERE id=1",
            bcrypt.hashpw(password.encode(), bcrypt.gensalt()).decode(),
        )
        automation.AsyncSessionLocal = sessions

        async def session() -> AsyncIterator[AsyncSession]:
            async with sessions() as db:
                yield db

        app.dependency_overrides[get_db] = session
        async with httpx.AsyncClient(
            transport=httpx.ASGITransport(app=app), base_url="http://test/api/"
        ) as client:
            await verify(client, conn, password)
    finally:
        app.dependency_overrides.clear()
        automation.AsyncSessionLocal = original
        await engine.dispose()
        await conn.execute("ROLLBACK")
        await conn.execute(f"DROP SCHEMA {schema} CASCADE")
        await conn.close()


async def verify(
    api: httpx.AsyncClient,
    conn: asyncpg.Connection,
    password: str,
) -> None:
    gh = "greenhouses/1/"
    assert (await api.get(gh + "settings")).status_code == 401
    auth = await api.post(
        "auth/login", json={"username": "serik.abenov", "password": password}
    )
    api.headers["Authorization"] = "Bearer " + auth.json()["access_token"]
    for path in (
        "auth/me",
        "greenhouses",
        gh + "dashboard",
        "crop-profiles",
        gh + "heat-guard",
        gh + "devices",
        "alerts?status=active",
    ):
        (await api.get(path)).raise_for_status()
    assert (await api.get("greenhouses/4/settings")).status_code == 404
    print("PASS login, Week 4 routes, ownership")
    cfg = (await api.get(gh + "settings")).json()
    for patch in (
        {"soil": -50},
        {"soil": 80},
        {"minutes": 0},
        {"start": 24},
        {"low": 32},
        {"unit": "X"},
        {"start": 8, "end": 8},
    ):
        result = await api.put(gh + "settings", json=cfg | patch)
        assert result.status_code == 422, patch
    assert (await api.get(gh + "settings")).json() == cfg

    async def water() -> bool:
        devices = (await api.get(gh + "devices")).json()["devices"]
        return next(d["is_on"] for d in devices if d["device_type"] == "irrigation")

    async def reading(temp: int, soil: int, hum: int = 60, lux: int = 12000) -> None:
        await conn.execute(
            """
            INSERT INTO sensor_readings
                (greenhouse_id,air_temp_c,air_humidity_pct,soil_moisture_pct,light_lux)
            VALUES (1,$1,$2,$3,$4)
        """,
            temp,
            hum,
            soil,
            lux,
        )
        await automation.tick()

    manual = gh + "devices/irrigation"
    (await api.patch(gh + "mode", json={"mode": "manual"})).raise_for_status()
    for state in [True, False]:
        (await api.post(manual, json={"is_on": state})).raise_for_status()
        assert await water() is state
    await reading(25, 20)
    assert not await water()
    (await api.patch(gh + "mode", json={"mode": "auto"})).raise_for_status()
    assert await water()
    assert (await api.post(manual, json={"is_on": False})).status_code == 409
    await conn.execute("""
        UPDATE devices SET auto_off_at=now()-interval '1 minute'
        WHERE greenhouse_id=1 AND device_type='irrigation'
    """)
    await automation.tick()
    await automation.tick()
    assert not await water()
    await reading(25, 55)
    await reading(25, 20)
    assert await water()
    print("PASS manual, auto, dry 20%, timer, no restart until normal")
    await reading(45, 20, 85, 250)
    await automation.tick()

    async def active() -> list[str]:
        data = (await api.get(gh + "alerts?status=active")).json()
        return sorted(a["alert_type"] for a in data if a["alert_type"] != "heat_guard")

    assert await active() == ["dry_soil", "high_humidity", "low_light", "overheat"]
    await reading(5, 95, 5)
    assert await active() == ["low_humidity", "low_temp", "wet_soil"]
    await reading(25, 55)
    assert not await active() and not await water()
    print("PASS 45 C, seven alert types, deduplication and recovery")
    hour = datetime.now(automation.LOCAL).hour
    cfg.update(soil=60, minutes=2, start=(hour - 1) % 24, end=(hour + 2) % 24, unit="F")
    (await api.put(gh + "settings", json=cfg)).raise_for_status()
    assert await water() and (await api.get(gh + "settings")).json() == cfg
    lamp = "SELECT is_on FROM devices WHERE greenhouse_id=1 AND device_type='lamps'"
    assert await conn.fetchval(lamp)
    cfg.update(soil=45, start=(hour + 2) % 24, end=(hour + 3) % 24)
    (await api.put(gh + "settings", json=cfg)).raise_for_status()
    assert not await water() and not await conn.fetchval(lamp)
    assert automation.in_schedule(1, 22, 6) and not automation.in_schedule(6, 22, 6)
    print("PASS threshold changes, validation, units, overnight lighting")
    counts: list[int] = []
    for period in ["day", "week", "month"]:
        data = (await api.get(gh + "history?period=" + period)).json()
        counts.append(len(data["points"]))
    assert 1 < counts[0] < counts[1] < counts[2]
    print("PASS day/week/month history", counts)


if __name__ == "__main__":
    asyncio.run(run())
