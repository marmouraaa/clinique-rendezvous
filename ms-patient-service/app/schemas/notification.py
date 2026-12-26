from datetime import datetime

from app.schemas import CamelModel


class NotificationRead(CamelModel):
    id: int
    patient_id: int
    rendez_vous_id: str
    type: str
    message: str
    date_creation: datetime


class RendezVousEvent(CamelModel):
    """Événement Kafka, voir CONTRATS.md."""

    event_id: str
    rendez_vous_id: str
    patient_id: int
    medecin_id: int
    date: datetime
    occurred_at: datetime | None = None
