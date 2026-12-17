from decimal import Decimal
from typing import Literal

from fastapi import APIRouter, Depends, HTTPException
from pydantic import BaseModel, Field
from sqlalchemy.ext.asyncio import AsyncSession

from app.database import get_db
from app.models import Greenhouse, User
from app.routers.greenhouses import get_owned_greenhouse
from app.security import get_current_user
from app.services.automation import evaluate

router = APIRouter(prefix="/api/greenhouses", tags=["settings"])


class Preferences(BaseModel):
    low: float = Field(ge=-40, le=80, multiple_of=0.1)
    high: float = Field(ge=-40, le=80, multiple_of=0.1)
    soil: float = Field(ge=0, le=100, multiple_of=0.1)
    minutes: int = Field(ge=1, le=60)
    start: int = Field(ge=0, le=23)
    end: int = Field(ge=0, le=23)
    unit: Literal["C", "F"]


@router.get("/{greenhouse_id}/settings")
async def read_settings(
    greenhouse_id: int,
    user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> Preferences:
    gh = await get_owned_greenhouse(db, greenhouse_id, user.id)
    return Preferences(
        low=float(gh.min_air_temp),
        high=float(gh.max_air_temp),
        soil=float(gh.min_soil_moisture),
        minutes=gh.water_minutes,
        start=gh.light_start,
        end=gh.light_end,
        unit=user.temp_unit,
    )


@router.put("/{greenhouse_id}/settings")
async def save_settings(
    greenhouse_id: int,
    data: Preferences,
    user: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> Preferences:
    gh = await get_owned_greenhouse(db, greenhouse_id, user.id)
    await db.refresh(gh, with_for_update={"of": Greenhouse})
    if data.low >= data.high or data.start == data.end:
        raise HTTPException(422, "Проверьте диапазон и расписание")
    if Decimal(str(data.soil)) >= gh.max_soil_moisture:
        raise HTTPException(
            422, f"Минимум почвы должен быть ниже {gh.max_soil_moisture}%"
        )
    gh.min_air_temp = Decimal(str(data.low))
    gh.max_air_temp = Decimal(str(data.high))
    gh.min_soil_moisture = Decimal(str(data.soil))
    gh.water_minutes = data.minutes
    gh.light_start = data.start
    gh.light_end = data.end
    user.temp_unit = data.unit
    await evaluate(db, gh)
    await db.commit()
    return data
