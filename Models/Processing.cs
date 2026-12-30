using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace FarmAPI.Models
{
    public static class ProcessingStatus
    {
        public const string InProgress = "In Progress";
        public const string Finished = "Finished";

        public static string? Normalize(string? rawStatus)
        {
            if (string.IsNullOrWhiteSpace(rawStatus)) return null;
            var cleaned = rawStatus.Trim().ToLowerInvariant().Replace("_", " ").Replace("-", " ");
            return cleaned switch
            {
                "in progress" or "inprogress" => InProgress,
                "finished" or "complete" or "completed" => Finished,
                _ => null
            };
        }
    }

    public class Processing
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonIgnoreIfDefault]
        public string? Id { get; set; }

        [BsonElement("processingId")]
        public string ProcessingId { get; set; } = null!;

        [BsonElement("batchNumber")]
        public required string BatchNumber { get; set; }

        [BsonElement("processingDate")]
        public required DateTime ProcessingDate { get; set; }

        [BsonElement("startDateTime")]
        public required DateTime StartDateTime { get; set; }

        [BsonElement("finishDateTime")]
        public DateTime? FinishDateTime { get; set; }

        [BsonElement("startWeight")]
        public double StartWeight { get; set; }

        [BsonElement("endWeight")]
        public double? EndWeight { get; set; }

        [BsonElement("status")]
        public string Status { get; set; } = ProcessingStatus.InProgress;

        [BsonElement("curcuminTestCertificateUrl")]
        public string? CurcuminTestCertificateUrl { get; set; }

        [BsonElement("createdBy")]
        public string? CreatedBy { get; set; }

        [BsonElement("updatedBy")]
        public string? UpdatedBy { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
