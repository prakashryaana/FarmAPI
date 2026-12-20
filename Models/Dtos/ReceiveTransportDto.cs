using System.ComponentModel.DataAnnotations;

namespace FarmAPI.Models.Dtos
{
    public class ReceiveTransportDto
    {
        [Required]
        public required string SealPhotoAtFactory { get; set; }

        [Required]
        public required bool SealVerified { get; set; }

        public string? BatchNumber { get; set; }

        public DateTime? ReceivedAt { get; set; }

        public string? VerifiedBy { get; set; }
    }
}
