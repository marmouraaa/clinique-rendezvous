using Clinique.RendezVousService.Configuration;
using Clinique.RendezVousService.Repositories;
using Clinique.RendezVousService.Services;
using Microsoft.Extensions.Http.Resilience;
using MongoDB.Driver;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Polly;
using Steeltoe.Discovery.Eureka;
using Steeltoe.Discovery.HttpClients;

var builder = WebApplication.CreateBuilder(args);

// --- Configuration : appsettings.json < Config Server < variables d'environnement ---
builder.Configuration.AddConfigServer(AppSettings.AppName);
var settings = AppSettings.From(builder.Configuration);
builder.WebHost.UseUrls($"http://*:{settings.ServerPort}");

// Steeltoe lit ses propres clés : on les remplit à partir de nos variables.
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Eureka:Client:Enabled"] = settings.EurekaEnabled.ToString(),
    ["Eureka:Client:ServiceUrl"] = settings.EurekaUrl,
    ["Eureka:Instance:AppName"] = AppSettings.AppName,
    ["Eureka:Instance:Port"] = settings.ServerPort.ToString(),
    ["Eureka:Instance:PreferIPAddress"] = "true"
});

builder.Services.AddControllers();
builder.Services.AddEurekaDiscoveryClient();

// --- MongoDB ---
builder.Services.AddSingleton(_ => new MongoClient(new MongoClientSettings
{
    Server = new MongoServerAddress(settings.MongoHost, settings.MongoPort)
}).GetDatabase(settings.MongoDb));
builder.Services.AddSingleton<IRendezVousRepository, RendezVousRepository>();

// --- Kafka (producteur) ---
builder.Services.AddSingleton<IRendezVousEventPublisher>(services => new KafkaRendezVousEventPublisher(
    settings.KafkaBootstrapServers,
    services.GetRequiredService<ILogger<KafkaRendezVousEventPublisher>>()));

builder.Services.AddScoped<RendezVousManager>();

// --- Appel de ms-medecin-service : adresse trouvée dans Eureka, disjoncteur puis délai maximal ---
var medecinClient = builder.Services.AddHttpClient<IMedecinClient, MedecinClient>(client =>
    client.BaseAddress = new Uri($"http://{settings.MedecinServiceName}/"));
medecinClient.AddResilienceHandler("ms-medecin", pipeline => pipeline
    .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
    {
        // Ouvert si au moins 50 % d'échecs sur au moins 10 appels en 30 s.
        FailureRatio = 0.5,
        MinimumThroughput = 10,
        SamplingDuration = TimeSpan.FromSeconds(30),
        BreakDuration = TimeSpan.FromSeconds(settings.CircuitBreakSeconds)
    })
    .AddTimeout(TimeSpan.FromSeconds(settings.MedecinTimeoutSeconds)));
medecinClient.AddServiceDiscovery();

// --- Appel de ms-patient-service : simple délai maximal ---
builder.Services.AddHttpClient<IPatientClient, PatientClient>(client =>
{
    client.BaseAddress = new Uri($"http://{settings.PatientServiceName}/");
    client.Timeout = TimeSpan.FromSeconds(settings.PatientTimeoutSeconds);
}).AddServiceDiscovery();

// --- Traces et métriques, seulement si un collecteur OTLP est configuré ---
if (builder.Configuration["OTEL_EXPORTER_OTLP_TRACES_ENDPOINT"] != null)
{
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService(AppSettings.AppName))
        .WithTracing(tracing => tracing
            .AddSource(AppSettings.AppName)
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation())
        .WithMetrics(metrics => metrics
            .AddMeter(AppSettings.AppName)
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation())
        .UseOtlpExporter();
}

var app = builder.Build();

// L'index unique doit exister avant la première requête ; MongoDB peut démarrer après nous.
var repository = app.Services.GetRequiredService<IRendezVousRepository>();
for (var attempt = 1; ; attempt++)
{
    try
    {
        await repository.EnsureIndexesAsync();
        break;
    }
    catch (Exception ex) when (ex is TimeoutException or MongoConnectionException && attempt < 5)
    {
        app.Logger.LogWarning("MongoDB indisponible, nouvel essai {Attempt}/5", attempt);
        await Task.Delay(TimeSpan.FromSeconds(3));
    }
}

app.MapControllers();
app.Run();
