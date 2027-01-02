using System;
using System.Net;
using System.Threading;
using Clinique.RendezVousService.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Clinique.RendezVousService.Tests;

public sealed class TestApplication(Uri mongo) : WebApplicationFactory<Program>
{
    public const string Creneaux = "[\n  {\"id\":1,\"debut\":\"2026-01-15T09:00:00\",\"fin\":\"2026-01-15T09:30:00\",\"disponible\":true},\n  {\"id\":2,\"debut\":\"2026-01-15T10:00:00\",\"fin\":\"2026-01-15T10:30:00\",\"disponible\":false},\n  {\"id\":3,\"debut\":\"2026-01-15T11:00:00\",\"fin\":\"2026-01-15T11:30:00\",\"disponible\":true}\n]";

    public StubHandler Medecins { get; } = new StubHandler((CancellationToken _) => StubHandler.Json("[\n  {\"id\":1,\"debut\":\"2026-01-15T09:00:00\",\"fin\":\"2026-01-15T09:30:00\",\"disponible\":true},\n  {\"id\":2,\"debut\":\"2026-01-15T10:00:00\",\"fin\":\"2026-01-15T10:30:00\",\"disponible\":false},\n  {\"id\":3,\"debut\":\"2026-01-15T11:00:00\",\"fin\":\"2026-01-15T11:30:00\",\"disponible\":true}\n]"));

    public StubHandler Patients { get; } = new StubHandler((CancellationToken _) => StubHandler.Status(HttpStatusCode.OK));

    public FakePublisher Publisher { get; } = new FakePublisher();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("MONGO_HOST", mongo.Host);
        builder.UseSetting("MONGO_PORT", mongo.Port.ToString());
        builder.UseSetting("MONGO_DB", $"test_{Guid.NewGuid():N}");
        builder.UseSetting("EUREKA_ENABLED", "false");
        builder.ConfigureTestServices((IServiceCollection services) =>
        {
            services.AddHttpClient<IMedecinClient, MedecinClient>().ConfigurePrimaryHttpMessageHandler(() => Medecins);
            services.AddHttpClient<IPatientClient, PatientClient>().ConfigurePrimaryHttpMessageHandler(() => Patients);
            services.AddSingleton((IRendezVousEventPublisher)Publisher);
        });
    }
}
