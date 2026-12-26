# ms-patient-service

Dossiers patients et notifications de rendez-vous. FastAPI, PostgreSQL (`patient_db`), Kafka, Eureka. Port **8083**.

## Lancer en local

Prérequis : Python 3.11+, PostgreSQL avec une base `patient_db` (`CREATE DATABASE patient_db;`).
Eureka et Kafka sont facultatifs : le service démarre sans eux.

```powershell
py -m venv .venv
.\.venv\Scripts\pip install -r requirements-dev.txt
.\.venv\Scripts\python -m app
```

Documentation interactive : http://localhost:8083/docs

## API

| Méthode | Chemin | Codes |
|---|---|---|
| GET | `/patients` | 200 |
| GET | `/patients/{id}` | 200, 404 |
| POST | `/patients` | 201, 409 (email déjà pris), 422 |
| PUT | `/patients/{id}` | 200, 404, 409, 422 |
| GET | `/patients/{id}/notifications` | 200, 404 |

Corps de `POST` / `PUT` :

```json
{ "nom": "Ben Ali", "prenom": "Sami", "email": "sami@example.com", "telephone": "22123456", "dateNaissance": "1990-04-02" }
```

## Événements

Consomme `rendezvous-created` et `rendezvous-cancelled` (groupe `ms-patient-service`), voir [CONTRATS.md](../CONTRATS.md).
La notification est enregistrée puis simulée par un log.

## Tests

```powershell
.\.venv\Scripts\python -m pytest
```

Les tests utilisent SQLite en mémoire, sans Eureka ni Kafka.
