## Intégration Docker Compose (Membre 3)

Variables d'environnement attendues par le service :

| Variable | Défaut | Description |
|---|---|---|
| `DB_HOST` | `localhost` | Hôte PostgreSQL (`medecin-db` en Docker) |
| `DB_PORT` | `5432` | Port PostgreSQL |
| `DB_NAME` | `medecin_db` | Nom de la base |
| `DB_USER` | `postgres` | Utilisateur |
| `DB_PASSWORD` | `admin123` | Mot de passe |
| `EUREKA_URL` | `http://localhost:8761/eureka/` | URL Eureka (`http://eureka-server:8761/eureka/` en Docker) |

Service à ajouter dans `docker-compose.yml` :

```yaml
medecin-db:
  image: postgres:18
  environment:
    POSTGRES_DB: medecin_db
    POSTGRES_USER: postgres
    POSTGRES_PASSWORD: admin123
  ports:
    - "5433:5432"
  volumes:
    - medecin_db_data:/var/lib/postgresql/data

ms-medecin-service:
  build: ./ms-medecin-service
  environment:
    DB_HOST: medecin-db
    DB_PORT: 5432
    DB_NAME: medecin_db
    DB_USER: postgres
    DB_PASSWORD: admin123
    EUREKA_URL: http://eureka-server:8761/eureka/
  ports:
    - "8081:8081"
  depends_on:
    - medecin-db
    - eureka-server