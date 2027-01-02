using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace Clinique.RendezVousService.Models;

public sealed class NullableNaiveDateTimeSerializer : SerializerBase<DateTime?>
{
    private readonly NaiveDateTimeSerializer _inner = new NaiveDateTimeSerializer();

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, DateTime? value)
    {
        if (!value.HasValue)
        {
            context.Writer.WriteNull();
        }
        else
        {
            _inner.Serialize(context, args, value.Value);
        }
    }

    public override DateTime? Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        if (context.Reader.GetCurrentBsonType() == BsonType.Null)
        {
            context.Reader.ReadNull();
            return null;
        }
        return _inner.Deserialize(context, args);
    }
}
