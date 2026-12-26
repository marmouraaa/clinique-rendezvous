"""Moteur et sessions SQLAlchemy asynchrones."""
import asyncio
import logging

from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker, create_async_engine
from sqlalchemy.orm import DeclarativeBase
from sqlalchemy.pool import StaticPool

log = logging.getLogger(__name__)


class Base(DeclarativeBase):
    pass


class Database:
    def __init__(self, url: str):
        options = {}
        if url.endswith("sqlite+aiosqlite://"):
            # Base en mémoire : une seule connexion, sinon chaque session voit une base vide.
            options = {"poolclass": StaticPool}
        self.engine = create_async_engine(url, **options)
        self.session_factory = async_sessionmaker(self.engine, class_=AsyncSession, expire_on_commit=False)

    async def create_schema(self, attempts: int = 10, delay: float = 3.0) -> None:
        """Équivalent de ddl-auto=update pour la création des tables.

        Réessaie tant que PostgreSQL n'est pas prêt (démarrage Docker Compose).
        """
        for attempt in range(1, attempts + 1):
            try:
                async with self.engine.begin() as connection:
                    await connection.run_sync(Base.metadata.create_all)
                return
            except OSError as error:
                if attempt == attempts:
                    raise
                log.warning("Base indisponible (%s), nouvel essai %d/%d", error, attempt, attempts)
                await asyncio.sleep(delay)

    async def dispose(self) -> None:
        await self.engine.dispose()
