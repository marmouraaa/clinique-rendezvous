from sqlalchemy import select
from sqlalchemy.ext.asyncio import AsyncSession

from app.models import Patient


class PatientRepository:
    def __init__(self, session: AsyncSession):
        self.session = session

    async def find_all(self) -> list[Patient]:
        result = await self.session.scalars(select(Patient).order_by(Patient.id))
        return list(result)

    async def find_by_id(self, patient_id: int) -> Patient | None:
        return await self.session.get(Patient, patient_id)

    def add(self, patient: Patient) -> None:
        self.session.add(patient)
