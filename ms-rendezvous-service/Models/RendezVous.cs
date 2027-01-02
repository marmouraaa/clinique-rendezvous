using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Clinique.RendezVousService.Models;

/// <summary>Document de la collection « rendezvous ».</summary>
public class RendezVous
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    public long PatientId { get; set; }

    public long MedecinId { get; set; }

    public long CreneauId { get; set; }

    // Heures locales sans fuseau, comme le LocalDateTime de ms-medecin-service.
    [BsonSerializer(typeof(NaiveDateTimeSerializer))]
    public DateTime DateDebut { get; set; }

    [BsonSerializer(typeof(NaiveDateTimeSerializer))]
    public DateTime DateFin { get; set; }

    public string Statut { get; set; } = Statuts.Confirme;

    [BsonSerializer(typeof(NaiveDateTimeSerializer))]
    public DateTime DateCreation { get; set; }

    [BsonSerializer(typeof(NullableNaiveDateTimeSerializer))]
    public DateTime? DateAnnulation { get; set; }
}
