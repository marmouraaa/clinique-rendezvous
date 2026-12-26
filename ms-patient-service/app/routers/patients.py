from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy.ext.asyncio import AsyncSession

from app.routers import get_session
from app.schemas.patient import PatientRead, PatientWrite
from app.services.patient_service import EmailDejaUtilise, PatientIntrouvable, PatientService

router = APIRouter(prefix="/patients", tags=["patients"])


def get_service(session: AsyncSession = Depends(get_session)) -> PatientService:
    return PatientService(session)


@router.get("", response_model=list[PatientRead])
async def get_all(service: PatientService = Depends(get_service)):
    return await service.find_all()


@router.get("/{patient_id}", response_model=PatientRead)
async def get_by_id(patient_id: int, service: PatientService = Depends(get_service)):
    try:
        return await service.find_by_id(patient_id)
    except PatientIntrouvable as error:
        raise HTTPException(status.HTTP_404_NOT_FOUND, str(error))


@router.post("", response_model=PatientRead, status_code=status.HTTP_201_CREATED)
async def create(data: PatientWrite, service: PatientService = Depends(get_service)):
    try:
        return await service.create(data)
    except EmailDejaUtilise as error:
        raise HTTPException(status.HTTP_409_CONFLICT, str(error))


@router.put("/{patient_id}", response_model=PatientRead)
async def update(patient_id: int, data: PatientWrite, service: PatientService = Depends(get_service)):
    try:
        return await service.update(patient_id, data)
    except PatientIntrouvable as error:
        raise HTTPException(status.HTTP_404_NOT_FOUND, str(error))
    except EmailDejaUtilise as error:
        raise HTTPException(status.HTTP_409_CONFLICT, str(error))
