using System.Text.Json;

namespace Clinique.RendezVousService.Configuration;

/// <summary>Lecture du Spring Cloud Config Server (facultative) par simple appel HTTP.</summary>
public static class ConfigServer
{
    private const int Attempts = 10;

    private sealed record PropertySource(string Name, Dictionary<string, JsonElement> Source);

    private sealed record ConfigEnvironment(List<PropertySource> PropertySources);

    public static void AddConfigServer(this ConfigurationManager configuration, string appName)
    {
        var url = configuration["CONFIG_SERVER_URL"];
        if (string.IsNullOrEmpty(url))
        {
            return;
        }

        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var address = $"{url.TrimEnd('/')}/{appName}/default";

        ConfigEnvironment? environment = null;
        for (var attempt = 1; environment is null; attempt++)
        {
            try
            {
                environment = client.GetFromJsonAsync<ConfigEnvironment>(address).GetAwaiter().GetResult();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && attempt < Attempts)
            {
                Console.WriteLine($"Config Server indisponible, nouvel essai {attempt}/{Attempts}");
                Thread.Sleep(TimeSpan.FromSeconds(3));
            }
        }

        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        // La première source est la plus prioritaire : on l'applique en dernier.
        foreach (var source in Enumerable.Reverse(environment.PropertySources))
        {
            foreach (var (key, value) in source.Source)
            {
                // Une variable d'environnement déjà définie reste prioritaire.
                if (Environment.GetEnvironmentVariable(key) == null)
                {
                    values[key] = value.ToString();
                }
            }
        }
        configuration.AddInMemoryCollection(values);
    }
}
