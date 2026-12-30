using System.ComponentModel.DataAnnotations;

namespace FarmAPI.Models.Dtos
{
    public class UpdateProcessingDto
    {
        public DateTime? ProcessingDate { get; set; }

        public DateTime? StartDateTime { get; set; }

        public DateTime? FinishDateTime { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "StartWeight must be greater than or equal to 0.")]
        public double? StartWeight { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "EndWeight must be greater than or equal to 0.")]
        public double? EndWeight { get; set; }

        public string? Status { get; set; }

        public string? CurcuminTestCertificateUrl { get; set; }
    }
}
