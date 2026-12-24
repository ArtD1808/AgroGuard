import asyncio
import logging
from datetime import UTC, datetime, timedelta, timezone
from decimal import Decimal

from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession

from app.database import AsyncSessionLocal
from app.models import Alert, Device, DeviceEvent, Greenhouse, SensorReading

LOCAL = timezone(timedelta(hours=5))
logger = logging.getLogger(__name__)


def in_schedule(hour: int, start: int, end: int) -> bool:
    return (hour - start) % 24 < (end - start) % 24


def violations(gh: Greenhouse, r: SensorReading) -> dict[str, str]:
    result: dict[str, str] = {}

    def check(
        low: str,
        high: str,
        name: str,
        value: Decimal,
        minimum: Decimal,
        maximum: Decimal,
        unit: str,
    ) -> None:
        if not minimum <= value <= maximum:
            key = low if value < minimum else high
            result[key] = f"{name}: {value} {unit}. Норма {minimum}–{maximum} {unit}."

    check(
        "low_temp",
        "overheat",
        "Температура",
        r.air_temp_c,
        gh.min_air_temp,
        gh.max_air_temp,
        "°C",
    )
    check(
        "dry_soil",
        "wet_soil",
        "Влажность почвы",
        r.soil_moisture_pct,
        gh.min_soil_moisture,
        gh.max_soil_moisture,
        "%",
    )
    check(
        "low_humidity",
        "high_humidity",
        "Влажность воздуха",
        r.air_humidity_pct,
        gh.min_air_humidity,
        gh.max_air_humidity,
        "%",
    )
    if r.light_lux < gh.min_light_lux:
        result["low_light"] = f"Свет: {r.light_lux} лк. Минимум {gh.min_light_lux} лк."
    return result


async def evaluate(db: AsyncSession, gh: Greenhouse) -> None:
    """Caller holds the greenhouse row lock until commit."""
    now = datetime.now(UTC)
    reading = await db.scalar(
        select(SensorReading)
        .where(SensorReading.greenhouse_id == gh.id)
        .order_by(SensorReading.recorded_at.desc(), SensorReading.id.desc())
        .limit(1)
    )
    alarms = violations(gh, reading) if reading else {}
    if reading:
        pending = alarms.copy()
        active = await db.scalars(
            select(Alert).where(
                Alert.greenhouse_id == gh.id,
                Alert.is_resolved.is_(False),
                Alert.alert_type != "heat_guard",
            )
        )
        for alert in active:
            message = pending.pop(alert.alert_type, None)
            if message is None:
                alert.is_resolved = True
                alert.resolved_at = now
            else:
                alert.message_ru = message
        for key, message in pending.items():
            db.add(
                Alert(
                    greenhouse_id=gh.id,
                    alert_type=key,
                    message_ru=message,
                    severity="critical"
                    if key in {"overheat", "low_temp", "dry_soil"}
                    else "warning",
                )
            )

    automatic = gh.mode == "auto" and reading is not None
    dry = "dry_soil" in alarms
    if not dry or not automatic:
        gh.water_locked = False
    targets = {
        "heating": "low_temp" in alarms,
        "ventilation": "overheat" in alarms
        or ("high_humidity" in alarms and "low_temp" not in alarms),
        "lamps": in_schedule(now.astimezone(LOCAL).hour, gh.light_start, gh.light_end),
        "irrigation": dry and not gh.water_locked,
    }
    devices = await db.scalars(
        select(Device).where(Device.greenhouse_id == gh.id).with_for_update()
    )
    for device in devices:
        expired = device.auto_off_at is not None and device.auto_off_at <= now
        if not automatic and not expired:
            continue
        kind = device.device_type
        target = targets[kind] if automatic else False
        if kind == "irrigation" and expired:
            gh.water_locked = automatic and dry
            target = False
        if target == device.is_on:
            if target and kind == "irrigation" and not device.auto_off_at:
                device.auto_off_at = now + timedelta(minutes=gh.water_minutes)
            continue
        device.is_on = target
        device.updated_at = now
        device.auto_off_at = (
            now + timedelta(minutes=gh.water_minutes)
            if target and kind == "irrigation"
            else None
        )
        db.add(
            DeviceEvent(
                device_id=device.id,
                greenhouse_id=gh.id,
                source="auto",
                new_state=target,
                note="Таймер" if expired else "Правило теплицы",
            )
        )


async def tick() -> None:
    async with AsyncSessionLocal() as db:
        ids = list(await db.scalars(select(Greenhouse.id)))
    for greenhouse_id in ids:
        async with AsyncSessionLocal.begin() as db:
            gh = await db.get(
                Greenhouse,
                greenhouse_id,
                with_for_update={"of": Greenhouse, "skip_locked": True},
            )
            if gh:
                await evaluate(db, gh)


async def run_rules() -> None:
    while True:
        try:
            await tick()
        except Exception:
            logger.exception("Automation cycle failed")
        await asyncio.sleep(2)
