using Clinique.RendezVousService.Configuration;
using Clinique.RendezVousService.Models;
using Clinique.RendezVousService.Repositories;

namespace Clinique.RendezVousService.Services;

/// <summary>Règles métier : réserver, déplacer et annuler un rendez-vous.</summary>
public sealed class RendezVousManager(
    IRendezVousRepository repository,
    IMedecinClient medecinClient,
    IPatientClient patientClient,
    IRendezVousEventPublisher publisher)
{
    private const string CreneauPris = "Ce créneau n'est pas disponible";

    private static DateTime LocalNow() => DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

    public async Task<RendezVous> CreateAsync(CreateRendezVousRequest request, CancellationToken cancellationToken)
    {
        var (patientId, medecinId, creneauId) =
            (request.PatientId!.Value, request.MedecinId!.Value, request.CreneauId!.Value);

        // 1. Le médecin existe et le créneau est libre.
        var creneau = await FindFreeSlotAsync(medecinId, creneauId, cancellationToken);

        // 2. Le patient existe.
        if (!await patientClient.ExistsAsync(patientId, cancellationToken))
        {
            throw new RessourceIntrouvableException($"Patient introuvable : {patientId}");
        }

        // 3. Enregistrement : l'index unique tranche entre deux demandes simultanées.
        var rendezVous = new RendezVous
        {
            PatientId = patientId,
            MedecinId = medecinId,
            CreneauId = creneauId,
            DateDebut = creneau.Debut,
            DateFin = creneau.Fin,
            DateCreation = LocalNow()
        };
        if (!await repository.TryInsertAsync(rendezVous, cancellationToken))
        {
            throw new ConflitException(CreneauPris);
        }

        // 4. Le créneau est marqué occupé chez le médecin ; en cas d'échec on supprime le rendez-vous.
        try
        {
            if (!await medecinClient.SetDisponibiliteAsync(medecinId, creneauId, disponible: false, cancellationToken))
            {
                throw new ConflitException(CreneauPris);
            }
        }
        catch
        {
            await repository.DeleteAsync(rendezVous.Id, CancellationToken.None);
            throw;
        }

        // 5. Notification asynchrone.
        publisher.Publish(Topics.Created, rendezVous);
        Telemetry.Crees.Add(1);
        return rendezVous;
    }

    public Task<RendezVous?> FindByIdAsync(string id, CancellationToken cancellationToken) =>
        repository.FindByIdAsync(id, cancellationToken);

    public Task<List<RendezVous>> FindAsync(
        long? patientId, long? medecinId, DateOnly? date, CancellationToken cancellationToken) =>
        repository.FindAsync(patientId, medecinId, date, cancellationToken);

    public async Task<RendezVous> RescheduleAsync(string id, long creneauId, CancellationToken cancellationToken)
    {
        var previous = await repository.FindByIdAsync(id, cancellationToken)
            ?? throw new RessourceIntrouvableException($"Rendez-vous introuvable : {id}");
        if (previous.Statut != Statuts.Confirme)
        {
            throw new ConflitException("Rendez-vous annulé : il ne peut plus être modifié");
        }
        if (previous.CreneauId == creneauId)
        {
            return previous;
        }

        var medecinId = previous.MedecinId;
        var creneau = await FindFreeSlotAsync(medecinId, creneauId, cancellationToken);
        var moved = await repository.MoveAsync(id, previous.CreneauId, creneau, cancellationToken)
            ?? throw new ConflitException(CreneauPris);

        // Occuper le nouveau créneau puis libérer l'ancien ; en cas d'échec, tout remettre en place.
        var occupied = false;
        try
        {
            occupied = await medecinClient.SetDisponibiliteAsync(
                medecinId, creneauId, disponible: false, cancellationToken);
            if (!occupied)
            {
                throw new ConflitException(CreneauPris);
            }
            await medecinClient.SetDisponibiliteAsync(
                medecinId, previous.CreneauId, disponible: true, cancellationToken);
        }
        catch
        {
            if (occupied)
            {
                await TryReleaseAsync(medecinId, creneauId);
            }
            var original = new Creneau(previous.CreneauId, previous.DateDebut, previous.DateFin, Disponible: false);
            await repository.MoveAsync(id, creneauId, original, CancellationToken.None);
            throw;
        }

        publisher.Publish(Topics.Cancelled, previous);
        publisher.Publish(Topics.Created, moved);
        return moved;
    }

    public async Task CancelAsync(string id, CancellationToken cancellationToken)
    {
        var cancelled = await repository.CancelAsync(id, LocalNow(), cancellationToken);
        if (cancelled is null)
        {
            if (await repository.FindByIdAsync(id, cancellationToken) is null)
            {
                throw new RessourceIntrouvableException($"Rendez-vous introuvable : {id}");
            }
            throw new ConflitException("Rendez-vous déjà annulé");
        }

        // Libérer le créneau chez le médecin ; en cas d'échec, le rendez-vous redevient confirmé.
        try
        {
            await medecinClient.SetDisponibiliteAsync(
                cancelled.MedecinId, cancelled.CreneauId, disponible: true, cancellationToken);
        }
        catch
        {
            await repository.RestoreAsync(id, CancellationToken.None);
            throw;
        }

        publisher.Publish(Topics.Cancelled, cancelled);
        Telemetry.Annules.Add(1);
    }

    private async Task<Creneau> FindFreeSlotAsync(long medecinId, long creneauId, CancellationToken cancellationToken)
    {
        var creneaux = await medecinClient.GetCreneauxAsync(medecinId, cancellationToken)
            ?? throw new RessourceIntrouvableException($"Médecin introuvable : {medecinId}");
        var creneau = creneaux.FirstOrDefault(c => c.Id == creneauId);
        return creneau is { Disponible: true } ? creneau : throw new ConflitException(CreneauPris);
    }

    private async Task TryReleaseAsync(long medecinId, long creneauId)
    {
        try
        {
            await medecinClient.SetDisponibiliteAsync(medecinId, creneauId, disponible: true, CancellationToken.None);
        }
        catch (ServiceIndisponibleException)
        {
            // Rien de plus à faire : l'erreur d'origine est renvoyée à l'appelant.
        }
    }
}
