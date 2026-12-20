using System.ComponentModel.DataAnnotations;

namespace FarmAPI.Models.Dtos
{
    public class UpdateTransportDto
    {
        public string? HarvestId { get; set; }

        public string? FactoryId { get; set; }

        public string? VehicleNumber { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "NumberOfBags must be greater than or equal to 0.")]
        public int? NumberOfBags { get; set; }

        public List<string>? LoadedPhotoUrls { get; set; }

        public string? DispatchSealPhotoUrl { get; set; }

        public DateTime? DispatchedAt { get; set; }

        public string? SealPhotoAtFactory { get; set; }

        public bool? SealVerified { get; set; }

        public bool? Received { get; set; }

        public string? BatchNumber { get; set; }

        public DateTime? ReceivedAt { get; set; }

        public string? VerifiedBy { get; set; }
    }
}
