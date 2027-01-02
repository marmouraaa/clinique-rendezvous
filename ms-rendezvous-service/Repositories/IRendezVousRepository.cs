using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Clinique.RendezVousService.Models;

namespace Clinique.RendezVousService.Repositories;

public interface IRendezVousRepository
{
    Task EnsureIndexesAsync(CancellationToken cancellationToken = default);

    Task<bool> TryInsertAsync(RendezVous rendezVous, CancellationToken cancellationToken);

    Task<RendezVous?> FindByIdAsync(string id, CancellationToken cancellationToken);

    Task<List<RendezVous>> FindAsync(long? patientId, long? medecinId, DateOnly? date, CancellationToken cancellationToken);

    Task<RendezVous?> MoveAsync(string id, long fromCreneauId, Creneau to, CancellationToken cancellationToken);

    Task<RendezVous?> CancelAsync(string id, DateTime dateAnnulation, CancellationToken cancellationToken);

    Task DeleteAsync(string id, CancellationToken cancellationToken);

    Task RestoreAsync(string id, CancellationToken cancellationToken);
}
