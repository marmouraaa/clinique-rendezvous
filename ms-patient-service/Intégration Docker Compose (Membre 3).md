## Intégration Docker Compose (Membre 3)

Variables d'environnement attendues par le service :

| Variable | Défaut | Description |
|---|---|---|
| `DB_HOST` | `localhost` | Hôte PostgreSQL (`patient-db` en Docker) |
| `DB_PORT` | `5432` | Port PostgreSQL |
| `DB_NAME` | `patient_db` | Nom de la base |
| `DB_USER` | `postgres` | Utilisateur |
| `DB_PASSWORD` | `admin123` | Mot de passe |
| `EUREKA_URL` | `http://localhost:8761/eureka/` | URL Eureka (`http://eureka-server:8761/eureka/` en Docker) |
| `KAFKA_BOOTSTRAP_SERVERS` | `localhost:9092` | Broker Kafka (`kafka:9092` en Docker) |

`SERVER_PORT` (défaut `8083`) fixe à la fois le port d'écoute et le port déclaré à Eureka.

Service à ajouter dans `docker-compose.yml` :

```yaml
patient-db:
  image: postgres:18
  environment:
    POSTGRES_DB: patient_db
    POSTGRES_USER: postgres
    POSTGRES_PASSWORD: admin123
  ports:
    - "5434:5432"
  volumes:
    - patient_db_data:/var/lib/postgresql

ms-patient-service:
  build: ./ms-patient-service
  environment:
    DB_HOST: patient-db
    DB_PORT: 5432
    DB_NAME: patient_db
    DB_USER: postgres
    DB_PASSWORD: admin123
    EUREKA_URL: http://eureka-server:8761/eureka/
    KAFKA_BOOTSTRAP_SERVERS: kafka:9092
  ports:
    - "8083:8083"
  depends_on:
    - patient-db
    - eureka-server
    - kafka
```

> Avec l'image `postgres:18`, le volume se monte sur `/var/lib/postgresql` (et non `.../data`).
> Le bloc de `ms-medecin-service` utilise encore l'ancien chemin : à corriger lors de l'intégration.
