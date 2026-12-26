import pytest
from fastapi.testclient import TestClient

from app.main import create_app


@pytest.fixture
def client(monkeypatch):
    monkeypatch.setenv("DATABASE_URL", "sqlite+aiosqlite://")
    monkeypatch.setenv("EUREKA_ENABLED", "false")
    monkeypatch.setenv("KAFKA_ENABLED", "false")
    with TestClient(create_app()) as test_client:
        yield test_client


@pytest.fixture
def patient():
    return {"nom": "Ben Ali", "prenom": "Sami", "email": "sami@example.com", "dateNaissance": "1990-04-02"}
