"""Consommateur des événements de rendez-vous.

kafka-python est synchrone : il tourne dans un thread dédié et confie le traitement
à la boucle asyncio de l'application.
"""
import asyncio
import logging
import threading

from kafka import KafkaConsumer
from opentelemetry import propagate, trace
from pydantic import ValidationError

from app.database import Database
from app.schemas.notification import RendezVousEvent
from app.services.notification_service import TOPICS, NotificationService

log = logging.getLogger(__name__)
tracer = trace.get_tracer(__name__)

RETRY_DELAY_SECONDS = 5


async def process_message(database: Database, topic: str, payload: bytes, headers=()) -> None:
    try:
        event = RendezVousEvent.model_validate_json(payload)
    except ValidationError as error:
        # Message illisible : le relire ne le corrigerait pas.
        log.error("Message ignoré sur %s : %s", topic, error)
        return
    # Reprend la trace ouverte par le producteur (en-tête traceparent).
    context = propagate.extract({key: value.decode() for key, value in headers or ()})
    with tracer.start_as_current_span(f"{topic} process", context=context, kind=trace.SpanKind.CONSUMER):
        async with database.session_factory() as session:
            await NotificationService(session).handle(topic, event)


class RendezVousConsumer:
    def __init__(self, bootstrap_servers: str, database: Database, loop: asyncio.AbstractEventLoop):
        self.bootstrap_servers = bootstrap_servers
        self.database = database
        self.loop = loop
        self.stopped = threading.Event()
        self.thread = threading.Thread(target=self._run, name="kafka-consumer", daemon=True)

    def start(self) -> None:
        self.thread.start()

    def stop(self) -> None:
        self.stopped.set()
        self.thread.join(timeout=15)

    def _run(self) -> None:
        while not self.stopped.is_set():
            try:
                self._consume()
            except Exception:
                log.exception("Kafka indisponible, nouvel essai dans %s s", RETRY_DELAY_SECONDS)
                self.stopped.wait(RETRY_DELAY_SECONDS)

    def _consume(self) -> None:
        consumer = KafkaConsumer(
            *TOPICS,
            bootstrap_servers=self.bootstrap_servers,
            group_id="ms-patient-service",
            enable_auto_commit=False,
            auto_offset_reset="earliest",
        )
        try:
            while not self.stopped.is_set():
                # Un message à la fois : commit() ne valide ainsi que le message traité.
                for partition, messages in consumer.poll(timeout_ms=1000, max_records=1).items():
                    for message in messages:
                        self._handle(consumer, partition, message)
        finally:
            consumer.close()

    def _handle(self, consumer, partition, message) -> None:
        try:
            asyncio.run_coroutine_threadsafe(
                process_message(self.database, message.topic, message.value, message.headers), self.loop
            ).result(timeout=30)
            consumer.commit()
        except Exception:
            # Figure 4 du cahier : journaliser l'erreur et relire le message.
            log.exception("Échec du traitement, le message %s sera relu", message.offset)
            consumer.seek(partition, message.offset)
            self.stopped.wait(RETRY_DELAY_SECONDS)
