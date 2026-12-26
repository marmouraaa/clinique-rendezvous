from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession

from app.models import Notification


class NotificationRepository:
    def __init__(self, session: AsyncSession):
        self.session = session

    async def find_by_patient_id(self, patient_id: int) -> list[Notification]:
        query = select(Notification).where(Notification.patient_id == patient_id).order_by(Notification.id)
        return list(await self.session.scalars(query))

    async def exists_by_event_id(self, event_id: str) -> bool:
        query = select(Notification.id).where(Notification.event_id == event_id)
        return await self.session.scalar(query) is not None

    def add(self, notification: Notification) -> None:
        self.session.add(notification)
