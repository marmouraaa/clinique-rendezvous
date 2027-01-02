using System.Threading;
using System.Threading.Tasks;

namespace Clinique.RendezVousService.Services;

public interface IPatientClient
{
    Task<bool> ExistsAsync(long patientId, CancellationToken cancellationToken);
}
