from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy.ext.asyncio import AsyncSession

from app.routers import get_session
from app.schemas.notification import NotificationRead
from app.services.notification_service import NotificationService
from app.services.patient_service import PatientIntrouvable, PatientService

router = APIRouter(prefix="/patients", tags=["notifications"])


@router.get("/{patient_id}/notifications", response_model=list[NotificationRead])
async def get_by_patient(patient_id: int, session: AsyncSession = Depends(get_session)):
    try:
        await PatientService(session).find_by_id(patient_id)
    except PatientIntrouvable as error:
        raise HTTPException(status.HTTP_404_NOT_FOUND, str(error))
    return await NotificationService(session).find_by_patient_id(patient_id)
