from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession
from app.database import get_db
from app.models import User
from app.schemas import LoginIn, LoginOut, UserOut
from app.security import create_access_token, get_current_user, verify_password

router = APIRouter(tags=["auth"])


def _to_user_out(user: User) -> UserOut:
    return UserOut(
        id=user.id,
        username=user.username,
        full_name=user.full_name,
        temp_unit=user.temp_unit,
        language=user.language,
    )


@router.post("/api/auth/login", response_model=LoginOut)
@router.post("/auth/login", response_model=LoginOut)
async def login(payload: LoginIn, db: AsyncSession = Depends(get_db)) -> LoginOut:
    username = payload.username.strip()
    result = await db.execute(select(User).where(User.username == username))
    user = result.scalar_one_or_none()
    if user is None or not verify_password(payload.password, user.password_hash):
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Неверный логин или пароль",
        )

    token = create_access_token(user.id, user.username)
    return LoginOut(
        access_token=token,
        token_type="bearer",
        user=_to_user_out(user),
    )


@router.get("/api/auth/me", response_model=UserOut)
@router.get("/auth/me", response_model=UserOut)
async def get_me(current_user: User = Depends(get_current_user)) -> UserOut:
    return _to_user_out(current_user)
