using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Clinique.RendezVousService.Configuration;
using Clinique.RendezVousService.Models;
using Confluent.Kafka;

namespace Clinique.RendezVousService.Services;

/// <summary>Publie les événements de rendez-vous sans bloquer la requête HTTP.</summary>
public sealed class KafkaRendezVousEventPublisher : IRendezVousEventPublisher, IDisposable
{
    // Web = camelCase, comme l'attend ms-patient-service.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaRendezVousEventPublisher> _logger;

    public KafkaRendezVousEventPublisher(string bootstrapServers, ILogger<KafkaRendezVousEventPublisher> logger)
    {
        _logger = logger;
        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            EnableIdempotence = true
        }).Build();
    }

    public void Publish(string topic, RendezVous rendezVous)
    {
        using var activity = Telemetry.Source.StartActivity($"{topic} publish", ActivityKind.Producer);

        // Transmet l'identifiant de trace au consommateur.
        var headers = new Headers();
        if (Activity.Current?.Id is { } traceParent)
        {
            headers.Add("traceparent", Encoding.UTF8.GetBytes(traceParent));
        }

        var message = new Message<string, string>
        {
            Headers = headers,
            // Même clé = même partition : les événements d'un patient restent dans l'ordre.
            Key = rendezVous.PatientId.ToString(CultureInfo.InvariantCulture),
            Value = JsonSerializer.Serialize(RendezVousEvent.From(rendezVous), Json)
        };

        try
        {
            _producer.Produce(topic, message, report =>
            {
                if (report.Error.IsError)
                {
                    LogLost(topic, report.Error.Reason, message.Value);
                }
            });
        }
        catch (ProduceException<string, string> ex)
        {
            LogLost(topic, ex.Error.Reason, message.Value);
        }
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }

    private void LogLost(string topic, string reason, string payload) =>
        _logger.LogError("Événement perdu sur {Topic} : {Reason} {Payload}", topic, reason, payload);
}
