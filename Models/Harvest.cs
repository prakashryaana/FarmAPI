using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace FarmAPI.Models
{
    public class Harvest
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonIgnoreIfDefault]
        public string? Id { get; set; }

        [BsonElement("harvestId")]
        public string HarvestId { get; set; } = null!;

        [BsonElement("farmId")]
        public required string FarmId { get; set; }

        [BsonElement("cropId")]
        public required string CropId { get; set; }

        [BsonElement("sowingDate")]
        public required DateTime SowingDate { get; set; }

        [BsonElement("yield")]
        public double? Yield { get; set; }

        [BsonElement("numberOfBags")]
        public int? NumberOfBags { get; set; }

        [BsonElement("harvestDate")]
        public DateTime? HarvestDate { get; set; }

        [BsonElement("estimatedHarvestDate")]
        public DateTime? EstimatedHarvestDate { get; set; }

        [BsonElement("estimatedYield")]
        public double? EstimatedYield { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
