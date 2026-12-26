"""Configuration par variables d'environnement (équivalent de application.properties).

Les valeurs par défaut conviennent au poste local ; Docker les surcharge.
"""
import os
from dataclasses import dataclass, field


def _env(name: str, default: str):
    return field(default_factory=lambda: os.getenv(name, default))


def _flag(name: str):
    return field(default_factory=lambda: os.getenv(name, "true").lower() == "true")


@dataclass
class Settings:
    app_name: str = "ms-patient-service"
    server_port: int = field(default_factory=lambda: int(os.getenv("SERVER_PORT", "8083")))

    db_host: str = _env("DB_HOST", "localhost")
    db_port: str = _env("DB_PORT", "5432")
    db_name: str = _env("DB_NAME", "patient_db")
    db_user: str = _env("DB_USER", "postgres")
    db_password: str = _env("DB_PASSWORD", "admin123")

    eureka_url: str = _env("EUREKA_URL", "http://localhost:8761/eureka/")
    eureka_enabled: bool = _flag("EUREKA_ENABLED")

    kafka_bootstrap_servers: str = _env("KAFKA_BOOTSTRAP_SERVERS", "localhost:9092")
    kafka_enabled: bool = _flag("KAFKA_ENABLED")

    @property
    def database_url(self) -> str:
        # DATABASE_URL permet aux tests d'utiliser SQLite.
        return os.getenv("DATABASE_URL") or (
            f"postgresql+asyncpg://{self.db_user}:{self.db_password}"
            f"@{self.db_host}:{self.db_port}/{self.db_name}"
        )
