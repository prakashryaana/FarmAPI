namespace FarmAPI.Models.Dtos
{
    public class PublicAttachmentSummaryDto
    {
        public int TotalCount { get; set; }
        public int ImageCount { get; set; }
        public int AudioCount { get; set; }
    }

    public class PublicActivityItemDto
    {
        public string ActivityId { get; set; } = null!;
        public string CropId { get; set; } = null!;
        public string? CropName { get; set; }
        public string ActivityType { get; set; } = null!;
        public string? ProductName { get; set; }
        public double? Quantity { get; set; }
        public DateTime CreatedAt { get; set; }
        public PublicAttachmentSummaryDto Attachments { get; set; } = new();
    }

    public class PublicObservationItemDto
    {
        public string ObservationId { get; set; } = null!;
        public string CropId { get; set; } = null!;
        public string? CropName { get; set; }
        public string ObservationType { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public PublicAttachmentSummaryDto Attachments { get; set; } = new();
    }

    public class PublicFarmActivityDto
    {
        public string FarmId { get; set; } = null!;
        public string FarmName { get; set; } = null!;
        public int TotalActivities { get; set; }
        public int TotalObservations { get; set; }
        public PublicAttachmentSummaryDto AttachmentSummary { get; set; } = new();
        public List<PublicActivityItemDto> Activities { get; set; } = new();
        public List<PublicObservationItemDto> Observations { get; set; } = new();
    }

    public class PublicFarmerActivityResponseDto
    {
        public string FarmOwnerId { get; set; } = null!;
        public string FarmOwnerName { get; set; } = null!;
        public int TotalFarms { get; set; }
        public int TotalActivities { get; set; }
        public int TotalObservations { get; set; }
        public PublicAttachmentSummaryDto AttachmentSummary { get; set; } = new();
        public List<PublicFarmActivityDto> Farms { get; set; } = new();
    }
}
