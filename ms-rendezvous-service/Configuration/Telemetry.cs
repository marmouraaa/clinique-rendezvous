using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Clinique.RendezVousService.Configuration;

public static class Telemetry
{
    private static readonly Meter Meter = new Meter("ms-rendezvous-service");

    public static readonly ActivitySource Source = new ActivitySource("ms-rendezvous-service");

    public static readonly Counter<long> Crees = Meter.CreateCounter<long>("rendezvous.crees");

    public static readonly Counter<long> Annules = Meter.CreateCounter<long>("rendezvous.annules");
}
