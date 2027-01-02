using System;

namespace Clinique.RendezVousService.Models;

public sealed record Creneau(long Id, DateTime Debut, DateTime Fin, bool Disponible);
