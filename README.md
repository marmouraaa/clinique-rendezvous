# clinique-rendezvous

Une clinique médicale gère ses rendez-vous, ses médecins et ses patients de manière manuelle, ce qui provoque des doubles réservations et une mauvaise visibilité sur la disponibilité des praticiens. L'application permet aux patients de prendre rendez-vous en ligne, aux médecins de gérer leurs créneaux et au personnel de suivre les dossiers.

## Architecture

```mermaid
flowchart LR
    client([Client]) --> gw[api-gateway :8080]
    gw --> med[ms-medecin-service :8081<br/>Java / Spring Boot]
    gw --> rdv[ms-rendezvous-service :8082<br/>C# / ASP.NET Core]
    gw --> pat[ms-patient-service :8083<br/>Python / FastAPI]
    rdv -- REST : créneaux --> med
    rdv -- REST : patient existe ? --> pat
    rdv -- événements --> kafka[(Kafka)]
    kafka --> pat
    med --- pg1[(PostgreSQL<br/>medecin_db)]
    pat --- pg2[(PostgreSQL<br/>patient_db)]
    rdv --- mongo[(MongoDB<br/>rendezvous_db)]
```

Tous les services s'inscrivent dans **eureka-server** (:8761) et lisent leurs réglages dans **config-server** (:8888).

## Lancer le projet

Prérequis : Docker Desktop.

```powershell
docker compose up --build -d
docker compose ps
powershell -ExecutionPolicy Bypass -File scripts\demo.ps1
```

Arrêt : `docker compose down` (ajouter `-v` pour vider les bases).

| Adresse | Contenu |
|---|---|
| http://localhost:8080 | API, via la passerelle |
| http://localhost:8761 | Services inscrits dans Eureka |
| http://localhost:8888/ms-rendezvous-service/default | Configuration servie |
| http://localhost:8083/docs | Swagger de ms-patient-service |

Bases accessibles depuis le PC : PostgreSQL médecin sur 5433, PostgreSQL patient sur 5434, MongoDB sur 27018.

## API (via la passerelle)

| Méthode | Chemin | Codes |
|---|---|---|
| GET, POST | `/medecins` | 200, 201 |
| GET | `/medecins/{id}` | 200, 404 |
| GET, POST | `/medecins/{id}/creneaux` | 200, 201, 404 |
| PUT | `/medecins/{id}/creneaux/{creneauId}/disponibilite` | 200, 404 |
| GET, POST | `/patients` | 200, 201, 409, 422 |
| GET, PUT | `/patients/{id}` | 200, 404, 409, 422 |
| GET | `/patients/{id}/notifications` | 200, 404 |
| POST | `/rendezvous` | 201, 400, 404, 409 (créneau pris), 503 |
| GET | `/rendezvous?patientId=&medecinId=&date=` | 200, 400 |
| GET, PUT, DELETE | `/rendezvous/{id}` | 200, 204, 400, 404, 409, 503 |

Les échanges entre services sont décrits dans [CONTRATS.md](CONTRATS.md).

## Tests

```powershell
dotnet test ms-rendezvous-service\Tests\ms-rendezvous-service.Tests.csproj   # .NET 10
cd ms-medecin-service; .\mvnw.cmd test                                       # JDK 21
cd ms-patient-service; python -m pytest                                      # voir son README
```