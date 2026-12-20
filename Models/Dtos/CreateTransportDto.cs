using System.ComponentModel.DataAnnotations;

namespace FarmAPI.Models.Dtos
{
    public class CreateTransportDto
    {
        public string? TransportId { get; set; }

        [Required]
        public required string HarvestId { get; set; }

        [Required]
        public required string FactoryId { get; set; }

        [Required]
        public required string VehicleNumber { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "NumberOfBags must be greater than or equal to 0.")]
        public required int NumberOfBags { get; set; }

        [Required]
        [MinLength(1, ErrorMessage = "At least one loaded photo URL is required.")]
        public required List<string> LoadedPhotoUrls { get; set; }

        [Required]
        public required string DispatchSealPhotoUrl { get; set; }

        public DateTime? DispatchedAt { get; set; }
    }
}
