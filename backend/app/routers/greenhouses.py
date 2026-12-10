from datetime import datetime, timedelta, timezone
from typing import Literal
from fastapi import APIRouter, Depends, HTTPException, Query, status
from sqlalchemy import desc, func, select, update
from sqlalchemy.ext.asyncio import AsyncSession
from app.database import get_db
from app.models import Alert, Device, DeviceEvent, Greenhouse, HeatGuardForecast, SensorReading, User
from app.schemas import (
    AlertOut,
    DashboardOut,
    DeviceEventOut,
    DeviceOut,
    DeviceToggleIn,
    DeviceToggleOut,
    DrySoilIntervalOut,
    GreenhouseDevicesOut,
    GreenhouseSummaryOut,
    HeatGuardDetailOut,
    HistoryOut,
    HistoryPointOut,
    HistorySummaryOut,
    HistoryThresholdsOut,
    ModeUpdateIn,
    ModeUpdateOut,
    ReadingsOut,
    ThresholdsOut,
)
from app.security import get_current_user
from app.services.heat_guard import build_heat_guard_detail, to_compact

router = APIRouter(prefix="/api", tags=["greenhouses"])


async def get_owned_greenhouse(
    db: AsyncSession, greenhouse_id: int, owner_id: int
) -> Greenhouse:
    stmt = select(Greenhouse).where(
        Greenhouse.id == greenhouse_id,
        Greenhouse.owner_id == owner_id,
    )
    res = await db.execute(stmt)
    gh = res.scalar_one_or_none()
    if gh is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND,
            detail="Теплица не найдена",
        )
    return gh


def evaluate_status(
    gh: Greenhouse,
    latest: SensorReading | None,
    hg_risk: str,
    eta_minutes: int | None,
) -> tuple[str, str]:
    if latest is None:
        return ("warning", "Нет свежих показаний датчиков")

    air_t = float(latest.air_temp_c)
    soil_m = float(latest.soil_moisture_pct)
    air_h = float(latest.air_humidity_pct)
    t_min = float(gh.min_air_temp)
    t_max = float(gh.max_air_temp)
    s_min = float(gh.min_soil_moisture)

    if air_t > t_max:
        return ("critical", f"КРИТИЧНО: перегрев {air_t:.1f} °C (порог {t_max:.1f} °C)")
    if air_t < t_min:
        return ("critical", f"КРИТИЧНО: низкая температура {air_t:.1f} °C (мин. {t_min:.1f} °C)")
    if soil_m < s_min:
        level = "critical" if soil_m <= s_min - 15.0 else "warning"
        prefix = "КРИТИЧНО" if level == "critical" else "Внимание"
        return (level, f"{prefix}: сухая почва {soil_m:.1f}% (мин. {s_min:.1f}%)")
    if hg_risk in ("critical", "warning") and eta_minutes is not None:
        return ("warning", f"Внимание: перегрев через {eta_minutes} мин")
    if air_h < float(gh.min_air_humidity) or air_h > float(gh.max_air_humidity):
        return ("warning", f"Внимание: влажность воздуха {air_h:.1f}% вне нормы")
    return ("ok", "Все показатели в норме")


