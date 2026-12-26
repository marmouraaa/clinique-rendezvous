from datetime import datetime

from sqlalchemy import DateTime, ForeignKey, String, Text
from sqlalchemy.orm import Mapped, mapped_column

from app.database import Base


class Notification(Base):
    __tablename__ = "notifications"

    id: Mapped[int] = mapped_column(primary_key=True, autoincrement=True)
    patient_id: Mapped[int] = mapped_column(ForeignKey("patients.id"), index=True)
    # Référence opaque vers ms-rendezvous-service (pas de clé étrangère entre services).
    rendez_vous_id: Mapped[str] = mapped_column(String(50))
    type: Mapped[str] = mapped_column(String(30))  # CONFIRMATION | ANNULATION
    message: Mapped[str] = mapped_column(Text)
    date_creation: Mapped[datetime] = mapped_column(DateTime, default=datetime.now)
    # Unicité : un événement Kafka relu ne crée pas de doublon.
    event_id: Mapped[str] = mapped_column(String(50), unique=True)
