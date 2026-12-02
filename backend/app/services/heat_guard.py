from datetime import timedelta
from app.models import Greenhouse, HeatGuardForecast, SensorReading
from app.schemas import HeatGuardCompactOut, HeatGuardDetailOut, RegressionPointOut


def compute_ols(points: list[tuple[float, float]]) -> tuple[float, float, float]:
    n = len(points)
    if n < 2:
        return (points[0][1] if points else 0.0, 0.0, 0.0)
    mean_x = sum(p[0] for p in points) / n
    mean_y = sum(p[1] for p in points) / n
    ss_xx = sum((p[0] - mean_x) ** 2 for p in points)
    ss_yy = sum((p[1] - mean_y) ** 2 for p in points)
    ss_xy = sum((p[0] - mean_x) * (p[1] - mean_y) for p in points)
    if ss_xx <= 1e-9:
        return (mean_y, 0.0, 0.0)
    slope = ss_xy / ss_xx
    intercept = mean_y - slope * mean_x
    if ss_yy <= 1e-9:
        r_sq = 1.0
    else:
        r_sq = max(0.0, min(1.0, (ss_xy ** 2) / (ss_xx * ss_yy)))
    return (intercept, slope, r_sq)


def build_heat_guard_detail(
    greenhouse: Greenhouse,
    recent_readings: list[SensorReading],
    saved_forecast: HeatGuardForecast | None,
) -> HeatGuardDetailOut:
    t_max = float(greenhouse.max_air_temp)
    fallback_warn = round(t_max - 2.0, 1)
    crop_name = greenhouse.crop_profile.name_ru if greenhouse.crop_profile else "Томаты"

    if not recent_readings:
        return HeatGuardDetailOut(
            greenhouse_id=greenhouse.id,
            greenhouse_name=greenhouse.name,
            crop_name_ru=crop_name,
            t_max_c=t_max,
            t_now_c=24.0,
            predicted_temp_2h_c=24.0,
            slope_c_per_min=0.0,
            r_squared=0.0,
            eta_minutes=None,
            risk_level="learning",
            is_learning=True,
            learning_minutes_collected=0,
            learning_minutes_required=120,
            fallback_warn_temp_c=fallback_warn,
            history_points=[],
            forecast_points=[],
        )

    ordered = sorted(recent_readings, key=lambda r: r.recorded_at)
    latest = ordered[-1]
    t_now = float(latest.air_temp_c)
    cutoff = latest.recorded_at - timedelta(minutes=125)
    window = [r for r in ordered if r.recorded_at >= cutoff]

    span_minutes = 0
    if len(window) >= 2:
        span_minutes = min(120, max(15, int((window[-1].recorded_at - window[0].recorded_at).total_seconds() / 60)))

    xy = [
        ((r.recorded_at - latest.recorded_at).total_seconds() / 60.0, float(r.air_temp_c))
        for r in window
    ]

    if len(window) >= 6 and span_minutes >= 90:
        intercept, slope, r_sq = compute_ols(xy)
        pred_2h = round(intercept + slope * 120.0, 1)
        is_learning = False
        collected = 120
    elif saved_forecast is not None and saved_forecast.risk_level != "learning":
        slope = float(saved_forecast.slope_c_per_min)
        r_sq = float(saved_forecast.r_squared)
        pred_2h = float(saved_forecast.predicted_temp_2h)
        is_learning = False
        collected = 120
    else:
        slope = 0.0
        r_sq = float(saved_forecast.r_squared) if saved_forecast else 0.0
        pred_2h = t_now
        is_learning = True
        collected = max(45, span_minutes)

    eta_min: int | None = None
    if t_now >= t_max:
        eta_min = 0
        risk = "critical"
    elif is_learning:
        risk = "warning" if t_now >= fallback_warn else "learning"
    elif r_sq >= 0.6 and slope > 0.005:
        raw_eta = (t_max - t_now) / slope
        if 0 < raw_eta <= 120:
            eta_min = max(1, int(round(raw_eta)))
            risk = "critical" if eta_min <= 30 else "warning"
        else:
            risk = "safe"
    else:
        risk = "safe"

    hist_pts = [
        RegressionPointOut(
            minute_offset=int(round((r.recorded_at - latest.recorded_at).total_seconds() / 60.0)),
            temp_c=float(r.air_temp_c),
        )
        for r in window[-13:]
    ]

    forecast_pts: list[RegressionPointOut] = [RegressionPointOut(minute_offset=0, temp_c=t_now)]
    if eta_min is not None and 0 < eta_min < 120:
        forecast_pts.append(RegressionPointOut(minute_offset=eta_min, temp_c=t_max))
    forecast_pts.append(RegressionPointOut(minute_offset=120, temp_c=pred_2h))

    return HeatGuardDetailOut(
        greenhouse_id=greenhouse.id,
        greenhouse_name=greenhouse.name,
        crop_name_ru=crop_name,
        t_max_c=t_max,
        t_now_c=t_now,
        predicted_temp_2h_c=pred_2h,
        slope_c_per_min=round(slope, 4),
        r_squared=round(r_sq, 3),
        eta_minutes=eta_min,
        risk_level=risk,
        is_learning=is_learning,
        learning_minutes_collected=collected,
        learning_minutes_required=120,
        fallback_warn_temp_c=fallback_warn,
        history_points=hist_pts,
        forecast_points=forecast_pts,
    )


def to_compact(detail: HeatGuardDetailOut) -> HeatGuardCompactOut:
    return HeatGuardCompactOut(
        risk_level=detail.risk_level,
        eta_minutes=detail.eta_minutes,
        slope_c_per_min=detail.slope_c_per_min,
        r_squared=detail.r_squared,
        predicted_temp_2h_c=detail.predicted_temp_2h_c,
        is_learning=detail.is_learning,
    )
