using System;
using Clinique.RendezVousService.Models;

namespace Clinique.RendezVousService.Services;

public sealed record RendezVousEvent(string EventId, string RendezVousId, long PatientId, long MedecinId, DateTime Date, DateTime OccurredAt)
{
    public static RendezVousEvent From(RendezVous rendezVous)
    {
        return new RendezVousEvent(Guid.NewGuid().ToString(), rendezVous.Id, rendezVous.PatientId, rendezVous.MedecinId, rendezVous.DateDebut, DateTime.UtcNow);
    }
}
