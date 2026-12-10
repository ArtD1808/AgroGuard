from fastapi import APIRouter, Depends
from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession
from app.database import get_db
from app.models import CropProfile, User
from app.schemas import CropProfileOut
from app.security import get_current_user

router = APIRouter(prefix="/api", tags=["crop-profiles"])


@router.get("/crop-profiles", response_model=list[CropProfileOut])
async def list_crop_profiles(
    _: User = Depends(get_current_user),
    db: AsyncSession = Depends(get_db),
) -> list[CropProfileOut]:
    result = await db.execute(select(CropProfile).order_by(CropProfile.id))
    profiles = result.scalars().all()
    return [
        CropProfileOut(
            id=p.id,
            code=p.code,
            name_ru=p.name_ru,
            name_kz=p.name_kz,
            opt_temp_min=float(p.opt_temp_min),
            opt_temp_max=float(p.opt_temp_max),
            opt_humidity_min=float(p.opt_humidity_min),
            opt_humidity_max=float(p.opt_humidity_max),
            opt_soil_min=float(p.opt_soil_min),
            opt_soil_max=float(p.opt_soil_max),
            light_hours_start=p.light_hours_start,
            light_hours_end=p.light_hours_end,
            default_watering_min=p.default_watering_min,
        )
        for p in profiles
    ]
