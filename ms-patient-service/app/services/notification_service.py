import logging

from sqlalchemy.exc import IntegrityError
from sqlalchemy.ext.asyncio import AsyncSession

from app.models import Notification
from app.repositories.notification_repository import NotificationRepository
from app.repositories.patient_repository import PatientRepository
from app.schemas.notification import RendezVousEvent

log = logging.getLogger(__name__)

TOPICS = {
    "rendezvous-created": ("CONFIRMATION", "Votre rendez-vous du {date} est confirmé."),
    "rendezvous-cancelled": ("ANNULATION", "Votre rendez-vous du {date} est annulé."),
}


class NotificationService:
    def __init__(self, session: AsyncSession):
        self.session = session
        self.repository = NotificationRepository(session)
        self.patients = PatientRepository(session)

    async def find_by_patient_id(self, patient_id: int) -> list[Notification]:
        return await self.repository.find_by_patient_id(patient_id)

    async def handle(self, topic: str, event: RendezVousEvent) -> Notification | None:
        """Enregistre et « envoie » la notification. Retourne None si l'événement est ignoré."""
        if await self.repository.exists_by_event_id(event.event_id):
            log.info("Événement %s déjà traité", event.event_id)
            return None

        patient = await self.patients.find_by_id(event.patient_id)
        if patient is None:
            log.error("Événement %s ignoré : patient %s inconnu", event.event_id, event.patient_id)
            return None

        kind, template = TOPICS[topic]
        notification = Notification(
            patient_id=patient.id,
            rendez_vous_id=event.rendez_vous_id,
            type=kind,
            message=template.format(date=event.date.strftime("%d/%m/%Y à %H:%M")),
            event_id=event.event_id,
        )
        self.repository.add(notification)
        try:
            await self.session.commit()
        except IntegrityError:
            await self.session.rollback()
            if await self.repository.exists_by_event_id(event.event_id):
                return None
            raise

        # Notification simulée (figure 4 du cahier des charges) : aucun e-mail réel.
        log.info("E-mail simulé à %s : %s", patient.email, notification.message)
        return notification
