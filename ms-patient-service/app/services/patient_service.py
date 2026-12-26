from sqlalchemy.exc import IntegrityError
from sqlalchemy.ext.asyncio import AsyncSession

from app.models import Patient
from app.repositories.patient_repository import PatientRepository
from app.schemas.patient import PatientWrite


class PatientIntrouvable(Exception):
    pass


class EmailDejaUtilise(Exception):
    pass


class PatientService:
    def __init__(self, session: AsyncSession):
        self.session = session
        self.repository = PatientRepository(session)

    async def find_all(self) -> list[Patient]:
        return await self.repository.find_all()

    async def find_by_id(self, patient_id: int) -> Patient:
        patient = await self.repository.find_by_id(patient_id)
        if patient is None:
            raise PatientIntrouvable(f"Patient introuvable : {patient_id}")
        return patient

    async def create(self, data: PatientWrite) -> Patient:
        patient = Patient(**data.model_dump())
        self.repository.add(patient)
        await self._commit()
        return patient

    async def update(self, patient_id: int, data: PatientWrite) -> Patient:
        patient = await self.find_by_id(patient_id)
        for name, value in data.model_dump().items():
            setattr(patient, name, value)
        await self._commit()
        return patient

    async def _commit(self) -> None:
        try:
            await self.session.commit()
        except IntegrityError as error:
            # La seule contrainte que des données validées peuvent violer est l'unicité de l'email.
            await self.session.rollback()
            raise EmailDejaUtilise("Email déjà utilisé") from error
