from datetime import date
from typing import Annotated

from pydantic import EmailStr, Field, StringConstraints

from app.schemas import CamelModel

Nom = Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=100)]


class PatientWrite(CamelModel):
    """Corps de POST et de PUT."""

    nom: Nom
    prenom: Nom
    email: Annotated[EmailStr, Field(max_length=150)]
    telephone: Annotated[str, Field(max_length=20)] | None = None
    date_naissance: date | None = None


class PatientRead(CamelModel):
    id: int
    nom: str
    prenom: str
    email: str
    telephone: str | None
    date_naissance: date | None