@router.get("/greenhouses", response_model=list[GreenhouseSummaryOut])
async def list_greenhouses(
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> list[GreenhouseSummaryOut]:
    res = await db.execute(
        select(Greenhouse)
        .where(Greenhouse.owner_id == current_user.id)
        .order_by(Greenhouse.id)
    )
    greenhouses = res.scalars().all()
    items: list[GreenhouseSummaryOut] = []

    for gh in greenhouses:
        sr_res = await db.execute(
            select(SensorReading)
            .where(SensorReading.greenhouse_id == gh.id)
            .order_by(desc(SensorReading.recorded_at))
            .limit(1)
        )
        latest = sr_res.scalar_one_or_none()

        hg_res = await db.execute(
            select(HeatGuardForecast)
            .where(HeatGuardForecast.greenhouse_id == gh.id)
            .order_by(desc(HeatGuardForecast.computed_at))
            .limit(1)
        )
        hg = hg_res.scalar_one_or_none()
        hg_risk = hg.risk_level if hg else "safe"
        eta_min = hg.eta_minutes if hg else None
        st_code, _ = evaluate_status(gh, latest, hg_risk, eta_min)

        cp = gh.crop_profile
        items.append(
            GreenhouseSummaryOut(
                id=gh.id,
                name=gh.name,
                area_sqm=float(gh.area_sqm),
                mode=gh.mode,
                crop_profile=cp.code if cp else "tomatoes",
                crop_name_ru=cp.name_ru if cp else "Томаты",
                crop_name_kz=cp.name_kz if cp else "Қызанақ",
                status=st_code,
                air_temp_c=float(latest.air_temp_c) if latest else 0.0,
                soil_moisture_pct=float(latest.soil_moisture_pct) if latest else 0.0,
                recorded_at=latest.recorded_at if latest else None,
            )
        )

    return items


@router.get("/greenhouses/{greenhouse_id}/dashboard", response_model=DashboardOut)
async def get_dashboard(
    greenhouse_id: int,
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> DashboardOut:
    gh = await get_owned_greenhouse(db, greenhouse_id, current_user.id)

    sr_res = await db.execute(
        select(SensorReading)
        .where(SensorReading.greenhouse_id == gh.id)
        .order_by(desc(SensorReading.recorded_at))
        .limit(30)
    )
    recent = list(sr_res.scalars().all())
    latest = recent[0] if recent else None

    hg_res = await db.execute(
        select(HeatGuardForecast)
        .where(HeatGuardForecast.greenhouse_id == gh.id)
        .order_by(desc(HeatGuardForecast.computed_at))
        .limit(1)
    )
    saved_hg = hg_res.scalar_one_or_none()

    hg_detail = build_heat_guard_detail(gh, recent, saved_hg)
    hg_compact = to_compact(hg_detail)
    st_code, st_msg = evaluate_status(gh, latest, hg_compact.risk_level, hg_compact.eta_minutes)

    cp = gh.crop_profile
    now_utc = datetime.now(timezone.utc)

    return DashboardOut(
        greenhouse_id=gh.id,
        name=gh.name,
        area_sqm=float(gh.area_sqm),
        crop_profile=cp.code if cp else "tomatoes",
        crop_name_ru=cp.name_ru if cp else "Томаты",
        mode=gh.mode,
        status=st_code,
        status_message_ru=st_msg,
        recorded_at=latest.recorded_at if latest else now_utc,
        readings=ReadingsOut(
            air_temp_c=float(latest.air_temp_c) if latest else 0.0,
            air_humidity_pct=float(latest.air_humidity_pct) if latest else 0.0,
            soil_moisture_pct=float(latest.soil_moisture_pct) if latest else 0.0,
            light_lux=latest.light_lux if latest else 0,
        ),
        thresholds=ThresholdsOut(
            air_temp_min=float(gh.min_air_temp),
            air_temp_max=float(gh.max_air_temp),
            air_humidity_min=float(gh.min_air_humidity),
            air_humidity_max=float(gh.max_air_humidity),
            soil_moisture_min=float(gh.min_soil_moisture),
            soil_moisture_max=float(gh.max_soil_moisture),
            light_lux_min=gh.min_light_lux,
        ),
        heat_guard=hg_compact,
    )


@router.get("/greenhouses/{greenhouse_id}/heat-guard", response_model=HeatGuardDetailOut)
async def get_heat_guard(
    greenhouse_id: int,
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> HeatGuardDetailOut:
    gh = await get_owned_greenhouse(db, greenhouse_id, current_user.id)

    sr_res = await db.execute(
        select(SensorReading)
        .where(SensorReading.greenhouse_id == gh.id)
        .order_by(desc(SensorReading.recorded_at))
        .limit(30)
    )
    recent = list(sr_res.scalars().all())

    hg_res = await db.execute(
        select(HeatGuardForecast)
        .where(HeatGuardForecast.greenhouse_id == gh.id)
        .order_by(desc(HeatGuardForecast.computed_at))
        .limit(1)
    )
    saved_hg = hg_res.scalar_one_or_none()
    return build_heat_guard_detail(gh, recent, saved_hg)


@router.get("/greenhouses/{greenhouse_id}/devices", response_model=GreenhouseDevicesOut)
async def get_devices(
    greenhouse_id: int,
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> GreenhouseDevicesOut:
    gh = await get_owned_greenhouse(db, greenhouse_id, current_user.id)

    dev_res = await db.execute(
        select(Device).where(Device.greenhouse_id == gh.id).order_by(Device.id)
    )
    devices = list(dev_res.scalars().all())
    dev_map = {d.id: d for d in devices}

    ev_res = await db.execute(
        select(DeviceEvent)
        .where(DeviceEvent.greenhouse_id == gh.id)
        .order_by(desc(DeviceEvent.created_at))
        .limit(10)
    )
    events = list(ev_res.scalars().all())

    return GreenhouseDevicesOut(
        greenhouse_id=gh.id,
        greenhouse_name=gh.name,
        mode=gh.mode,
        devices=[
            DeviceOut(
                id=d.id,
                greenhouse_id=d.greenhouse_id,
                device_type=d.device_type,
                display_name=d.display_name,
                is_on=d.is_on,
                auto_off_at=d.auto_off_at,
                updated_at=d.updated_at,
            )
            for d in devices
        ],
        recent_events=[
            DeviceEventOut(
                id=e.id,
                device_id=e.device_id,
                device_type=dev_map[e.device_id].device_type if e.device_id in dev_map else "unknown",
                display_name=dev_map[e.device_id].display_name if e.device_id in dev_map else "Устройство",
                new_state=e.new_state,
                source=e.source,
                note=e.note,
                created_at=e.created_at,
            )
            for e in events
        ],
    )


async def collect_greenhouse_alerts(
    db: AsyncSession, gh: Greenhouse, status_filter: str
) -> list[AlertOut]:
    stmt = select(Alert).where(Alert.greenhouse_id == gh.id)
    if status_filter == "active":
        stmt = stmt.where(Alert.is_resolved.is_(False))
    elif status_filter == "resolved":
        stmt = stmt.where(Alert.is_resolved.is_(True))
    stmt = stmt.order_by(Alert.is_resolved.asc(), desc(Alert.created_at))

    res = await db.execute(stmt)
    rows = list(res.scalars().all())

    items = [
        AlertOut(
            id=a.id,
            greenhouse_id=a.greenhouse_id,
            greenhouse_name=gh.name,
            severity=a.severity,
            alert_type=a.alert_type,
            message_ru=a.message_ru,
            is_resolved=a.is_resolved,
            created_at=a.created_at,
            resolved_at=a.resolved_at,
        )
        for a in rows
    ]

    if status_filter in ("all", "active"):
        sr_res = await db.execute(
            select(SensorReading)
            .where(SensorReading.greenhouse_id == gh.id)
            .order_by(desc(SensorReading.recorded_at))
            .limit(1)
        )
        latest = sr_res.scalar_one_or_none()
        if latest is not None:
            cp_name = gh.crop_profile.name_ru if gh.crop_profile else "Культура"
            air_t = float(latest.air_temp_c)
            soil_m = float(latest.soil_moisture_pct)
            if air_t > float(gh.max_air_temp):
                items.insert(
                    0,
                    AlertOut(
                        id=900000 + gh.id * 10 + 1,
                        greenhouse_id=gh.id,
                        greenhouse_name=gh.name,
                        severity="critical",
                        alert_type="overheat",
                        message_ru=(
                            f"{gh.name} ({cp_name}): критический перегрев {air_t:.1f} °C "
                            f"(порог {float(gh.max_air_temp):.1f} °C). Откройте вентиляцию!"
                        ),
                        is_resolved=False,
                        created_at=latest.recorded_at,
                        resolved_at=None,
                    ),
                )
            if soil_m < float(gh.min_soil_moisture):
                items.insert(
                    0,
                    AlertOut(
                        id=900000 + gh.id * 10 + 2,
                        greenhouse_id=gh.id,
                        greenhouse_name=gh.name,
                        severity="critical" if soil_m <= float(gh.min_soil_moisture) - 15.0 else "warning",
                        alert_type="dry_soil",
                        message_ru=(
                            f"{gh.name} ({cp_name}): сухая почва {soil_m:.1f}% "
                            f"(ниже нормы {float(gh.min_soil_moisture):.1f}%). Требуется полив!"
                        ),
                        is_resolved=False,
                        created_at=latest.recorded_at,
                        resolved_at=None,
                    ),
                )

    return items


@router.get("/greenhouses/{greenhouse_id}/alerts", response_model=list[AlertOut])
async def get_greenhouse_alerts(
    greenhouse_id: int,
    status_filter: str = Query(default="all", alias="status", pattern="^(active|resolved|all)$"),
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> list[AlertOut]:
    gh = await get_owned_greenhouse(db, greenhouse_id, current_user.id)
    return await collect_greenhouse_alerts(db, gh, status_filter)


@router.get("/alerts", response_model=list[AlertOut])
async def get_all_owner_alerts(
    status_filter: str = Query(default="all", alias="status", pattern="^(active|resolved|all)$"),
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> list[AlertOut]:
    gh_res = await db.execute(
        select(Greenhouse).where(Greenhouse.owner_id == current_user.id).order_by(Greenhouse.id)
    )
    greenhouses = list(gh_res.scalars().all())
    combined: list[AlertOut] = []
    for gh in greenhouses:
        combined.extend(await collect_greenhouse_alerts(db, gh, status_filter))
    combined.sort(key=lambda a: (a.is_resolved, -a.created_at.timestamp()))
    return combined


@router.get("/greenhouses/{greenhouse_id}/history", response_model=HistoryOut)
async def get_history(
    greenhouse_id: int,
    period: str = Query(default="week", pattern="^(day|week|month)$"),
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> HistoryOut:
    gh = await get_owned_greenhouse(db, greenhouse_id, current_user.id)

    latest_res = await db.execute(
        select(SensorReading.recorded_at)
        .where(SensorReading.greenhouse_id == gh.id)
        .order_by(desc(SensorReading.recorded_at))
        .limit(1)
    )
    anchor = latest_res.scalar_one_or_none() or datetime.now(timezone.utc)

    if period == "day":
        cutoff = anchor - timedelta(hours=24)
    elif period == "week":
        cutoff = anchor - timedelta(days=7)
    else:
        cutoff = anchor - timedelta(days=30)

    sr_res = await db.execute(
        select(SensorReading)
        .where(
            SensorReading.greenhouse_id == gh.id,
            SensorReading.recorded_at >= cutoff,
        )
        .order_by(SensorReading.recorded_at.asc())
    )
    rows = list(sr_res.scalars().all())

    t_min = float(gh.min_air_temp)
    t_max = float(gh.max_air_temp)
    s_min = float(gh.min_soil_moisture)
    s_max = float(gh.max_soil_moisture)

    weekdays_ru = ["Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс"]

    points: list[HistoryPointOut] = []
    dry_intervals: list[DrySoilIntervalOut] = []
    cur_start: datetime | None = None
    cur_end: datetime | None = None
    cur_min_soil: float = 100.0

    for r in rows:
        air_t = float(r.air_temp_c)
        soil_m = float(r.soil_moisture_pct)
        is_dry = soil_m < s_min
        is_hot = air_t > t_max

        local_dt = r.recorded_at.astimezone()
        if period == "day":
            lbl = local_dt.strftime("%H:%M")
        elif period == "week":
            lbl = f"{weekdays_ru[local_dt.weekday()]} {local_dt.strftime('%H:%M')}"
        else:
            lbl = local_dt.strftime("%d.%m")

        points.append(
            HistoryPointOut(
                recorded_at=r.recorded_at,
                label=lbl,
                air_temp_c=air_t,
                air_humidity_pct=float(r.air_humidity_pct),
                soil_moisture_pct=soil_m,
                light_lux=r.light_lux,
                is_dry_soil=is_dry,
                is_overheat=is_hot,
            )
        )

        if is_dry:
            if cur_start is None:
                cur_start = r.recorded_at
                cur_min_soil = soil_m
            cur_end = r.recorded_at
            cur_min_soil = min(cur_min_soil, soil_m)
        elif cur_start is not None and cur_end is not None:
            st_l = cur_start.astimezone()
            en_l = cur_end.astimezone()
            dry_intervals.append(
                DrySoilIntervalOut(
                    start_at=cur_start,
                    end_at=cur_end,
                    min_soil_moisture_pct=cur_min_soil,
                    summary_ru=(
                        f"{weekdays_ru[st_l.weekday()]} {st_l.strftime('%H:%M')} - "
                        f"{weekdays_ru[en_l.weekday()]} {en_l.strftime('%H:%M')} "
                        f"(мин. {cur_min_soil:.1f}% при норме от {s_min:.0f}%)"
                    ),
                )
            )
            cur_start = None
            cur_end = None
            cur_min_soil = 100.0

    if cur_start is not None and cur_end is not None:
        st_l = cur_start.astimezone()
        en_l = cur_end.astimezone()
        dry_intervals.append(
            DrySoilIntervalOut(
                start_at=cur_start,
                end_at=cur_end,
                min_soil_moisture_pct=cur_min_soil,
                summary_ru=(
                    f"{weekdays_ru[st_l.weekday()]} {st_l.strftime('%H:%M')} - "
                    f"{weekdays_ru[en_l.weekday()]} {en_l.strftime('%H:%M')} "
                    f"(мин. {cur_min_soil:.1f}% при норме от {s_min:.0f}%)"
                ),
            )
        )

    days_span = 0.0
    if len(rows) >= 2:
        days_span = round((rows[-1].recorded_at - rows[0].recorded_at).total_seconds() / 86400.0, 1)

    max_temp = max((p.air_temp_c for p in points), default=0.0)
    min_soil = min((p.soil_moisture_pct for p in points), default=0.0)
    dry_cnt = sum(1 for p in points if p.is_dry_soil)
    hot_cnt = sum(1 for p in points if p.is_overheat)

    return HistoryOut(
        greenhouse_id=gh.id,
        greenhouse_name=gh.name,
        period=period,
        days_span=days_span,
        total_points=len(points),
        thresholds=HistoryThresholdsOut(
            air_temp_min=t_min,
            air_temp_max=t_max,
            soil_moisture_min=s_min,
            soil_moisture_max=s_max,
        ),
        summary=HistorySummaryOut(
            max_air_temp_c=max_temp,
            min_soil_moisture_pct=min_soil,
            dry_readings_count=dry_cnt,
            overheat_readings_count=hot_cnt,
        ),
        points=points,
        dry_soil_intervals=dry_intervals,
    )


@router.post("/greenhouses/{greenhouse_id}/devices/{device_type}", response_model=DeviceToggleOut)
async def toggle_device(
    greenhouse_id: int,
    device_type: Literal["irrigation", "ventilation", "lamps", "heating"],
    payload: DeviceToggleIn,
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> DeviceToggleOut:
    user_id = current_user.id
    user_full_name = current_user.full_name

    if db.in_transaction():
        await db.commit()

    async with db.begin():
        gh = await get_owned_greenhouse(db, greenhouse_id, user_id)

        dev_res = await db.execute(
            select(Device)
            .where(
                Device.greenhouse_id == gh.id,
                Device.device_type == device_type,
            )
            .with_for_update()
        )
        device = dev_res.scalar_one_or_none()
        if device is None:
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND,
                detail="Устройство не найдено",
            )

        duration: int | None = None
        if device_type == "irrigation" and payload.is_on:
            duration = payload.duration_minutes or (
                gh.crop_profile.default_watering_min if gh.crop_profile else 10
            )
            auto_off_expr = func.now() + timedelta(minutes=duration)
        else:
            auto_off_expr = None

        upd_res = await db.execute(
            update(Device)
            .where(Device.id == device.id)
            .values(
                is_on=payload.is_on,
                auto_off_at=auto_off_expr,
                updated_at=func.now(),
            )
            .returning(Device.is_on, Device.auto_off_at, Device.updated_at)
        )
        updated_row = upd_res.one()

        if payload.is_on:
            if duration is not None:
                note = f"{device.display_name} включен вручную ({user_full_name}, автооткл. через {duration} мин)"
                message_ru = f"{device.display_name}: ВКЛЮЧЕН ({duration} мин)"
            else:
                note = f"{device.display_name}: включено вручную ({user_full_name})"
                message_ru = f"{device.display_name}: ВКЛЮЧЕНО"
        else:
            note = f"{device.display_name}: выключено вручную ({user_full_name})"
            state_word = "ВЫКЛЮЧЕН" if device_type in ("irrigation", "heating") else "ВЫКЛЮЧЕНО"
            message_ru = f"{device.display_name}: {state_word}"

        event = DeviceEvent(
            device_id=device.id,
            greenhouse_id=gh.id,
            triggered_by_user_id=user_id,
            new_state=payload.is_on,
            source="manual",
            note=note[:180],
        )
        db.add(event)
        await db.flush()

        return DeviceToggleOut(
            device_id=device.id,
            greenhouse_id=gh.id,
            device_type=device.device_type,
            display_name=device.display_name,
            is_on=updated_row.is_on,
            auto_off_at=updated_row.auto_off_at,
            updated_at=updated_row.updated_at,
            event_id=event.id,
            source="manual",
            message_ru=message_ru,
        )


@router.patch("/greenhouses/{greenhouse_id}/mode", response_model=ModeUpdateOut)
async def update_greenhouse_mode(
    greenhouse_id: int,
    payload: ModeUpdateIn,
    current_user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> ModeUpdateOut:
    user_id = current_user.id

    if db.in_transaction():
        await db.commit()

    async with db.begin():
        gh = await get_owned_greenhouse(db, greenhouse_id, user_id)
        upd_res = await db.execute(
            update(Greenhouse)
            .where(Greenhouse.id == gh.id)
            .values(mode=payload.mode, updated_at=func.now())
            .returning(Greenhouse.mode, Greenhouse.updated_at)
        )
        updated_row = upd_res.one()

        mode_label = "Автомат" if updated_row.mode == "auto" else "Ручной"
        return ModeUpdateOut(
            greenhouse_id=gh.id,
            mode=updated_row.mode,
            updated_at=updated_row.updated_at,
            message_ru=f"Режим теплицы «{gh.name}»: {mode_label}",
        )
