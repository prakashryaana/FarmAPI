using System.ComponentModel.DataAnnotations;

namespace FarmAPI.Models.Dtos
{
    public class CreateHarvestDto
    {
        public string? HarvestId { get; set; }

        [Required]
        public required string FarmId { get; set; }

        [Required]
        public required string CropId { get; set; }

        [Required]
        public required DateTime SowingDate { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Yield must be greater than or equal to 0.")]
        public double? Yield { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "NumberOfBags must be greater than or equal to 0.")]
        public int? NumberOfBags { get; set; }

        public DateTime? HarvestDate { get; set; }

        public DateTime? EstimatedHarvestDate { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "EstimatedYield must be greater than or equal to 0.")]
        public double? EstimatedYield { get; set; }
    }
}
