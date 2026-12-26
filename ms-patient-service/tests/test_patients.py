def test_demarrage(client):
    response = client.get("/patients")
    assert response.status_code == 200
    assert response.json() == []


def test_creation_puis_lecture(client, patient):
    created = client.post("/patients", json=patient)
    assert created.status_code == 201
    body = created.json()
    assert body["dateNaissance"] == "1990-04-02"
    assert body["telephone"] is None
    assert client.get(f"/patients/{body['id']}").json() == body
    assert client.get("/patients").json() == [body]


def test_patient_inconnu(client, patient):
    assert client.get("/patients/999").status_code == 404
    assert client.put("/patients/999", json=patient).status_code == 404
    assert client.get("/patients/999/notifications").status_code == 404


def test_mise_a_jour(client, patient):
    patient_id = client.post("/patients", json=patient).json()["id"]
    response = client.put(f"/patients/{patient_id}", json={**patient, "telephone": "22123456"})
    assert response.status_code == 200
    assert client.get(f"/patients/{patient_id}").json()["telephone"] == "22123456"


def test_validation(client, patient):
    assert client.post("/patients", json={**patient, "email": "pas-un-email"}).status_code == 422
    assert client.post("/patients", json={**patient, "nom": "   "}).status_code == 422
    assert client.post("/patients", json={}).status_code == 422


def test_email_unique(client, patient):
    client.post("/patients", json=patient)
    assert client.post("/patients", json=patient).status_code == 409

    other = client.post("/patients", json={**patient, "email": "autre@example.com"}).json()
    assert client.put(f"/patients/{other['id']}", json=patient).status_code == 409
