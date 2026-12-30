namespace FarmAPI.Models.Dtos
{
    public class BatchTraceDto
    {
        public string BatchNumber { get; set; } = null!;
        public BatchTraceFarmDto? Farm { get; set; }
        public BatchTraceCropDto? Crop { get; set; }
        public BatchTraceHarvestDto? Harvest { get; set; }
        public BatchTraceFactoryDto? Factory { get; set; }
        public BatchTraceTransportDto? Transport { get; set; }
        public BatchTraceProcessingDto? Processing { get; set; }
    }

    public class BatchTraceFarmDto
    {
        public string? FarmId { get; set; }
        public string? FarmName { get; set; }
        public string? OwnerName { get; set; }
        public string? Village { get; set; }
        public string? District { get; set; }
        public string? State { get; set; }
    }

    public class BatchTraceCropDto
    {
        public string? CropId { get; set; }
        public string? CropName { get; set; }
        public DateTime? DateOfSowing { get; set; }
        public double? ExpectedYield { get; set; }
        public DateTime? ProbableHarvestDate { get; set; }
    }

    public class BatchTraceHarvestDto
    {
        public string? HarvestId { get; set; }
        public DateTime? SowingDate { get; set; }
        public DateTime? HarvestDate { get; set; }
        public DateTime? EstimatedHarvestDate { get; set; }
        public double? Yield { get; set; }
        public double? EstimatedYield { get; set; }
        public int NumberOfBags { get; set; }
    }

    public class BatchTraceFactoryDto
    {
        public string? FactoryId { get; set; }
        public string? Name { get; set; }
        public string? Location { get; set; }
    }

    public class BatchTraceTransportDto
    {
        public string? TransportId { get; set; }
        public string? VehicleNumber { get; set; }
        public int NumberOfBags { get; set; }
        public DateTime? DispatchedAt { get; set; }
        public bool Received { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public bool? SealVerified { get; set; }
        public string? VerifiedBy { get; set; }
        public string? VerifiedByName { get; set; }
        public List<string> LoadedPhotoUrls { get; set; } = new();
        public string? DispatchSealPhotoUrl { get; set; }
        public string? SealPhotoAtFactory { get; set; }
    }

    public class BatchTraceProcessingDto
    {
        public string? ProcessingId { get; set; }
        public DateTime ProcessingDate { get; set; }
        public DateTime StartDateTime { get; set; }
        public DateTime? FinishDateTime { get; set; }
        public double StartWeight { get; set; }
        public double? EndWeight { get; set; }
        public double? RecoveryPercent { get; set; }
        public string Status { get; set; } = null!;
        public string? CurcuminTestCertificateUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
