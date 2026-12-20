using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace FarmAPI.Models
{
    public class Transport
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonIgnoreIfDefault]
        public string? Id { get; set; }

        [BsonElement("transportId")]
        public string TransportId { get; set; } = null!;

        [BsonElement("harvestId")]
        public required string HarvestId { get; set; }

        [BsonElement("factoryId")]
        public required string FactoryId { get; set; }

        [BsonElement("vehicleNumber")]
        public required string VehicleNumber { get; set; }

        [BsonElement("numberOfBags")]
        public int NumberOfBags { get; set; }

        [BsonElement("loadedPhotoUrls")]
        public required List<string> LoadedPhotoUrls { get; set; } = new();

        [BsonElement("dispatchSealPhotoUrl")]
        public required string DispatchSealPhotoUrl { get; set; }

        [BsonElement("dispatchedAt")]
        public DateTime DispatchedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("sealPhotoAtFactory")]
        public string? SealPhotoAtFactory { get; set; }

        [BsonElement("sealVerified")]
        public bool? SealVerified { get; set; }

        [BsonElement("received")]
        public bool Received { get; set; } = false;

        [BsonElement("batchNumber")]
        public string? BatchNumber { get; set; }

        [BsonElement("receivedAt")]
        public DateTime? ReceivedAt { get; set; }

        [BsonElement("verifiedBy")]
        public string? VerifiedBy { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
