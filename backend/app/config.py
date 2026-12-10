import os
from pathlib import Path
from dotenv import load_dotenv

BASE_DIR = Path(__file__).resolve().parent.parent
load_dotenv(BASE_DIR / ".env")


class Settings:
    def __init__(self) -> None:
        database_url = os.getenv("DATABASE_URL", "").strip()
        if not database_url:
            raise RuntimeError("DATABASE_URL environment variable is required in backend/.env")
        self.database_url: str = database_url
        self.jwt_secret: str = os.getenv("JWT_SECRET", "")
        self.api_host: str = os.getenv("API_HOST", "0.0.0.0")
        self.api_port: int = int(os.getenv("API_PORT", "8000"))
        self.default_owner_id: int = int(os.getenv("DEFAULT_OWNER_ID", "1"))


settings = Settings()
