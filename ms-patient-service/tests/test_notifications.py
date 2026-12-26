import json

from app.kafka.consumer import process_message


def event(patient_id: int, event_id: str = "evt-1") -> bytes:
    return json.dumps({
        "eventId": event_id,
        "rendezVousId": "68f1a2b3c4d5e6f708192a3b",
        "patientId": patient_id,
        "medecinId": 3,
        "date": "2026-01-15T09:00:00",
        "occurredAt": "2026-01-10T14:22:31Z",
    }).encode()


def consume(client, topic: str, payload: bytes):
    # Exécuté sur la boucle de l'application, comme le fait le consommateur réel.
    client.portal.call(process_message, client.app.state.database, topic, payload)


def test_notification_une_seule_fois_par_evenement(client, patient):
    patient_id = client.post("/patients", json=patient).json()["id"]

    consume(client, "rendezvous-created", event(patient_id))
    consume(client, "rendezvous-created", event(patient_id))
    consume(client, "rendezvous-cancelled", event(patient_id, "evt-2"))

    notifications = client.get(f"/patients/{patient_id}/notifications").json()
    assert [n["type"] for n in notifications] == ["CONFIRMATION", "ANNULATION"]
    assert notifications[0]["message"] == "Votre rendez-vous du 15/01/2026 à 09:00 est confirmé."


def test_messages_ignores_sans_erreur(client):
    consume(client, "rendezvous-created", b"pas du json")
    consume(client, "rendezvous-created", event(patient_id=999))
