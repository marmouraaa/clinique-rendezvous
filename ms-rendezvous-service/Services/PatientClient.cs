using System.Net;

namespace Clinique.RendezVousService.Services;

/// <summary>Vérifie l'existence d'un patient auprès de ms-patient-service.</summary>
public sealed class PatientClient(HttpClient httpClient, ILogger<PatientClient> logger) : IPatientClient
{
    public async Task<bool> ExistsAsync(long patientId, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync($"patients/{patientId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }
            response.EnsureSuccessStatusCode();
            return true;
        }
        // TaskCanceledException sans annulation du client = délai HTTP dépassé.
        catch (Exception ex) when (ex is HttpRequestException
                                   || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("ms-patient-service indisponible ({Cause})", ex.Message);
            throw new ServiceIndisponibleException("Service patient indisponible, réessayez plus tard", ex);
        }
    }
}
