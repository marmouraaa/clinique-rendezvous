namespace Clinique.RendezVousService.Configuration;

public sealed record AppSettings(
    int ServerPort,
    string MongoHost,
    int MongoPort,
    string MongoDb,
    string EurekaUrl,
    bool EurekaEnabled,
    string KafkaBootstrapServers,
    string MedecinServiceName,
    string PatientServiceName,
    int MedecinTimeoutSeconds,
    int CircuitBreakSeconds,
    int PatientTimeoutSeconds)
{
    public const string AppName = "ms-rendezvous-service";

    public static AppSettings From(IConfiguration configuration) => new(
        configuration.GetValue<int>("SERVER_PORT"),
        Required(configuration, "MONGO_HOST"),
        configuration.GetValue<int>("MONGO_PORT"),
        Required(configuration, "MONGO_DB"),
        Required(configuration, "EUREKA_URL"),
        configuration.GetValue<bool>("EUREKA_ENABLED"),
        Required(configuration, "KAFKA_BOOTSTRAP_SERVERS"),
        Required(configuration, "MEDECIN_SERVICE_NAME"),
        Required(configuration, "PATIENT_SERVICE_NAME"),
        configuration.GetValue<int>("MEDECIN_TIMEOUT_SECONDS"),
        configuration.GetValue<int>("CIRCUIT_BREAK_SECONDS"),
        configuration.GetValue<int>("PATIENT_TIMEOUT_SECONDS"));

    private static string Required(IConfiguration configuration, string key) =>
        configuration[key] ?? throw new InvalidOperationException($"Configuration manquante : {key}");
}
