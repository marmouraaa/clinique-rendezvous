import asyncio
import logging
from contextlib import asynccontextmanager

from fastapi import FastAPI

from app import config_server, observability
from app.config import Settings
from app.database import Database
from app.eureka import registration
from app.kafka.consumer import RendezVousConsumer
from app.routers import notifications, patients

logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s : %(message)s")
logging.getLogger("kafka").setLevel(logging.WARNING)


def create_app(settings: Settings | None = None) -> FastAPI:
    if settings is None:
        config_server.load(Settings.app_name)
        settings = Settings()

    @asynccontextmanager
    async def lifespan(app: FastAPI):
        database = Database(settings.database_url)
        app.state.database = database
        await database.create_schema()

        consumer = None
        if settings.kafka_enabled:
            consumer = RendezVousConsumer(
                settings.kafka_bootstrap_servers, database, asyncio.get_running_loop()
            )
            consumer.start()
        if settings.eureka_enabled:
            await registration.register(settings)

        yield

        if settings.eureka_enabled:
            await registration.unregister()
        if consumer:
            # Dans un thread : le consommateur a besoin de la boucle pour finir son message.
            await asyncio.to_thread(consumer.stop)
        await database.dispose()

    app = FastAPI(title=settings.app_name, lifespan=lifespan)
    app.include_router(patients.router)
    app.include_router(notifications.router)
    observability.setup(app, settings.app_name)
    return app


app = create_app()
