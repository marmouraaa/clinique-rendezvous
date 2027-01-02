# Contrats entre services

Dates en ISO 8601 **sans fuseau** (`2027-02-01T09:00:00`, heure locale), sauf `occurredAt` qui est en UTC. JSON en camelCase.

## Appels REST de ms-rendezvous-service

| Appel | Réponses prises en compte |
|---|---|
| `GET ms-medecin-service/medecins/{id}/creneaux` | 200 : `[{ "id", "debut", "fin", "disponible" }]` ; 404 : médecin inconnu |
| `PUT ms-medecin-service/medecins/{id}/creneaux/{creneauId}/disponibilite` avec `{ "disponible": false }` | 2xx ; 404 : créneau inconnu chez ce médecin |
| `GET ms-patient-service/patients/{id}` | 200 ; 404 : patient inconnu |

Délai maximal de 2 s par appel. Toute autre réponse, ou l'absence de réponse, donne un `503` au client.

## Événements Kafka

| Topic | Publié quand | Notification créée |
|---|---|---|
| `rendezvous-created` | création, ou nouveau créneau après un déplacement | `CONFIRMATION` |
| `rendezvous-cancelled` | annulation, ou ancien créneau après un déplacement | `ANNULATION` |

Producteur : `ms-rendezvous-service`. Consommateur : `ms-patient-service` (groupe `ms-patient-service`).
Clé du message : `patientId`. En-tête facultatif : `traceparent`.

```json
{
  "eventId": "0b0e6c1e-5f0e-4c43-9d5a-0d8f6f0f7a11",
  "rendezVousId": "68f1a2b3c4d5e6f708192a3b",
  "patientId": 12,
  "medecinId": 3,
  "date": "2027-02-01T09:00:00",
  "occurredAt": "2027-01-01T15:11:10Z"
}
```

`eventId` est unique : le consommateur ignore un événement déjà traité.
