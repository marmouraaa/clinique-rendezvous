using Clinique.RendezVousService.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Clinique.RendezVousService.Repositories;

public sealed class RendezVousRepository(IMongoDatabase database) : IRendezVousRepository
{
    private const int DuplicateKeyCode = 11000;

    private readonly IMongoCollection<RendezVous> _collection = database.GetCollection<RendezVous>("rendezvous");

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        var keys = Builders<RendezVous>.IndexKeys;

        // Empêche la double réservation : un seul rendez-vous CONFIRME par (médecin, créneau).
        // L'index est partiel : un rendez-vous ANNULE ne bloque plus le créneau.
        var uniqueSlot = new CreateIndexModel<RendezVous>(
            keys.Ascending(r => r.MedecinId).Ascending(r => r.CreneauId),
            new CreateIndexOptions<RendezVous>
            {
                Name = "creneau_confirme_unique",
                Unique = true,
                PartialFilterExpression = Builders<RendezVous>.Filter.Eq(r => r.Statut, Statuts.Confirme)
            });
        var byPatient = new CreateIndexModel<RendezVous>(keys.Ascending(r => r.PatientId));

        await _collection.Indexes.CreateManyAsync([uniqueSlot, byPatient], cancellationToken);
    }

    /// <summary>Retourne false si le créneau est déjà réservé.</summary>
    public async Task<bool> TryInsertAsync(RendezVous rendezVous, CancellationToken cancellationToken)
    {
        try
        {
            await _collection.InsertOneAsync(rendezVous, null, cancellationToken);
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    public async Task<RendezVous?> FindByIdAsync(string id, CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return null;
        }
        return await _collection.Find(r => r.Id == id).FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<RendezVous>> FindAsync(
        long? patientId, long? medecinId, DateOnly? date, CancellationToken cancellationToken)
    {
        var builder = Builders<RendezVous>.Filter;
        var filter = builder.Empty;
        if (patientId.HasValue)
        {
            filter &= builder.Eq(r => r.PatientId, patientId.Value);
        }
        if (medecinId.HasValue)
        {
            filter &= builder.Eq(r => r.MedecinId, medecinId.Value);
        }
        if (date.HasValue)
        {
            var start = date.Value.ToDateTime(TimeOnly.MinValue);
            filter &= builder.Gte(r => r.DateDebut, start) & builder.Lt(r => r.DateDebut, start.AddDays(1));
        }
        return _collection.Find(filter).SortBy(r => r.DateDebut).ToListAsync(cancellationToken);
    }

    /// <summary>Change de créneau de façon atomique. Retourne null si le nouveau créneau est pris.</summary>
    public async Task<RendezVous?> MoveAsync(
        string id, long fromCreneauId, Creneau to, CancellationToken cancellationToken)
    {
        var builder = Builders<RendezVous>.Filter;
        try
        {
            return await _collection.FindOneAndUpdateAsync(
                builder.Eq(r => r.Id, id)
                    & builder.Eq(r => r.Statut, Statuts.Confirme)
                    & builder.Eq(r => r.CreneauId, fromCreneauId),
                Builders<RendezVous>.Update
                    .Set(r => r.CreneauId, to.Id)
                    .Set(r => r.DateDebut, to.Debut)
                    .Set(r => r.DateFin, to.Fin),
                new FindOneAndUpdateOptions<RendezVous> { ReturnDocument = ReturnDocument.After },
                cancellationToken);
        }
        catch (MongoCommandException ex) when (ex.Code == DuplicateKeyCode)
        {
            return null;
        }
    }

    /// <summary>Retourne null si le rendez-vous n'existe pas ou est déjà annulé.</summary>
    public async Task<RendezVous?> CancelAsync(
        string id, DateTime dateAnnulation, CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return null;
        }
        var builder = Builders<RendezVous>.Filter;
        return await _collection.FindOneAndUpdateAsync(
            builder.Eq(r => r.Id, id) & builder.Eq(r => r.Statut, Statuts.Confirme),
            Builders<RendezVous>.Update
                .Set(r => r.Statut, Statuts.Annule)
                .Set(r => r.DateAnnulation, dateAnnulation),
            new FindOneAndUpdateOptions<RendezVous> { ReturnDocument = ReturnDocument.After },
            cancellationToken);
    }

    /// <summary>Compensation d'une création qui a échoué.</summary>
    public Task DeleteAsync(string id, CancellationToken cancellationToken) =>
        _collection.DeleteOneAsync(r => r.Id == id, cancellationToken);

    /// <summary>Compensation d'une annulation qui a échoué.</summary>
    public Task RestoreAsync(string id, CancellationToken cancellationToken) =>
        _collection.UpdateOneAsync(
            r => r.Id == id,
            Builders<RendezVous>.Update
                .Set(r => r.Statut, Statuts.Confirme)
                .Set(r => r.DateAnnulation, null),
            null,
            cancellationToken);
}
