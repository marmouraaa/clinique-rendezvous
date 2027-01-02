using System.Net;
using System.Text.Json;
using Clinique.RendezVousService.Models;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Clinique.RendezVousService.Services;

/// <summary>Appels REST synchrones vers ms-medecin-service, avec repli si le service est en panne.</summary>
public sealed class MedecinClient(HttpClient httpClient, ILogger<MedecinClient> logger) : IMedecinClient
{
    private const string MessageRepli = "Médecin indisponible, réessayez plus tard";

    /// <summary>Retourne null si le médecin n'existe pas.</summary>
    public Task<IReadOnlyList<Creneau>?> GetCreneauxAsync(long medecinId, CancellationToken cancellationToken) =>
        WithFallback<IReadOnlyList<Creneau>?>(async () =>
        {
            using var response = await httpClient.GetAsync($"medecins/{medecinId}/creneaux", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<Creneau>>(cancellationToken) ?? [];
        });

    /// <summary>Retourne false si le créneau n'existe pas.</summary>
    public Task<bool> SetDisponibiliteAsync(
        long medecinId, long creneauId, bool disponible, CancellationToken cancellationToken) =>
        WithFallback(async () =>
        {
            using var response = await httpClient.PutAsJsonAsync(
                $"medecins/{medecinId}/creneaux/{creneauId}/disponibilite", new { disponible }, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }
            response.EnsureSuccessStatusCode();
            return true;
        });

    private async Task<T> WithFallback<T>(Func<Task<T>> call)
    {
        try
        {
            return await call();
        }
        // Erreur réseau ou 5xx, délai dépassé, disjoncteur ouvert, réponse illisible.
        catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException
                                       or BrokenCircuitException or JsonException)
        {
            logger.LogWarning("Repli : ms-medecin-service indisponible ({Cause})", ex.Message);
            throw new ServiceIndisponibleException(MessageRepli, ex);
        }
    }
}
