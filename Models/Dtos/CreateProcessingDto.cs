using System.ComponentModel.DataAnnotations;

namespace FarmAPI.Models.Dtos
{
    public class CreateProcessingDto
    {
        public string? ProcessingId { get; set; }

        [Required]
        public required string BatchNumber { get; set; }

        [Required]
        public required DateTime ProcessingDate { get; set; }

        [Required]
        public required DateTime StartDateTime { get; set; }

        public DateTime? FinishDateTime { get; set; }

        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "StartWeight must be greater than or equal to 0.")]
        public required double StartWeight { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "EndWeight must be greater than or equal to 0.")]
        public double? EndWeight { get; set; }

        public string? Status { get; set; }

        public string? CurcuminTestCertificateUrl { get; set; }
    }
}
