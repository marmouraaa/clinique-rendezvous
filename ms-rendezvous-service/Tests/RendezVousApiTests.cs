using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Clinique.RendezVousService.Tests;

public sealed class RendezVousApiTests(MongoFixture mongo) : IClassFixture<MongoFixture>, IDisposable
{
    private readonly TestApplication _application = new TestApplication(mongo.Server);

    private HttpClient Client => field ?? (field = _application.CreateClient());

    public void Dispose()
    {
        _application.Dispose();
    }

    private Task<HttpResponseMessage> Book(long creneauId = 1L)
    {
        return Client.PostAsJsonAsync("/rendezvous", new
        {
            patientId = 12,
            medecinId = 3,
            creneauId = creneauId
        });
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Demarrage()
    {
        HttpResponseMessage response = await Client.GetAsync("/rendezvous?patientId=1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await Body(response)).GetArrayLength());
    }

    [Fact]
    public async Task Creation_puis_lectures_sans_decalage_horaire()
    {
        HttpResponseMessage response = await Book(1L);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        JsonElement created = await Body(response);
        string id = created.GetProperty("id").GetString();
        Assert.Matches("^\\d{4}-\\d\\d-\\d\\dT\\d\\d:\\d\\d:\\d\\d(\\.\\d+)?$", created.GetProperty("dateCreation").GetString());
        JsonElement stored = await Body(await Client.GetAsync("/rendezvous/" + id));
        Assert.Equal("2026-01-15T09:00:00", stored.GetProperty("dateDebut").GetString());
        Assert.Equal("CONFIRME", stored.GetProperty("statut").GetString());
        Assert.Equal(("rendezvous-created", id), Assert.Single(_application.Publisher.Events));
        Assert.Equal(1, (await Body(await Client.GetAsync("/rendezvous?medecinId=3&date=2026-01-15"))).GetArrayLength());
        Assert.Equal(0, (await Body(await Client.GetAsync("/rendezvous?medecinId=3&date=2026-01-16"))).GetArrayLength());
    }

    [Fact]
    public async Task Double_reservation_refusee_puis_creneau_libere_par_annulation()
    {
        string id = (await Body(await Book(1L))).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Conflict, (await Book(1L)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Client.DeleteAsync("/rendezvous/" + id)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Client.DeleteAsync("/rendezvous/" + id)).StatusCode);
        Assert.Equal("ANNULE", (await Body(await Client.GetAsync("/rendezvous/" + id))).GetProperty("statut").GetString());
        Assert.Equal(HttpStatusCode.Created, (await Book(1L)).StatusCode);
        Assert.Equal(new[] { "rendezvous-created", "rendezvous-cancelled", "rendezvous-created" }, _application.Publisher.Events.Select(e => e.Topic));
    }

    [Fact]
    public async Task Reservations_simultanees_un_seul_succes()
    {
        HttpResponseMessage[] responses = await Task.WhenAll(from _ in Enumerable.Range(0, 8)
            select Book(1L));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(99)]
    public async Task Creneau_non_disponible(long creneauId)
    {
        Assert.Equal(HttpStatusCode.Conflict, (await Book(creneauId)).StatusCode);
    }

    [Fact]
    public async Task Medecin_inconnu()
    {
        _application.Medecins.Respond = (CancellationToken _) => StubHandler.Status(HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, (await Book(1L)).StatusCode);
    }

    [Fact]
    public async Task Patient_inconnu()
    {
        _application.Patients.Respond = (CancellationToken _) => StubHandler.Status(HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, (await Book(1L)).StatusCode);
        Assert.Empty(_application.Publisher.Events);
    }

    [Fact]
    public async Task Service_patient_en_panne()
    {
        _application.Patients.Respond = (CancellationToken _) =>
        {
            throw new HttpRequestException("connexion refusée");
        };
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Book(1L)).StatusCode);
    }

    [Fact]
    public async Task Medecin_trop_lent_repli_503_en_moins_de_3_secondes()
    {
        _application.Medecins.Respond = async (CancellationToken cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30L), cancellationToken);
            return await StubHandler.Json("[]");
        };
        _ = Client;
        Stopwatch stopwatch = Stopwatch.StartNew();
        HttpResponseMessage response = await Book(1L);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Médecin indisponible, réessayez plus tard", (await Body(response)).GetProperty("message").GetString());
        Assert.InRange(stopwatch.Elapsed, TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(3L));
    }

    [Fact]
    public async Task Circuit_ouvert_apres_10_echecs()
    {
        _application.Medecins.Respond = (CancellationToken _) => StubHandler.Status(HttpStatusCode.InternalServerError);
        for (int i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Book(1L)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Book(1L)).StatusCode);
        Assert.Equal(10, _application.Medecins.Calls);
    }

    [Fact]
    public async Task Medecin_inconnu_n_ouvre_pas_le_circuit()
    {
        _application.Medecins.Respond = (CancellationToken _) => StubHandler.Status(HttpStatusCode.NotFound);
        for (int i = 0; i < 15; i++)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await Book(1L)).StatusCode);
        }
        Assert.Equal(15, _application.Medecins.Calls);
    }

    [Fact]
    public async Task Requetes_invalides()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.PostAsJsonAsync("/rendezvous", new
        {
            patientId = 12
        })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.GetAsync("/rendezvous")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/rendezvous/inconnu")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.DeleteAsync("/rendezvous/68f1a2b3c4d5e6f708192a3b")).StatusCode);
    }

    [Fact]
    public async Task Creneau_occupe_puis_libere_chez_le_medecin()
    {
        string id = (await Body(await Book(1L))).GetProperty("id").GetString();
        await Client.DeleteAsync("/rendezvous/" + id);
        Assert.Equal(new List<string> { "/medecins/3/creneaux/1/disponibilite {\"disponible\":false}", "/medecins/3/creneaux/1/disponibilite {\"disponible\":true}" }, _application.Medecins.Writes);
    }

    [Fact]
    public async Task Echec_du_marquage_la_reservation_est_abandonnee()
    {
        _application.Medecins.FailWrites = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Book(1L)).StatusCode);
        Assert.Equal(0, (await Body(await Client.GetAsync("/rendezvous?patientId=12"))).GetArrayLength());
        Assert.Empty(_application.Publisher.Events);
    }

    private Task<HttpResponseMessage> Move(string id, long creneauId)
    {
        return Client.PutAsJsonAsync("/rendezvous/" + id, new { creneauId });
    }

    [Fact]
    public async Task Modification_deplace_le_rendez_vous_et_libere_l_ancien_creneau()
    {
        string id = (await Body(await Book(1L))).GetProperty("id").GetString();
        _application.Medecins.Writes.Clear();
        HttpResponseMessage response = await Move(id, 3L);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("2026-01-15T11:00:00", (await Body(response)).GetProperty("dateDebut").GetString());
        Assert.Equal(new List<string> { "/medecins/3/creneaux/3/disponibilite {\"disponible\":false}", "/medecins/3/creneaux/1/disponibilite {\"disponible\":true}" }, _application.Medecins.Writes);
        Assert.Equal(new[] { "rendezvous-created", "rendezvous-cancelled", "rendezvous-created" }, _application.Publisher.Events.Select(e => e.Topic));
        Assert.Equal(HttpStatusCode.Created, (await Book(1L)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Book(3L)).StatusCode);
    }

    [Fact]
    public async Task Modification_refusee()
    {
        string first = (await Body(await Book(1L))).GetProperty("id").GetString();
        string second = (await Body(await Book(3L))).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Conflict, (await Move(first, 2L)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Move(first, 3L)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Move("68f1a2b3c4d5e6f708192a3b", 3L)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client.PutAsJsonAsync("/rendezvous/" + first, new { })).StatusCode);
        await Client.DeleteAsync("/rendezvous/" + second);
        Assert.Equal(HttpStatusCode.Conflict, (await Move(second, 1L)).StatusCode);
    }

    [Theory]
    [InlineData("/creneaux/3/")]
    [InlineData("/creneaux/1/")]
    public async Task Echec_de_la_modification_rien_ne_change(string failingSlot)
    {
        string id = (await Body(await Book(1L))).GetProperty("id").GetString();
        _application.Medecins.FailWritesOn = failingSlot;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Move(id, 3L)).StatusCode);
        JsonElement stored = await Body(await Client.GetAsync("/rendezvous/" + id));
        Assert.Equal(1L, stored.GetProperty("creneauId").GetInt64());
        Assert.Equal("2026-01-15T09:00:00", stored.GetProperty("dateDebut").GetString());
        Assert.Single(_application.Publisher.Events);
    }

    [Fact]
    public async Task Echec_de_la_liberation_le_rendez_vous_reste_confirme()
    {
        string id = (await Body(await Book(1L))).GetProperty("id").GetString();
        _application.Medecins.FailWrites = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Client.DeleteAsync("/rendezvous/" + id)).StatusCode);
        Assert.Equal("CONFIRME", (await Body(await Client.GetAsync("/rendezvous/" + id))).GetProperty("statut").GetString());
        Assert.Equal("rendezvous-created", Assert.Single(_application.Publisher.Events).Topic);
    }
}
