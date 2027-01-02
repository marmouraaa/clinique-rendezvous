using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Clinique.RendezVousService.Models;

namespace Clinique.RendezVousService.Services;

public interface IMedecinClient
{
    Task<IReadOnlyList<Creneau>?> GetCreneauxAsync(long medecinId, CancellationToken cancellationToken);

    Task<bool> SetDisponibiliteAsync(long medecinId, long creneauId, bool disponible, CancellationToken cancellationToken);
}
